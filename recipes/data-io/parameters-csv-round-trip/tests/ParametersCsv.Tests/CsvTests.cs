using System.Collections.Generic;
using ParametersCsv.Core;
using Xunit;

namespace ParametersCsv.Tests
{
    public class CsvTests
    {
        [Fact]
        public void Escape_quotes_fields_with_comma_quote_or_newline()
        {
            Assert.Equal("a", Csv.Escape("a"));
            Assert.Equal("\"a,b\"", Csv.Escape("a,b"));
            Assert.Equal("\"say \"\"hi\"\"\"", Csv.Escape("say \"hi\""));
            Assert.Equal("\"a\nb\"", Csv.Escape("a\nb"));
            Assert.Equal("", Csv.Escape(null));
        }

        [Fact]
        public void Parse_roundtrips_escaped_fields()
        {
            string line = Csv.Line("id", "a,b", "say \"hi\"", "x\r\ny", "");
            List<string[]> rows = Csv.Parse(line + "\r\n");
            Assert.Single(rows);
            Assert.Equal(new[] { "id", "a,b", "say \"hi\"", "x\r\ny", "" }, rows[0]);
        }

        [Fact]
        public void Parse_ignores_bom_and_blank_lines_and_handles_lf_and_crlf()
        {
            List<string[]> rows = Csv.Parse("\uFEFFa,b\r\n\r\nc,d\ne,f");
            Assert.Equal(3, rows.Count);
            Assert.Equal(new[] { "c", "d" }, rows[1]);
            Assert.Equal(new[] { "e", "f" }, rows[2]);
        }

        [Fact]
        public void FromCsv_reads_columns_by_header_in_any_order()
        {
            List<int> bad;
            List<ChangeRow> rows = ChangeRow.FromCsv("Value,UniqueId,Parameter\r\nD-101,u1,Mark\r\n", out bad);
            Assert.Empty(bad);
            Assert.Single(rows);
            Assert.Equal("u1", rows[0].UniqueId);
            Assert.Equal("Mark", rows[0].ParameterName);
            Assert.Equal("D-101", rows[0].Text);
        }

        [Fact]
        public void FromCsv_reports_missing_header_and_bad_rows()
        {
            List<int> bad;
            Assert.Empty(ChangeRow.FromCsv("a,b,c\r\n1,2,3\r\n", out bad));
            Assert.Equal(new[] { 1 }, bad);

            ChangeRow.FromCsv("UniqueId,Parameter,Value\r\n,Mark,x\r\nu2,Mark,y\r\n", out bad);
            Assert.Equal(new[] { 2 }, bad);
        }

        [Fact]
        public void FromCsv_keeps_empty_value_so_a_parameter_can_be_cleared()
        {
            List<int> bad;
            List<ChangeRow> rows = ChangeRow.FromCsv("UniqueId,Parameter,Value\r\nu1,Comments,\r\n", out bad);
            Assert.Single(rows);
            Assert.Equal("", rows[0].Text);
        }
    }
}
