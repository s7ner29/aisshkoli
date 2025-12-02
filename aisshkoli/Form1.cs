using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using aisshkoli.Data;

namespace aisshkoli
{
    public partial class Form1 : Form
    {
        // Карта отображаемого имени -> режим загрузки:
        // "raw" = SELECT * FROM <table> (показывает BLOB фото)
        // "proc" = использовать процедуру из Procedures.cs
        private readonly Dictionary<string, (string source, string type)> _sources = new()
        {
            ["Ученики"] = ("STUDENTS", "raw"),
            ["Учителя"] = ("TEACHERS", "raw"),
            ["Предметы"] = ("SUBJECTS", "raw"),
            ["Журнал"] = ("JOURNAL", "raw"),
            ["Достижения"] = ("ACHIEVEMENTS", "raw"),
            ["Классы"] = ("CLASSGROUPS", "raw"),
            ["Группы/КлассУчеников"] = ("STUDENTCLASS", "raw"),

            // процедурные представления (если нужно отображать агрегированные данные)
            ["Все ученики (карта)"] = ("GET_ALL_STUDENTS", "proc"),
            ["Все предметы (карта)"] = ("GET_ALL_SUBJECTS", "proc")
        };

        private DataTable? _currentTable;
        private string? _currentRawTableName; // если загружали raw таблицу (например STUDENTS)

        private bool _isDirty = false;
        private readonly Dictionary<string, bool> _sortDirections = new();
        private bool _isEditMode = false;
        private FbConnection? _connection;

