using System;
using System.Threading.Tasks;
using FirebirdSql.Data.FirebirdClient;

namespace aisshkoli.Data
{
    internal static class FirebirdProvider
    {
        // Строка подключения соответствует вашим параметрам:
        // SET NAMES NONE -> Charset=NONE
        // SET SQL DIALECT 3 -> Dialect=3
        // Host и порт указаны явно
        private static readonly string ConnectionString =
            "Server=localhost;Port=3050;Database=C:\\Users\\S7ner\\Desktop\\dnevnik\\SCHOOL_AIS.FDB;User=sysdba;Password=masterkey;Dialect=3;Charset=NONE;Pooling=false;";

        /// <summary>
        /// Создаёт экземпляр соединения (не открывает).
        /// </summary>
        public static FbConnection CreateConnection() =>
            new FbConnection(ConnectionString);

        /// <summary>
        /// Открывает соединение асинхронно.
        /// Вызовщик обязан закрыть соединение (using или Close).
        /// </summary>
        public static async Task<FbConnection> OpenConnectionAsync()
        {
            var conn = CreateConnection();
            await conn.OpenAsync().ConfigureAwait(false);
            return conn;
        }

        /// <summary>
        /// Открывает соединение синхронно.
        /// </summary>
        public static FbConnection OpenConnection()
        {
            var conn = CreateConnection();
            conn.Open();
            return conn;
        }
    }
}