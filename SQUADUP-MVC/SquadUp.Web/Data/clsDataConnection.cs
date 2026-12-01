// OWNER: TEAM FILE (shared skeleton - everyone)
// =====================================================================
// DATA LAYER - clsDataConnection
// The ONLY class that talks to SQL Server.
// Usage (same idea as the module's address book example):
//
//     clsDataConnection db = new clsDataConnection();
//     db.AddParameter("@PlayerID", 5);
//     db.Execute("sproc_Players_FilterByPlayerID");
//     if (db.Count == 1) { DataRow row = db.DataTable.Rows[0]; ... }
//
// Everything runs as a stored procedure with parameters,
// so user input can never be executed as SQL (no SQL injection).
// =====================================================================

using System.Data;
using Microsoft.Data.SqlClient;

namespace SquadUp.Web.Data
{
    public class clsDataConnection
    {
        // Set once in Program.cs from appsettings.json
        public static string ConnectionString { get; set; } = "";

        // Parameters waiting to be sent with the next stored procedure
        private readonly List<SqlParameter> parameters = new List<SqlParameter>();

        // The rows returned by the last stored procedure
        public DataTable DataTable { get; private set; } = new DataTable();

        // Number of rows returned by the last stored procedure
        public int Count
        {
            get { return DataTable.Rows.Count; }
        }

        // Adds a parameter. A null value is sent to SQL Server as NULL.
        public void AddParameter(string name, object value)
        {
            parameters.Add(new SqlParameter(name, value ?? DBNull.Value));
        }

        // Runs a stored procedure and stores any rows it returns in DataTable
        public int Execute(string storedProcedureName)
        {
            using (SqlConnection connection = new SqlConnection(ConnectionString))
            using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddRange(parameters.ToArray());

                SqlDataAdapter adapter = new SqlDataAdapter(command);
                DataTable = new DataTable();
                adapter.Fill(DataTable);   // opens and closes the connection for us

                // Detach the parameters so this object can be used again
                command.Parameters.Clear();
                parameters.Clear();
            }
            return Count;
        }

        // Runs a stored procedure that returns ONE number (e.g. a new ID or a count)
        public int ExecuteScalar(string storedProcedureName)
        {
            Execute(storedProcedureName);
            if (Count == 0 || DataTable.Rows[0][0] == DBNull.Value)
            {
                return 0;
            }
            return Convert.ToInt32(DataTable.Rows[0][0]);
        }
    }
}
