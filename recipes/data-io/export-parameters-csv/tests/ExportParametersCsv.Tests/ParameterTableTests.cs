using System.Collections.Generic;
using System.IO;
using System.Linq;
using ExportParametersCsv.Core;
using Xunit;

namespace ExportParametersCsv.Tests
{
    public class ParameterTableTests
    {
        private static KeyValuePair<string, string> P(string name, string value) =>
            new KeyValuePair<string, string>(name, value);

        private static string Render(ParameterTable table)
        {
            using (var writer = new StringWriter())
            {
                table.WriteTo(writer);
                return writer.ToString();
            }
        }

        [Fact]
        public void Empty_table_writes_only_the_fixed_header()
        {
            Assert.Equal("Id,Name,CategoryName\r\n", Render(new ParameterTable()));
        }

        [Fact]
        public void Parameter_columns_follow_the_fixed_columns_in_first_seen_order()
        {
            var table = new ParameterTable();
            table.AddRow("1", "Wall A", "Walls", new[] { P("Width", "200"), P("Comments", "x") });
            table.AddRow("2", "Wall B", "Walls", new[] { P("Mark", "M1"), P("Width", "300") });

            Assert.Equal(new[] { "Id", "Name", "CategoryName", "Width", "Comments", "Mark" }, table.Columns.ToArray());
        }

        [Fact]
        public void Missing_cells_are_empty()
        {
            var table = new ParameterTable();
            table.AddRow("1", "A", "Walls", new[] { P("Width", "200") });
            table.AddRow("2", "B", "Walls", new[] { P("Mark", "M1") });

            Assert.Equal(
                "Id,Name,CategoryName,Width,Mark\r\n" +
                "1,A,Walls,200,\r\n" +
                "2,B,Walls,,M1\r\n",
                Render(table));
        }

        [Fact]
        public void Duplicate_parameter_name_in_one_row_keeps_the_first_value()
        {
            var table = new ParameterTable();
            table.AddRow("1", "A", "Walls", new[] { P("Mark", "first"), P("Mark", "second") });

            Assert.Equal("Id,Name,CategoryName,Mark\r\n1,A,Walls,first\r\n", Render(table));
        }

        [Fact]
        public void Parameter_named_like_a_fixed_column_does_not_add_a_column_or_replace_the_value()
        {
            var table = new ParameterTable();
            table.AddRow("1", "Real name", "Walls", new[] { P("Name", "param value"), P("Id", "999") });

            Assert.Equal("Id,Name,CategoryName\r\n1,Real name,Walls\r\n", Render(table));
        }

        [Fact]
        public void Null_values_become_empty_cells()
        {
            var table = new ParameterTable();
            table.AddRow(null, null, null, new[] { P("Mark", null) });

            Assert.Equal("Id,Name,CategoryName,Mark\r\n,,,\r\n", Render(table));
        }

        [Fact]
        public void Null_parameter_list_is_allowed()
        {
            var table = new ParameterTable();
            table.AddRow("1", "A", "Walls", null);

            Assert.Equal(1, table.RowCount);
            Assert.Equal("Id,Name,CategoryName\r\n1,A,Walls\r\n", Render(table));
        }

        [Fact]
        public void Parameter_with_null_name_is_ignored()
        {
            var table = new ParameterTable();
            table.AddRow("1", "A", "Walls", new[] { P(null, "x"), P("Mark", "M1") });

            Assert.Equal(new[] { "Id", "Name", "CategoryName", "Mark" }, table.Columns.ToArray());
        }

        [Fact]
        public void Header_and_all_fixed_values_are_escaped_not_only_parameter_values()
        {
            var table = new ParameterTable();
            table.AddRow("1", "Wall, \"exterior\"", "Walls", new[] { P("Fire, rating", "2\nhours") });

            Assert.Equal(
                "Id,Name,CategoryName,\"Fire, rating\"\r\n" +
                "1,\"Wall, \"\"exterior\"\"\",Walls,\"2\nhours\"\r\n",
                Render(table));
        }

        [Fact]
        public void Parameter_names_are_case_sensitive()
        {
            var table = new ParameterTable();
            table.AddRow("1", "A", "Walls", new[] { P("mark", "lower"), P("Mark", "upper") });

            Assert.Equal(new[] { "Id", "Name", "CategoryName", "mark", "Mark" }, table.Columns.ToArray());
        }

        [Fact]
        public void Lines_end_with_crlf()
        {
            var table = new ParameterTable();
            table.AddRow("1", "A", "Walls", null);

            Assert.DoesNotContain("\n", Render(table).Replace("\r\n", string.Empty));
        }

        [Fact]
        public void Save_writes_utf8_with_byte_order_mark_and_keeps_non_ascii_text()
        {
            string path = Path.Combine(Path.GetTempPath(), "exportparameterscsv-" + System.Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                var table = new ParameterTable();
                table.AddRow("1", "墙 Wall é", "Walls", null);
                table.Save(path);

                byte[] bytes = File.ReadAllBytes(path);
                Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
                Assert.Contains("墙 Wall é", File.ReadAllText(path));
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
