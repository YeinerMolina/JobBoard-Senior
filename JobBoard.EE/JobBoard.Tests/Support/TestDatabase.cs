using System;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace JobBoard.Tests.Support
{
    internal class TestDatabase
    {
        private const string ScriptDatabaseName = "elempleo";

        private readonly string _name = "JobBoardTests_" + Guid.NewGuid().ToString("N");
        private readonly string _masterConnectionString;

        public string ConnectionString { get; }

        public TestDatabase()
        {
            var builder = new SqlConnectionStringBuilder(ReadServerConnection()) { InitialCatalog = "master" };
            _masterConnectionString = builder.ConnectionString;

            builder.InitialCatalog = _name;
            ConnectionString = builder.ConnectionString;
        }

        public void Create()
        {
            var script = File.ReadAllText(RepositoryFiles.GetPath("scripts.sql"));

            // Sin este control, un cambio de nombre en el script haría que se ejecutara sobre la base real.
            if (!script.Contains($"CREATE DATABASE [{ScriptDatabaseName}]"))
                throw new InvalidOperationException($"scripts.sql ya no crea la base \"{ScriptDatabaseName}\"; revise TestDatabase.");

            script = script.Replace(ScriptDatabaseName, _name);

            using (var connection = OpenMaster())
            {
                // GO es un separador de las herramientas de SQL Server; el servidor no lo reconoce.
                foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline).Where(x => x.Trim() != ""))
                    Execute(connection, batch);
            }
        }

        public void Drop()
        {
            using (var connection = OpenMaster())
            {
                // SINGLE_USER cierra las conexiones que EF deja abiertas en el pool e impedirían el borrado.
                Execute(connection, $@"
                    IF DB_ID(N'{_name}') IS NOT NULL
                    BEGIN
                        ALTER DATABASE [{_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                        DROP DATABASE [{_name}];
                    END");
            }
        }

        private SqlConnection OpenMaster()
        {
            var connection = new SqlConnection(_masterConnectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch (SqlException ex)
            {
                connection.Dispose();
                throw new InvalidOperationException(
                    "No se pudo conectar al SQL Server de las pruebas. Revise que esté encendido y la conexión de " +
                    "JOBBOARD_TEST_CONNECTION o de JobBoard.Web/ConnectionStrings.config. Detalle: " + ex.Message, ex);
            }
        }

        private static string ReadServerConnection()
        {
            var fromEnvironment = Environment.GetEnvironmentVariable("JOBBOARD_TEST_CONNECTION");
            if (!string.IsNullOrWhiteSpace(fromEnvironment)) return fromEnvironment;

            var path = RepositoryFiles.GetPath("JobBoard.EE/JobBoard.Web/ConnectionStrings.config");
            if (!File.Exists(path))
                throw new InvalidOperationException(
                    "No hay conexión para las pruebas de base de datos. Defina la variable JOBBOARD_TEST_CONNECTION " +
                    "o cree JobBoard.Web/ConnectionStrings.config a partir de ConnectionStrings.example.config.");

            return XDocument.Load(path).Descendants("add")
                .Single(x => (string)x.Attribute("name") == "AppDbConnection")
                .Attribute("connectionString").Value;
        }

        private static void Execute(SqlConnection connection, string sql)
        {
            using (var command = new SqlCommand(sql, connection))
                command.ExecuteNonQuery();
        }
    }
}
