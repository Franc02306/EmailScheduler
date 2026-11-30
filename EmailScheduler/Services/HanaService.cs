using EmailScheduler.Configuration;
using EmailScheduler.Helpers;
using System.Data;
using System.Data.Odbc;

namespace EmailScheduler.Services
{
    public class HanaService
    {
        private readonly string _connectionString;

        public HanaService(ConnectionStrings connectionStrings)
        {
            _connectionString = connectionStrings.HanaConnection;
        }

        /// <summary>
        /// Método para ejecutar una consulta SQL en la base de datos HANA y devolver los resultados en un DataTable
        /// </summary>
        public DataTable ExecuteQuery(string fileName, params OdbcParameter[] parameters)
        {
            var query = SqlHelper.LoadQuery(fileName);

            using var connection = new OdbcConnection(_connectionString);
            connection.Open();

            using var command = new OdbcCommand(query, connection);
            command.Parameters.AddRange(parameters);

            using var adapter = new OdbcDataAdapter(command);

            var table = new DataTable();
            adapter.Fill(table);

            return table;
        }

        /// <summary>
        /// Realizar una prueba de conexión a la base de datos HANA
        /// </summary>
        public bool TestConnection()
        {
            using var connection = new OdbcConnection(_connectionString);
            connection.Open();

            return connection.State == ConnectionState.Open;
        }
    }
}