        public Form1()
        {
            InitializeComponent();
            // НЕ вызывать подключение к БД здесь — это выполняется в дизайнере.
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            // Защита: не выполнять в режиме дизайна
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            // Выполнять только во время выполнения приложения
            _connection = await FirebirdProvider.OpenConnectionAsync().ConfigureAwait(false);

            try
            {
                // Заполнить комбобокс
                cmdTables.Items.Clear();
                foreach (var k in _sources.Keys) cmdTables.Items.Add(k);
                if (cmdTables.Items.Count > 0) cmdTables.SelectedIndex = 0;

                // Тестовое подключение (полностью квалифицированное имя, чтобы не зависеть от using)
                using var conn = await aisshkoli.Data.FirebirdProvider.OpenConnectionAsync();
                conn.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка подключения: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            dataGridView1.EnableHeadersVisualStyles = false;
            // Делает цвет выделения равным обычному фону (т.е. визуально выделение исчезает)
            dataGridView1.DefaultCellStyle.SelectionBackColor = dataGridView1.DefaultCellStyle.BackColor;
            dataGridView1.DefaultCellStyle.SelectionForeColor = dataGridView1.DefaultCellStyle.ForeColor;
            // Для заголовка строк
            dataGridView1.RowHeadersDefaultCellStyle.SelectionBackColor = dataGridView1.RowHeadersDefaultCellStyle.BackColor;
            // Снимем текущее выделение по умолчанию
            dataGridView1.ClearSelection();

            // Подписка на двойной клик по ячейке — используем именованный обработчик
            dataGridView1.CellDoubleClick += dataGridView1_CellDoubleClick;
        }

        // Главная кнопка "обновить" (buttnrefresh)
        private async void buttnrefresh_Click(object sender, EventArgs e)
        {
            await RefreshSelectedAsync();
        }

        private async Task RefreshSelectedAsync()
        {
            if (cmdTables.SelectedItem is not string display) { MessageBox.Show("Выберите таблицу."); return; }
            if (!_sources.TryGetValue(display, out var src)) { MessageBox.Show("Неподдерживаемая таблица."); return; }

            try
            {
                if (src.type == "raw")
                {
                    _currentRawTableName = src.source;
                    _currentTable = await LoadSqlAsync($"SELECT * FROM {src.source}");
                }
                else // proc
                {
                    _currentRawTableName = null;
                    _currentTable = await LoadProcAsync(src.source);
                }

                PopulateGrid(_currentTable);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Поддержка выбора таблицы через комбобокс
        private async void cmdTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            await RefreshSelectedAsync();
        }

        // Загрузка произвольного SQL в DataTable (используется для raw таблиц)
        private static Task<DataTable> LoadSqlAsync(string sql, params FbParameter[]? parameters) =>
            Task.Run(() =>
            {
                var dt = new DataTable();
                using var conn = aisshkoli.Data.FirebirdProvider.CreateConnection();
                conn.Open();
                using var cmd = new FbCommand(sql, conn);
                if (parameters != null && parameters.Any()) cmd.Parameters.AddRange(parameters);
                using var da = new FbDataAdapter(cmd);
                da.Fill(dt);
                return dt;
            });

        // Вызов процедур SELECT (через Procedures)
        private Task<DataTable> LoadProcAsync(string procName) =>
            procName switch
            {
                "GET_ALL_STUDENTS" => Procedures.GetAllStudentsAsync(),
                "GET_ALL_SUBJECTS" => Procedures.GetAllSubjectsAsync(),
                "GET_ALL_TEACHERS" => Procedures.GetAllTeachersAsync(),
                "GET_TOP5_STUDENTS" => Procedures.GetTop5StudentsAsync(),
                _ => throw new InvalidOperationException(procName)
            };

        // Заполнить DataGridView, конвертируя BLOB byte[] -> Image
        private void PopulateGrid(DataTable? dt)
        {
            dataGridView1.SuspendLayout();
            dataGridView1.Rows.Clear();
            dataGridView1.Columns.Clear();
            if (dt == null) { dataGridView1.ResumeLayout(); return; }
            _currentTable = dt;

            // Определим BLOB-колонки (byte[])
            var blobCols = dt.Columns.Cast<DataColumn>()
                .Where(c => c.DataType == typeof(byte[]))
                .Select(c => c.ColumnName)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Создаем колонки
            foreach (DataColumn col in dt.Columns)
            {
                if (blobCols.Contains(col.ColumnName))
                {
                    var imgCol = new DataGridViewImageColumn
                    {
                        Name = col.ColumnName,
                        HeaderText = Localize(col.ColumnName),
                        ImageLayout = DataGridViewImageCellLayout.Zoom,
                        ValueType = typeof(Image),
                        ReadOnly = true // изображения всегда только для просмотра
                    };
                    dataGridView1.Columns.Add(imgCol);
                }
                else
                {
                    var txtCol = new DataGridViewTextBoxColumn
                    {
                        Name = col.ColumnName,
                        HeaderText = Localize(col.ColumnName),
                        ValueType = col.DataType,
                        ReadOnly = !_isEditMode // редактируемые только в режиме редактирования
                    };
                    dataGridView1.Columns.Add(txtCol);
                }
            }

            // Установить режим редактирования на уровне грида
            dataGridView1.ReadOnly = !_isEditMode;

            // Заполняем строки (с учётом поиска)
            var rows = dt.Rows.Cast<DataRow>().AsEnumerable();
            var q = txtSearch.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(q))
            {
                rows = rows.Where(r => RowMatchesSearch(r, q!));
            }

            foreach (var r in rows)
            {
                // используем nullable-ячейки, затем копируем в object[] перед добавлением
                var cells = new object?[dt.Columns.Count];
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    var col = dt.Columns[i];
                    var val = r[col];
                    if (val == DBNull.Value || val == null) { cells[i] = null; continue; }

                    if (blobCols.Contains(col.ColumnName))
                    {
                        // безопасно приведём к byte[]
                        var bytes = val as byte[];
                        if (bytes != null)
                        {
                            cells[i] = ConvertBytesToImage(bytes);
                        }
                        else
                        {
                            cells[i] = null;
                        }
                    }
                    else
                    {
                        cells[i] = val;
                    }
                }

                // скопировать в object[] для DataGridView.Rows.Add
                var values = new object[cells.Length];
                for (int i = 0; i < cells.Length; i++) values[i] = cells[i] ?? DBNull.Value;
                dataGridView1.Rows.Add(values);
            }

            lblSearch.Text = $"Отображено {dataGridView1.Rows.Count} строк";
            dataGridView1.ResumeLayout();
            // Убедиться, что после заполнения нет видимого выделения
            dataGridView1.ClearSelection();
        }

