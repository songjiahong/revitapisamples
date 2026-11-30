using ExportParametersCsv.Core;
using Xunit;

namespace ExportParametersCsv.Tests
{
    public class FileNameTextTests
    {
        [Theory]
        [InlineData("Project1", "Project1")]
        [InlineData("Office: Level 1/2", "Office_ Level 1_2")]
        [InlineData("a\\b*c?d\"e<f>g|h", "a_b_c_d_e_f_g_h")]
        [InlineData("name with trailing dots...", "name with trailing dots")]
        [InlineData("name with trailing space ", "name with trailing space")]
        [InlineData("tab\there", "tab_here")]
        [InlineData("项目 A", "项目 A")]
        public void Sanitize_replaces_forbidden_characters(string input, string expected)
        {
            Assert.Equal(expected, FileNameText.Sanitize(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("...")]
        public void Sanitize_uses_the_fallback_when_nothing_usable_is_left(string input)
        {
            Assert.Equal("export", FileNameText.Sanitize(input));
            Assert.Equal("fallback", FileNameText.Sanitize(input, "fallback"));
        }
    }
}
