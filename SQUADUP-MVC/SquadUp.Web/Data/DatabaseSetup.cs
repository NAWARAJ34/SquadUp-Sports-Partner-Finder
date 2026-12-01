// OWNER: TEAM FILE (shared skeleton - everyone)
// =====================================================================
// DATA LAYER - DatabaseSetup
// TEAM FILE (shared skeleton)
// Runs once when the website starts (if "Database:AutoSetup" is true):
//   1. creates the database if it does not exist
//   2. runs EVERY .sql file in the Database folder in name order:
//        11-13  tables            (Admin = Players, Management = Games, Registration = Registrations)
//        21-23  stored procedures
//      so each component just drops its own scripts into the folder.
//   No demo accounts or sample rows are inserted - the team adds its own data.
//   Files starting with 99_ (e.g. the reset script) are never run automatically.
// Nothing here ever deletes data.
// =====================================================================

using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SquadUp.Web.Data
{
    public static class DatabaseSetup
    {
        public static void Run(string connectionString, string scriptFolder)
        {
            try
            {
                CreateDatabaseIfMissing(connectionString);

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    // All member scripts, in name order (11, 12, 13, 21 ...)
                    string[] files = Directory.GetFiles(scriptFolder, "*.sql")
                        .Where(f => !Path.GetFileName(f).StartsWith("99_"))
                        .OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal)
                        .ToArray();

                    foreach (string file in files)
                    {
                        Console.WriteLine("SQUADUP: running " + Path.GetFileName(file));
                        RunScript(connection, file);
                    }
                }
                Console.WriteLine("SQUADUP: database is ready.");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine();
                Console.WriteLine("SQUADUP could not set up the database.");
                Console.WriteLine("Reason: " + ex.Message);
                Console.WriteLine("Check the connection string in SquadUp.Web/appsettings.json");
                Console.WriteLine("and that SQL Server / LocalDB is installed and running (see SETUP-GUIDE.md).");
                Console.ResetColor();
                throw;
            }
        }

        // Connects to "master" and creates the database named in the connection string
        private static void CreateDatabaseIfMissing(string connectionString)
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            string databaseName = builder.InitialCatalog;
            builder.InitialCatalog = "master";

            using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
            using (SqlCommand command = new SqlCommand(
                "IF DB_ID(@Name) IS NULL " +
                "BEGIN " +
                "  DECLARE @Sql NVARCHAR(400) = N'CREATE DATABASE ' + QUOTENAME(@Name); " +
                "  EXEC (@Sql); " +
                "END", connection))
            {
                command.Parameters.AddWithValue("@Name", databaseName);
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        // SQL scripts use "GO" to separate batches, so split on those lines
        private static void RunScript(SqlConnection connection, string path)
        {
            string sql = File.ReadAllText(path);
            string[] batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            foreach (string batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch))
                {
                    continue;
                }
                using (SqlCommand command = new SqlCommand(batch, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
