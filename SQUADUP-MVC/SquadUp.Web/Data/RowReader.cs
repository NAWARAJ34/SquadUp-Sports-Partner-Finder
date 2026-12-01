// OWNER: TEAM FILE (shared skeleton - everyone)
// =====================================================================
// DATA LAYER - RowReader
// Small helpers that read a value from a DataRow safely.
// If the column is missing or NULL they return a sensible default,
// so the model classes do not need lots of "DBNull" checks.
// =====================================================================

using System.Data;

namespace SquadUp.Web.Data
{
    public static class RowReader
    {
        private static bool HasValue(DataRow row, string column)
        {
            return row.Table.Columns.Contains(column) && row[column] != DBNull.Value;
        }

        public static string Text(DataRow row, string column)
        {
            return HasValue(row, column) ? row[column].ToString() : "";
        }

        public static int Number(DataRow row, string column)
        {
            return HasValue(row, column) ? Convert.ToInt32(row[column]) : 0;
        }

        public static bool Flag(DataRow row, string column)
        {
            return HasValue(row, column) && Convert.ToBoolean(row[column]);
        }

        public static DateTime Date(DataRow row, string column)
        {
            return HasValue(row, column) ? Convert.ToDateTime(row[column]) : DateTime.MinValue;
        }
    }
}
