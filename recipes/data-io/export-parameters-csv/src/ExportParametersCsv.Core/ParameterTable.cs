using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ExportParametersCsv.Core
{
    /// <summary>
    /// Collects rows of (Id, Name, CategoryName + any number of named parameter values) and writes them as CSV.
    /// The first three columns are fixed; every other column appears in the order a parameter name was first seen.
    /// </summary>
    public sealed class ParameterTable
    {
        public const string IdColumn = "Id";
        public const string NameColumn = "Name";
        public const string CategoryColumn = "CategoryName";

        private const string LineBreak = "\r\n";

        private readonly List<string> _columns = new List<string> { IdColumn, NameColumn, CategoryColumn };
        private readonly HashSet<string> _columnSet = new HashSet<string>(StringComparer.Ordinal) { IdColumn, NameColumn, CategoryColumn };
        private readonly List<Dictionary<string, string>> _rows = new List<Dictionary<string, string>>();

        public IReadOnlyList<string> Columns => _columns;

        public int RowCount => _rows.Count;

        /// <summary>
        /// Adds one row. If a parameter name repeats within the row, the first value wins. A parameter
        /// named like a fixed column (Id, Name, CategoryName) never replaces the fixed value.
        /// </summary>
        public void AddRow(string id, string name, string categoryName, IEnumerable<KeyValuePair<string, string>> parameters)
        {
            var row = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [IdColumn] = id,
                [NameColumn] = name,
                [CategoryColumn] = categoryName,
            };

            if (parameters != null)
            {
                foreach (KeyValuePair<string, string> parameter in parameters)
                {
                    if (parameter.Key == null)
                    {
                        continue;
                    }

                    if (_columnSet.Add(parameter.Key))
                    {
                        _columns.Add(parameter.Key);
                    }

                    if (!row.ContainsKey(parameter.Key))
                    {
                        row.Add(parameter.Key, parameter.Value);
                    }
                }
            }

            _rows.Add(row);
        }

        /// <summary>Writes the header and all rows, one record per line, separated by CRLF.</summary>
        public void WriteTo(TextWriter writer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            writer.Write(string.Join(",", _columns.Select(CsvText.Escape)));
            writer.Write(LineBreak);

            foreach (Dictionary<string, string> row in _rows)
            {
                IEnumerable<string> cells = _columns.Select(column =>
                    row.TryGetValue(column, out string value) ? CsvText.Escape(value) : string.Empty);
                writer.Write(string.Join(",", cells));
                writer.Write(LineBreak);
            }
        }

        /// <summary>Saves as UTF-8 with a byte order mark so Excel detects the encoding.</summary>
        public void Save(string path)
        {
            using (var writer = new StreamWriter(path, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
            {
                WriteTo(writer);
            }
        }
    }
}