        // Утилита поиска по строке
        private static bool RowMatchesSearch(DataRow row, string search)
        {
            var low = search.ToLowerInvariant();
            foreach (DataColumn c in row.Table.Columns)
            {
                var v = row[c];
                if (v == DBNull.Value || v == null) continue;
                var s = v.ToString() ?? "";
                if (s.ToLowerInvariant().Contains(low)) return true;
            }
            return false;
        }

        // Конвертация byte[] -> Image (без удержания потока)
        private static Image? ConvertBytesToImage(byte[]? bytes)
        {
            if (bytes == null || bytes.Length == 0) return null;
            try
            {
                using var ms = new MemoryStream(bytes);
                var img = Image.FromStream(ms);
                return new Bitmap(img);
            }
            catch
            {
                return null;
            }
        }

        // Конвертация Image -> byte[] (PNG) — используется при сохранении BLOB в БД
        private static byte[]? ConvertImageToBytes(Image img)
        {
            try
            {
                using var ms = new MemoryStream();
                img.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
            catch
            {
                return null;
            }
        }

        // Поиск (кнопка)
        private void btnSearch_Click(object sender, EventArgs e)
        {
            // Поиск выполняется только при нажатии кнопки "найти"
            PopulateGrid(_currentTable);
        }

        // Экспорт текущего отображения в CSV (пробегаем dataGridView1.Rows)
        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0) { MessageBox.Show("Нет данных для экспорта."); return; }

