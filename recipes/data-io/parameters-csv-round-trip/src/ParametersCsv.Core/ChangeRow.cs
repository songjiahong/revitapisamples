using System.Collections.Generic;

namespace ParametersCsv.Core
{
    /// <summary>One requested change: element UniqueId, parameter name, new text.</summary>
    public class ChangeRow
    {
        public string UniqueId;
        public string ParameterName;
        public string Text;

        /// <summary>
        /// Reads rows from CSV with the columns UniqueId,Parameter,Value (header required, any column order).
        /// Rows with an empty UniqueId or Parameter are returned in <paramref name="badRows"/> as 1-based line numbers.
        /// </summary>
        public static List<ChangeRow> FromCsv(string text, out List<int> badRows)
        {
            badRows = new List<int>();
            var result = new List<ChangeRow>();
            List<string[]> rows = Csv.Parse(text);
            if (rows.Count == 0) return result;

            int idCol = Find(rows[0], "UniqueId"), parCol = Find(rows[0], "Parameter"), valCol = Find(rows[0], "Value");
            if (idCol < 0 || parCol < 0 || valCol < 0)
            {
                badRows.Add(1);
                return result;
            }

            for (int i = 1; i < rows.Count; i++)
            {
                string[] r = rows[i];
                string id = Cell(r, idCol), par = Cell(r, parCol);
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(par))
                {
                    badRows.Add(i + 1);
                    continue;
                }
                result.Add(new ChangeRow { UniqueId = id.Trim(), ParameterName = par.Trim(), Text = Cell(r, valCol) });
            }
            return result;
        }

        private static int Find(string[] header, string name)
        {
            for (int i = 0; i < header.Length; i++)
                if (string.Equals(header[i].Trim(), name, System.StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private static string Cell(string[] row, int col)
        {
            return col < row.Length ? row[col] : string.Empty;
        }
    }
}
