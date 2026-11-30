using ExportParametersCsv.Core;
using Xunit;

namespace ExportParametersCsv.Tests
{
    public class CsvTextTests
    {
        [Theory]
        [InlineData(null, "")]
        [InlineData("", "")]
        [InlineData("plain", "plain")]
        [InlineData("  spaces kept  ", "  spaces kept  ")]
        [InlineData("a,b", "\"a,b\"")]
        [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
        [InlineData("line1\nline2", "\"line1\nline2\"")]
        [InlineData("line1\r\nline2", "\"line1\r\nline2\"")]
        [InlineData("only\rcr", "\"only\rcr\"")]
        [InlineData("\"", "\"\"\"\"")]
        public void Escape_follows_csv_rules(string input, string expected)
        {
            Assert.Equal(expected, CsvText.Escape(input));
        }
    }
}