            using var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "export.csv" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                using var sw = new StreamWriter(sfd.FileName, false, System.Text.Encoding.UTF8);
                // Заголовки по видимым колонкам
                var headers = dataGridView1.Columns.Cast<DataGridViewColumn>().Select(c => EscapeCsv(c.HeaderText));
                sw.WriteLine(string.Join(";", headers));
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.IsNewRow) continue;
                    var fields = new List<string>();
                    foreach (DataGridViewCell cell in row.Cells)
                    {
                        if (cell.Value == null || cell.Value == DBNull.Value) { fields.Add(""); continue; }
                        if (cell.Value is Image) { fields.Add("<BLOB_IMAGE>"); continue; }
                        fields.Add(EscapeCsv(cell.Value.ToString() ?? ""));
                    }
                    sw.WriteLine(string.Join(";", fields));
                }
                MessageBox.Show("Экспорт завершён.", "Экспорт", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string EscapeCsv(string s)
        {
            if (s.Contains('"') || s.Contains(';') || s.Contains('\n') || s.Contains('\r'))
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        // Удаление: для STUDENTS/TEACHERS используем процедуры, для других – удаление по PK (если есть)
        private async void btnDelete_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null) { MessageBox.Show("Выберите запись для удаления."); return; }

            var display = cmdTables.SelectedItem as string;
            if (string.IsNullOrEmpty(display)) { MessageBox.Show("Выберите таблицу."); return; }

            var confirm = MessageBox.Show("Подтвердите удаление записи?", "Удаление", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                if (_currentRawTableName == "STUDENTS")
                {
                    var id = GetIntCellValue(dataGridView1.CurrentRow, "STUDENTID");
                    if (id == null) { MessageBox.Show("Не найден STUDENTID."); return; }
                    // выбрать вариант удаления — каскадная процедура доступна
                    var cascade = MessageBox.Show("Каскадное удаление?", "Вариант удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
                    if (cascade)
                    {
                        await Procedures.DeleteStudentCascadeAsync(id.Value);
                    }
                    else
                    {
                        await ExecuteSqlNonQueryAsync("DELETE FROM STUDENTCLASS WHERE STUDENTID = @id; DELETE FROM STUDENTS WHERE STUDENTID = @id;",
                            new FbParameter("@id", FbDbType.Integer) { Value = id.Value });
                    }
                }
                else if (_currentRawTableName == "TEACHERS")
                {
                    var id = GetIntCellValue(dataGridView1.CurrentRow, "TEACHERID");
                    if (id == null) { MessageBox.Show("Не найден TEACHERID."); return; }
                    var cascade = MessageBox.Show("Каскадное удаление?", "Вариант удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
                    if (cascade)
                        await Procedures.DeleteTeacherCascadeAsync(id.Value);
                    else
                        await ExecuteSqlNonQueryAsync("DELETE FROM SUBJECTS WHERE TEACHERID = @id; DELETE FROM TEACHERS WHERE TEACHERID = @id;",
                            new FbParameter("@id", FbDbType.Integer) { Value = id.Value });
                }
                else
                {
                    // Попытка удалить по первым PK-подобным столбцам (до 3-х штук)
                    var pkNames = FindPrimaryKeyLikeColumns(_currentTable, 3);
                    if (pkNames.Length == 0) { MessageBox.Show("Невозможно определить первичный ключ для этой таблицы."); return; }

                    var idValues = new List<object>();
                    foreach (var pkName in pkNames)
                    {
                        // Пробуем взять значение
                        var id = GetIntCellValue(dataGridView1.CurrentRow, pkName);
                        if (id == null) { MessageBox.Show($"Не найдено значение для {pkName}."); return; }
                        idValues.Add(id.Value);
                    }

                    // Удаление по составному ключу
                    var whereClause = string.Join(" AND ", pkNames.Select((k, i) => $"{k} = @id{i}"));
                    var parameters = idValues.Select((v, i) => new FbParameter($"@id{i}", FbDbType.Integer) { Value = v }).ToArray();
                    await ExecuteSqlNonQueryAsync($"DELETE FROM {_currentRawTableName ?? _sources[display].source} WHERE {whereClause}",
                        parameters);
                }

                await RefreshSelectedAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Сохранение изменений для STUDENTS и TEACHERS (пользователь меняет поля в гриде)
        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (_currentRawTableName == null)
            {
                MessageBox.Show("Сохранение доступно только для сырых таблиц (STUDENTS/TEACHERS).");
                return;
            }

            var res = MessageBox.Show("Сохранить изменения в выделенной записи?", "Подтвердите сохранение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            var ok = await SaveCurrentRowAsync();
            if (ok)
            {
                _isDirty = false;
                MessageBox.Show("Изменения сохранены.", "Сохранение", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await RefreshSelectedAsync();
            }
        }

        private async Task<bool> SaveCurrentRowAsync()
        {
            try
            {
                if (dataGridView1.CurrentRow == null) { MessageBox.Show("Выберите строку для сохранения."); return false; }

                // Общая логика: сначала вызов процедур/обновлений, затем сохранение BLOB (если есть)
                if (_currentRawTableName == "STUDENTS")
                {
                    var id = GetIntCellValue(dataGridView1.CurrentRow, "STUDENTID");
                    if (id == null) { MessageBox.Show("Не найден STUDENTID."); return false; }

                    var phone = GetStringCellValue(dataGridView1.CurrentRow, "PHONE");
                    var email = GetStringCellValue(dataGridView1.CurrentRow, "EMAIL");

                    // Обновление через процедуру
                    await Procedures.UpdateStudentAsync(id.Value, phone, email);

                    // Сохранение фото (если в таблице есть колонка PHOTO и установлено изображение)
                    var photoCell = dataGridView1.CurrentRow.Cells
                        .Cast<DataGridViewCell>()
                        .FirstOrDefault(c => string.Equals(c.OwningColumn.Name, "PHOTO", StringComparison.OrdinalIgnoreCase));

                    if (photoCell != null && photoCell.Value is Image img)
                    {
                        var bytes = ConvertImageToBytes(img);
                        if (bytes != null)
                        {
                            await ExecuteSqlNonQueryAsync("UPDATE STUDENTS SET PHOTO = @photo WHERE STUDENTID = @id",
                                new FbParameter("@photo", FbDbType.Binary) { Value = bytes },
                                new FbParameter("@id", FbDbType.Integer) { Value = id.Value });
                        }
                    }

                    return true;
                }
                else if (_currentRawTableName == "TEACHERS")
                {
                    var id = GetIntCellValue(dataGridView1.CurrentRow, "TEACHERID");
                    if (id == null) { MessageBox.Show("Не найден TEACHERID."); return false; }

                    var position = GetStringCellValue(dataGridView1.CurrentRow, "JOBTITLE");
                    var phone = GetStringCellValue(dataGridView1.CurrentRow, "PHONE");

                    await Procedures.UpdateTeacherAsync(id.Value, position, phone);

                    var photoCell = dataGridView1.CurrentRow.Cells
                        .Cast<DataGridViewCell>()
                        .FirstOrDefault(c => string.Equals(c.OwningColumn.Name, "PHOTO", StringComparison.OrdinalIgnoreCase));

                    if (photoCell != null && photoCell.Value is Image img)
                    {
                        var bytes = ConvertImageToBytes(img);
                        if (bytes != null)
                        {
                            await ExecuteSqlNonQueryAsync("UPDATE TEACHERS SET PHOTO = @photo WHERE TEACHERID = @id",
                                new FbParameter("@photo", FbDbType.Binary) { Value = bytes },
                                new FbParameter("@id", FbDbType.Integer) { Value = id.Value });
                        }
                    }

                    return true;
                }
                else
                {
                    MessageBox.Show("Сохранение реализовано только для STUDENTS и TEACHERS.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Простой режим "включить редактирование" — перевод грида в редактируемый режим
        private async void btnEdit_Click(object sender, EventArgs e)
        {
            // Войти в режим редактирования
            if (!_isEditMode)
            {
                _isEditMode = true;
                dataGridView1.ReadOnly = false;
                // делаем все текстовые колонки редактируемыми, а image-колонки — readonly
                foreach (DataGridViewColumn col in dataGridView1.Columns)
                {
                    col.ReadOnly = col is DataGridViewImageColumn;
                }
                btnEdit.Text = "отменить редактирование";
                return;
            }

            // Выход из режима редактирования
            // Если есть несохранённые изменения — спросить пользователю
            if (_isDirty)
            {
                var dr = MessageBox.Show(
                    "Есть несохранённые изменения. Сохранить перед выходом из режима редактирования?\n" +
                    "Да — сохранить, Нет — откатить изменения, Отмена — остаться в режиме редактирования",
                    "Подтвердите",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning);

                if (dr == DialogResult.Cancel)
                {
                    // остаёмся в режиме редактирования
                    return;
                }

                if (dr == DialogResult.Yes)
                {
                    var saved = await SaveCurrentRowAsync();
                    if (!saved)
                    {
                        // не удалось сохранить — остаёмся в режиме редактирования
                        return;
                    }
                    _isDirty = false;
                }
                else // No — откатим изменения
                {
                    await RefreshSelectedAsync();
                    _isDirty = false;
                }
            }

            // Прекращаем режим редактирования
            _isEditMode = false;
            dataGridView1.ReadOnly = true;
            // делаем все колонки readonly (безопасно)
            foreach (DataGridViewColumn col in dataGridView1.Columns)
                col.ReadOnly = true;

            btnEdit.Text = "изменить";
        }

        // Вспомогательные методы

        private static int? GetIntCellValue(DataGridViewRow row, string columnName)
        {
            var cell = row.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => string.Equals(c.OwningColumn.Name, columnName, StringComparison.OrdinalIgnoreCase));
            if (cell == null || cell.Value == null || cell.Value == DBNull.Value) return null;
            if (int.TryParse(cell.Value.ToString(), out var v)) return v;
            return null;
        }

        private static string? GetStringCellValue(DataGridViewRow row, string columnName)
        {
            var cell = row.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => string.Equals(c.OwningColumn.Name, columnName, StringComparison.OrdinalIgnoreCase));
            if (cell == null || cell.Value == null || cell.Value == DBNull.Value) return null;
            return cell.Value.ToString();
        }

        private static string? FindPrimaryKeyLikeColumn(DataTable? dt)
        {
            if (dt == null) return null;
            var candidates = new[] { "ID", "STUDENTID", "TEACHERID", "SUBJECTID", "RECORDID", "CLASSID", "USERID" };
            foreach (var c in candidates)
            {
                if (dt.Columns.Contains(c)) return c;
            }

            // Попробуем найти первую колонку с именем, оканчивающимся на ID
            foreach (DataColumn col in dt.Columns)
            {
                if (col.ColumnName.EndsWith("ID", StringComparison.OrdinalIgnoreCase)) return col.ColumnName;
            }
            return null;
        }

        private static string[] FindPrimaryKeyLikeColumns(DataTable? dt, int maxCount)
        {
            if (dt == null) return Array.Empty<string>();
            var candidates = new[] { "ID", "STUDENTID", "TEACHERID", "SUBJECTID", "RECORDID", "CLASSID", "USERID" };
            var found = candidates.Where(c => dt.Columns.Contains(c)).ToArray();
            if (found.Length > 0) return found;

            // Попробуем найти колонки с именем, оканчивающимся на ID
            return dt.Columns.Cast<DataColumn>()
                .Where(c => c.ColumnName.EndsWith("ID", StringComparison.OrdinalIgnoreCase))
                .Select(c => c.ColumnName)
                .Take(maxCount)
                .ToArray();
        }

        private static async Task ExecuteSqlNonQueryAsync(string sql, params FbParameter[]? parameters)
        {
            using var conn = aisshkoli.Data.FirebirdProvider.CreateConnection();
            conn.Open();
            using var cmd = new FbCommand(sql, conn);
            if (parameters != null && parameters.Any()) cmd.Parameters.AddRange(parameters);
            await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        private static string Localize(string name)
        {
            return name switch
            {
                "STUDENTID" => "ID ученика",
                "LASTNAME" => "Фамилия",
                "FIRSTNAME" => "Имя",
                "MIDDLENAME" => "Отчество",
                "PHOTO" => "Фото",
                "TEACHERID" => "ID учителя",
                "SUBJECTID" => "ID предмета",
                "NAME" => "Название",
                "GRADE" => "Оценка",
                "GRADEDATE" => "Дата оценки",
                _ => name
            };
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
        private void paneltop_Paint(object sender, PaintEventArgs e) { }
        private void panelBottom_Paint(object sender, PaintEventArgs e) { }
        private void lblSearch_Click(object sender, EventArgs e) { }

        // --- Диалог объединения таблиц / сортировка ---
        private async void btnSort_Click(object sender, EventArgs e)
        {
            // Открываем диалог объединения таблиц
            var rawTables = _sources.Where(kv => kv.Value.type == "raw").Select(kv => kv.Value.source).ToArray();
            var dlgRes = await Task.Run(() => ShowCombineTablesDialog(rawTables));
            if (dlgRes == null) return;

            var (tables, key, cols) = dlgRes.Value;
            if (tables.Length == 0 || string.IsNullOrEmpty(key) || cols.Length == 0)
            {
                MessageBox.Show("Выберите таблицы, ключ объединения и хотя бы одну колонку.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var sql = BuildJoinSql(tables, key, cols);
            try
            {
                _currentRawTableName = null;
                _currentTable = await LoadSqlAsync(sql);
                PopulateGrid(_currentTable);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Открывает модальный диалог: выбор таблиц, ключа (колонки, общей для всех таблиц) и колонок для отображения.
        /// Возвращает tuple: (selectedTables[], keyColumn, selectedColumns[]).
        /// Возвращает null при отмене.
        /// </summary>
        private (string[] tables, string key, string[] cols)? ShowCombineTablesDialog(string[] availableTables)
        {
            using var dlg = new Form
            {
                Text = "Объединение таблиц по общему ключу",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ClientSize = new Size(640, 420)
            };

            var lblTables = new Label { Text = "Таблицы (отметьте необходимые):", Location = new Point(12, 8), AutoSize = true };
            var clbTables = new CheckedListBox { Location = new Point(12, 28), Size = new Size(300, 220), CheckOnClick = true };
            clbTables.Items.AddRange(availableTables);

            var lblKey = new Label { Text = "Ключ объединения (общая колонка):", Location = new Point(330, 8), AutoSize = true };
            var cbKey = new ComboBox { Location = new Point(330, 28), Size = new Size(292, 24), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblCols = new Label { Text = "Выберите колонки для отображения:", Location = new Point(330, 64), AutoSize = true };
            var clbCols = new CheckedListBox { Location = new Point(330, 84), Size = new Size(292, 220), CheckOnClick = true };

            var btnLoad = new Button { Text = "Обновить колонки", Location = new Point(12, 260), Size = new Size(300, 28) };
            btnLoad.Click += (s, e) =>
            {
                clbCols.Items.Clear();
                cbKey.Items.Clear();

                var selTables = clbTables.CheckedItems.Cast<string>().ToArray();
                if (selTables.Length == 0) return;

                // Сбор схемы и пересечение колонок (исключая BLOB byte[])
                var schemas = new Dictionary<string, List<string>>();
                foreach (var t in selTables)
                {
                    try
                    {
                        using var conn = aisshkoli.Data.FirebirdProvider.CreateConnection();
                        conn.Open();
                        using var cmd = new FbCommand($"SELECT FIRST 1 * FROM {t}", conn);
                        using var reader = cmd.ExecuteReader();
                        var schema = reader.GetSchemaTable();
                        if (schema == null) continue;
                        var cols = new List<string>();
                        foreach (DataRow r in schema.Rows)
                        {
                            var col = r["ColumnName"]?.ToString();
                            var dt = r["DataType"] as Type;
                            if (string.IsNullOrEmpty(col)) continue;
                            if (dt == typeof(byte[])) continue; // не показываем BLOB
                            cols.Add(col);
                        }
                        schemas[t] = cols;
                    }
                    catch
                    {
                        // пропускаем таблицу при ошибке чтения схемы
                    }
                }

                if (schemas.Count == 0) return;

                // Пересечение колонок для выбора ключа
                var common = schemas.Values.Aggregate((IEnumerable<string>)schemas.Values.First(), (acc, list) => acc.Intersect(list, StringComparer.OrdinalIgnoreCase)).ToArray();
                foreach (var c in common) cbKey.Items.Add(c);
                if (cbKey.Items.Count > 0) cbKey.SelectedIndex = 0;

                // Список всех колонок с префиксом таблицы для выбора отображения
                foreach (var kv in schemas)
                {
                    var table = kv.Key;
                    foreach (var col in kv.Value)
                    {
                        clbCols.Items.Add($"{table}.{col}");
                    }
                }
            };

            var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(466, 340), Size = new Size(75, 28) };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Location = new Point(554, 340), Size = new Size(75, 28) };

            dlg.Controls.AddRange(new Control[] { lblTables, clbTables, btnLoad, lblKey, cbKey, lblCols, clbCols, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;

            if (dlg.ShowDialog(this) != DialogResult.OK) return null;

            var pickedTables = clbTables.CheckedItems.Cast<string>().ToArray();
            var pickedKey = cbKey.SelectedItem?.ToString() ?? "";
            var pickedCols = clbCols.CheckedItems.Cast<string>().Select(s => s.ToString()!).ToArray();

            return (pickedTables, pickedKey, pickedCols);
        }

        /// <summary>
        /// Строит SQL для LEFT JOIN'ов:
        /// SELECT t0.col AS "Table_Col", t1.col2 AS "Table2_Col2" FROM Table0 t0
        /// LEFT JOIN Table1 t1 ON t0.key = t1.key ...
        /// ORDER BY t0.key
        /// </summary>
        private static string BuildJoinSql(string[] tables, string keyColumn, string[] selectedTableDotCols)
        {
            // selectedTableDotCols элементы имеют формат "Table.Column"
            var tblList = tables.ToList();
            // создаём алиасы t0, t1...
            var aliases = tblList.Select((t, i) => new { Table = t, Alias = "t" + i }).ToArray();

            // Формируем SELECT-список: используем алиасы и даём понятные псевдонимы
            var selectParts = new List<string>();
            foreach (var full in selectedTableDotCols)
            {
                var parts = full.Split(new[] { '.' }, 2);
                if (parts.Length != 2) continue;
                var table = parts[0];
                var col = parts[1];
                var alias = aliases.FirstOrDefault(a => string.Equals(a.Table, table, StringComparison.OrdinalIgnoreCase))?.Alias ?? table;
                var safeAlias = table + "_" + col;
                selectParts.Add($"{alias}.{col} AS \"{safeAlias}\"");
            }

            // FROM + JOIN
            var from = $"{aliases[0].Table} {aliases[0].Alias}";
            var joins = new List<string>();
            for (int i = 1; i < aliases.Length; i++)
            {
                var left = aliases[0]; // всегда привязываем остальные к первой таблице (LEFT JOIN)
                var right = aliases[i];
                joins.Add($"LEFT JOIN {right.Table} {right.Alias} ON {left.Alias}.{keyColumn} = {right.Alias}.{keyColumn}");
            }

            var sql = $"SELECT { (selectParts.Count > 0 ? string.Join(", ", selectParts) : $"{aliases[0].Alias}.*") } FROM {from} {(joins.Count > 0 ? string.Join(" ", joins) : "")} ORDER BY {aliases[0].Alias}.{keyColumn}";
            return sql;
        }

        // Обработчик двойного клика по ячейке — редактирование BLOB-изображения
        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (!_isEditMode) return;
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            var col = dataGridView1.Columns[e.ColumnIndex];
            if (col is not DataGridViewImageColumn) return;

            using var ofd = new OpenFileDialog
            {
                Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
                Title = "Выберите изображение"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            try
            {
                using var src = Image.FromFile(ofd.FileName);
                var copy = new Bitmap(src); // создаём копию, чтобы можно было закрыть файл
                dataGridView1.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = copy;
                _isDirty = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить изображение: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _connection?.Dispose();
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            // Защита: не выполнять при открытии в дизайнере
            if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
                return;

            try
            {
                btnConnect.Enabled = false;
                // Открыть подключение (пример). Используйте своё хранение соединения вместо немедленного закрытия.
                var conn = await aisshkoli.Data.FirebirdProvider.OpenConnectionAsync();
                MessageBox.Show("Подключение установлено", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Если не нужно держать соединение — закройте. Иначе сохраните в поле класса.
                conn.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnConnect.Enabled = true;
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            // Защита: не выполнять при открытии в дизайнере
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            try
            {
                btnDisconnect.Enabled = false;
                if (_connection != null)
                {
                    try { _connection.Close(); } catch { /* игнорировать */ }
                    _connection.Dispose();
                    _connection = null;
                }
                MessageBox.Show("Отключено", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при отключении: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnDisconnect.Enabled = true;
            }
        }
    }
}


