using System.IO;
using System.Linq;
using System.Text;

namespace ExportParametersCsv.Core
{
    public static class FileNameText
    {
        // Fixed set (Windows rules) united with whatever this platform reports, so the result is the same everywhere.
        private static readonly char[] Forbidden = new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' }
            .Union(Path.GetInvalidFileNameChars())
            .ToArray();

        /// <summary>
        /// Makes text safe to use as a file name: forbidden and control characters become '_',
        /// trailing dots and spaces are removed (Windows rejects them), and empty input falls back to <paramref name="fallback"/>.
        /// </summary>
        public static string Sanitize(string text, string fallback = "export")
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return fallback;
            }

            var builder = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                builder.Append(char.IsControl(c) || Forbidden.Contains(c) ? '_' : c);
            }

            string result = builder.ToString().TrimEnd('.', ' ');
            return result.Length == 0 ? fallback : result;
        }
    }
}
