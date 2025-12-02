using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using FirebirdSql.Data.FirebirdClient;

namespace aisshkoli.Data
{
    internal static class Procedures
    {
        // ”ниверсальный fill дл€ SELECT * FROM proc
        private static Task<DataTable> FillTableAsync(string sql, params FbParameter[]? parameters) =>
            Task.Run(() =>
            {
                var dt = new DataTable();
                using var conn = FirebirdProvider.CreateConnection();
                conn.Open();
                using var cmd = new FbCommand(sql, conn);
                if (parameters != null && parameters.Any())
                    cmd.Parameters.AddRange(parameters);
                using var da = new FbDataAdapter(cmd);
                da.Fill(dt);
                return dt;
            });

        // ”ниверсальный вызов хранимой процедуры (не возвращающей набор)
        private static async Task ExecuteProcedureAsync(string procName, params FbParameter[]? parameters)
        {
            using var conn = FirebirdProvider.CreateConnection();
            await conn.OpenAsync().ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = procName;
            if (parameters != null && parameters.Any())
                cmd.Parameters.AddRange(parameters);
            await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        // ADD / UPDATE / DELETE процедуры (возвращают Task)
        public static Task AddStudentAsync(string lastName, string firstName, string middleName, DateTime? birthDate, string? phone, string? email, int classId) =>
            ExecuteProcedureAsync("ADD_STUDENT",
                new FbParameter("@P_LASTNAME", FbDbType.VarChar) { Value = lastName ?? string.Empty },
                new FbParameter("@P_FIRSTNAME", FbDbType.VarChar) { Value = firstName ?? string.Empty },
                new FbParameter("@P_MIDDLENAME", FbDbType.VarChar) { Value = middleName ?? (object)DBNull.Value },
                new FbParameter("@P_BIRTHDATE", FbDbType.Date) { Value = birthDate ?? (object)DBNull.Value },
                new FbParameter("@P_PHONE", FbDbType.VarChar) { Value = phone ?? (object)DBNull.Value },
                new FbParameter("@P_EMAIL", FbDbType.VarChar) { Value = email ?? (object)DBNull.Value },
                new FbParameter("@P_CLASSID", FbDbType.Integer) { Value = classId }
            );

        public static Task AddSubjectAsync(string name, int hours, int? teacherId) =>
            ExecuteProcedureAsync("ADD_SUBJECT",
                new FbParameter("@P_NAME", FbDbType.VarChar) { Value = name ?? string.Empty },
                new FbParameter("@P_HOURS", FbDbType.Integer) { Value = hours },
                new FbParameter("@P_TEACHERID", FbDbType.Integer) { Value = teacherId ?? (object)DBNull.Value }
            );

        public static Task AddTeacherAsync(string lastName, string firstName, string middleName, string? position, string? phone) =>
            ExecuteProcedureAsync("ADD_TEACHER",
                new FbParameter("@P_LASTNAME", FbDbType.VarChar) { Value = lastName ?? string.Empty },
                new FbParameter("@P_FIRSTNAME", FbDbType.VarChar) { Value = firstName ?? string.Empty },
                new FbParameter("@P_MIDDLENAME", FbDbType.VarChar) { Value = middleName ?? (object)DBNull.Value },
                new FbParameter("@P_POSITION", FbDbType.VarChar) { Value = position ?? (object)DBNull.Value },
                new FbParameter("@P_PHONE", FbDbType.VarChar) { Value = phone ?? (object)DBNull.Value }
            );

        public static Task DeleteStudentCascadeAsync(int studentId) =>
            ExecuteProcedureAsync("DELETE_STUDENT_CASCADE",
                new FbParameter("@P_STUDENTID", FbDbType.Integer) { Value = studentId }
            );

        public static Task DeleteTeacherCascadeAsync(int teacherId) =>
            ExecuteProcedureAsync("DELETE_TEACHER_CASCADE",
                new FbParameter("@P_TEACHERID", FbDbType.Integer) { Value = teacherId }
            );

        public static Task UpdateStudentAsync(int studentId, string? phone, string? email) =>
            ExecuteProcedureAsync("UPDATE_STUDENT",
                new FbParameter("@P_STUDENTID", FbDbType.Integer) { Value = studentId },
                new FbParameter("@P_PHONE", FbDbType.VarChar) { Value = phone ?? (object)DBNull.Value },
                new FbParameter("@P_EMAIL", FbDbType.VarChar) { Value = email ?? (object)DBNull.Value }
            );

        public static Task UpdateTeacherAsync(int teacherId, string? position, string? phone) =>
            ExecuteProcedureAsync("UPDATE_TEACHER",
                new FbParameter("@P_TEACHERID", FbDbType.Integer) { Value = teacherId },
                new FbParameter("@P_POSITION", FbDbType.VarChar) { Value = position ?? (object)DBNull.Value },
                new FbParameter("@P_PHONE", FbDbType.VarChar) { Value = phone ?? (object)DBNull.Value }
            );

        // SELECT-процедуры Ч возвращают DataTable (используйте SELECT * FROM PROC([param]))
        public static Task<DataTable> GetAllStudentsAsync() =>
            FillTableAsync("SELECT * FROM GET_ALL_STUDENTS");

        public static Task<DataTable> GetAllSubjectsAsync() =>
            FillTableAsync("SELECT * FROM GET_ALL_SUBJECTS");

        public static Task<DataTable> GetAllTeachersAsync() =>
            FillTableAsync("SELECT * FROM GET_ALL_TEACHERS");

        public static Task<DataTable> GetGradesByValueAsync(int grade) =>
            FillTableAsync("SELECT * FROM GET_GRADES_BY_VALUE(@P_GRADE)",
                new FbParameter("@P_GRADE", FbDbType.Integer) { Value = grade });

        public static Task<DataTable> GetJournalForSubjectAsync(int subjectId) =>
            FillTableAsync("SELECT * FROM GET_JOURNAL_FOR_SUBJECT(@P_SUBJECTID)",
                new FbParameter("@P_SUBJECTID", FbDbType.Integer) { Value = subjectId });

        public static Task<DataTable> GetStudentsByClassAsync(int classId) =>
            FillTableAsync("SELECT * FROM GET_STUDENTS_BY_CLASS(@P_CLASSID)",
                new FbParameter("@P_CLASSID", FbDbType.Integer) { Value = classId });

        public static Task<DataTable> GetStudentAchievementsAsync(int studentId) =>
            FillTableAsync("SELECT * FROM GET_STUDENT_ACHIEVEMENTS(@P_STUDENTID)",
                new FbParameter("@P_STUDENTID", FbDbType.Integer) { Value = studentId });

        public static Task<DataTable> GetStudentCardAsync(int studentId) =>
            FillTableAsync("SELECT * FROM GET_STUDENT_CARD(@P_STUDENTID)",
                new FbParameter("@P_STUDENTID", FbDbType.Integer) { Value = studentId });

        public static Task<DataTable> GetStudentGradesAsync(int studentId) =>
            FillTableAsync("SELECT * FROM GET_STUDENT_GRADES(@P_STUDENTID)",
                new FbParameter("@P_STUDENTID", FbDbType.Integer) { Value = studentId });

        public static Task<DataTable> GetStudentPerformanceAsync(int studentId) =>
            FillTableAsync("SELECT * FROM GET_STUDENT_PERFORMANCE(@P_STUDENTID)",
                new FbParameter("@P_STUDENTID", FbDbType.Integer) { Value = studentId });

        public static Task<DataTable> GetSubjectInfoAsync(int subjectId) =>
            FillTableAsync("SELECT * FROM GET_SUBJECT_INFO(@P_SUBJECTID)",
                new FbParameter("@P_SUBJECTID", FbDbType.Integer) { Value = subjectId });

        public static Task<DataTable> GetTeacherCardAsync(int teacherId) =>
            FillTableAsync("SELECT * FROM GET_TEACHER_CARD(@P_TEACHERID)",
                new FbParameter("@P_TEACHERID", FbDbType.Integer) { Value = teacherId });

        public static Task<DataTable> GetTeacherSubjectsAsync(int teacherId) =>
            FillTableAsync("SELECT * FROM GET_TEACHER_SUBJECTS(@P_TEACHERID)",
                new FbParameter("@P_TEACHERID", FbDbType.Integer) { Value = teacherId });

        public static Task<DataTable> GetTop5StudentsAsync() =>
            FillTableAsync("SELECT * FROM GET_TOP5_STUDENTS");
    }
}