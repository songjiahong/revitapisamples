using System;

namespace ExportParametersCsv.Core
{
    public static class CsvText
    {
        private static readonly char[] CharsThatForceQuoting = { ',', '"', '\r', '\n' };

        /// <summary>
        /// Escapes one field for CSV (RFC 4180 style): doubles quotes and wraps the field in quotes
        /// when it contains a comma, a quote, CR or LF. Null becomes an empty field.
        /// </summary>
        public static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            string escaped = value.Replace("\"", "\"\"");
            return value.IndexOfAny(CharsThatForceQuoting) >= 0 ? "\"" + escaped + "\"" : escaped;
        }
    }
}
