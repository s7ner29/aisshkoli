namespace aisshkoli
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            paneltop = new Panel();
            btnConnect = new Button();
            btnDisconnect = new Button();
            cmdTables = new ComboBox();
            btnSearch = new Button();
            txtSearch = new TextBox();
            lblSearch = new Label();
            dataGridView1 = new DataGridView();
            panelBottom = new Panel();
            btnSort = new Button();
            btnSave = new Button();
            btnDelete = new Button();
            btnEdit = new Button();
            btnExportCsv = new Button();
            buttnrefresh = new Button();
            btnRefresh = new Button();
            paneltop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            panelBottom.SuspendLayout();
            SuspendLayout();
            // 
            // paneltop
            // 
            paneltop.Controls.Add(btnConnect);
            paneltop.Controls.Add(btnDisconnect);
            paneltop.Controls.Add(cmdTables);
            paneltop.Controls.Add(btnSearch);
            paneltop.Controls.Add(txtSearch);
            paneltop.Controls.Add(lblSearch);
            paneltop.Dock = DockStyle.Top;
            paneltop.Location = new Point(0, 0);
            paneltop.Name = "paneltop";
            paneltop.Size = new Size(984, 88);
            paneltop.TabIndex = 0;
            paneltop.Paint += paneltop_Paint;
            // 
            // btnConnect
            // 
            btnConnect.Location = new Point(832, 48);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(120, 32);
            btnConnect.TabIndex = 5;
            btnConnect.Text = "подключиться";
            btnConnect.UseVisualStyleBackColor = true;
            btnConnect.Click += btnConnect_Click;
            // 
            // btnDisconnect
            // 
            btnDisconnect.Location = new Point(832, 18);
            btnDisconnect.Name = "btnDisconnect";
            btnDisconnect.Size = new Size(120, 28);
            btnDisconnect.TabIndex = 4;
            btnDisconnect.Text = "отключиться";
            btnDisconnect.UseVisualStyleBackColor = true;
            btnDisconnect.Click += btnDisconnect_Click;
            // 
            // cmdTables
            // 
            cmdTables.FormattingEnabled = true;
            cmdTables.Location = new Point(12, 22);
            cmdTables.Name = "cmdTables";
            cmdTables.Size = new Size(300, 23);
            cmdTables.TabIndex = 3;
            cmdTables.Text = "выберите таблицу";
            cmdTables.SelectedIndexChanged += cmdTables_SelectedIndexChanged;
            // 
            // btnSearch
            // 
            btnSearch.Location = new Point(736, 18);
            btnSearch.Name = "btnSearch";
            btnSearch.Size = new Size(80, 28);
            btnSearch.TabIndex = 2;
            btnSearch.Text = "найти";
            btnSearch.UseVisualStyleBackColor = true;
            btnSearch.Click += btnSearch_Click;
            // 
            // txtSearch
            // 
            txtSearch.Location = new Point(318, 23);
            txtSearch.Name = "txtSearch";
            txtSearch.Size = new Size(360, 23);
            txtSearch.TabIndex = 1;
            // Подписка на TextChanged удалена — поиск только по кнопке "найти"
            // txtSearch.TextChanged += txtSearch_TextChanged;
            // 
            // lblSearch
            // 
            lblSearch.AutoSize = true;
            lblSearch.Location = new Point(431, 0);
            lblSearch.Name = "lblSearch";
            lblSearch.Size = new Size(40, 15);
            lblSearch.TabIndex = 0;
            lblSearch.Text = "поиск";
            lblSearch.Click += lblSearch_Click;
            // 
            // dataGridView1
            // 
            dataGridView1.BackgroundColor = SystemColors.ControlLightLight;
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.GridColor = SystemColors.InactiveBorder;
            dataGridView1.Location = new Point(3, 86);
            dataGridView1.MultiSelect = false;
            dataGridView1.Name = "dataGridView1";
            dataGridView1.RowTemplate.Height = 100;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.Size = new Size(984, 486);
            dataGridView1.TabIndex = 1;
            dataGridView1.CellContentClick += dataGridView1_CellContentClick;
            dataGridView1.CellDoubleClick += dataGridView1_CellDoubleClick;
            // 
            // panelBottom
            // 
            panelBottom.Controls.Add(btnSort);
            panelBottom.Controls.Add(btnSave);
            panelBottom.Controls.Add(btnDelete);
            panelBottom.Controls.Add(btnEdit);
            panelBottom.Controls.Add(btnExportCsv);
            panelBottom.Controls.Add(buttnrefresh);
            panelBottom.Controls.Add(btnRefresh);
            panelBottom.Location = new Point(0, 572);
            panelBottom.Name = "panelBottom";
            panelBottom.Size = new Size(984, 88);
            panelBottom.TabIndex = 2;
            panelBottom.Paint += panelBottom_Paint;
            // 
            // btnSort
            // 
            btnSort.Location = new Point(752, 33);
            btnSort.Name = "btnSort";
            btnSort.Size = new Size(160, 32);
            btnSort.TabIndex = 6;
            btnSort.Text = "сортировка";
            btnSort.UseVisualStyleBackColor = true;
            btnSort.Click += btnSort_Click;
            // 
            // btnSave
            // 
            btnSave.Location = new Point(601, 33);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(100, 32);
            btnSave.TabIndex = 5;
            btnSave.Text = "сохранить";
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += btnSave_Click;
            // 
            // btnDelete
            // 
            btnDelete.Location = new Point(474, 33);
            btnDelete.Name = "btnDelete";
            btnDelete.Size = new Size(100, 32);
            btnDelete.TabIndex = 4;
            btnDelete.Text = "удалить";
            btnDelete.UseVisualStyleBackColor = true;
            btnDelete.Click += btnDelete_Click;
            // 
            // btnEdit
            // 
            btnEdit.Location = new Point(347, 33);
            btnEdit.Name = "btnEdit";
            btnEdit.Size = new Size(100, 32);
            btnEdit.TabIndex = 3;
            btnEdit.Text = "изменить";
            btnEdit.UseVisualStyleBackColor = true;
            btnEdit.Click += btnEdit_Click;
            // 
            // btnExportCsv
            // 
            btnExportCsv.Location = new Point(212, 33);
            btnExportCsv.Name = "btnExportCsv";
            btnExportCsv.Size = new Size(100, 32);
            btnExportCsv.TabIndex = 2;
            btnExportCsv.Text = "экспорт в CSV";
            btnExportCsv.UseVisualStyleBackColor = true;
            btnExportCsv.Click += btnExportCsv_Click;
            // 
            // buttnrefresh
            // 
            buttnrefresh.Location = new Point(68, 33);
            buttnrefresh.Name = "buttnrefresh";
            buttnrefresh.Size = new Size(100, 32);
            buttnrefresh.TabIndex = 1;
            buttnrefresh.Text = "обновить";
            buttnrefresh.UseVisualStyleBackColor = true;
            buttnrefresh.Click += buttnrefresh_Click;
            // 
            // btnRefresh
            // 
            btnRefresh.Location = new Point(452, 598);
            btnRefresh.Name = "btnRefresh";
            btnRefresh.Size = new Size(100, 32);
            btnRefresh.TabIndex = 0;
            btnRefresh.Text = "обновить";
            btnRefresh.UseVisualStyleBackColor = true;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(984, 659);
            Controls.Add(panelBottom);
            Controls.Add(dataGridView1);
            Controls.Add(paneltop);
            Name = "Form1";
            Text = "АИС школы";
            Load += Form1_Load;
            paneltop.ResumeLayout(false);
            paneltop.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            panelBottom.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel paneltop;
        private TextBox txtSearch;
        private Label lblSearch;
        private ComboBox cmdTables;
        private Button btnSearch;
        private DataGridView dataGridView1;
        private Button btnDisconnect;
        private Panel panelBottom;
        private Button buttnrefresh;
        private Button btnRefresh;
        private Button btnSort;
        private Button btnSave;
        private Button btnDelete;
        private Button btnEdit;
        private Button btnExportCsv;
        private Button btnConnect;
    }
}
