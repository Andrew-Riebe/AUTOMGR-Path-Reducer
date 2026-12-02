using Xunit;

namespace PathReducer.Tests
{
    public class SettingsTests
    {
        [Theory]
        [InlineData("True", true)]
        [InlineData("true", true)]
        [InlineData(" Yes ", true)]
        [InlineData("1", true)]
        [InlineData("-1", true)]
        [InlineData("False", false)]
        [InlineData("no", false)]
        [InlineData("0", false)]
        public void ParseBoolean_reads_the_usual_spellings(string value, bool expected)
        {
            Assert.Equal(expected, Settings.ParseBoolean(value, !expected));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("maybe")]
        public void ParseBoolean_falls_back_for_anything_else(string value)
        {
            Assert.True(Settings.ParseBoolean(value, true));
            Assert.False(Settings.ParseBoolean(value, false));
        }

        [Fact]
        public void The_enabled_key_is_unique_to_this_extension()
        {
            Assert.StartsWith("PathReducer", Settings.EnabledKey);
        }

        [Fact]
        public void The_extension_version_is_positive()
        {
            Assert.True(Settings.ExtensionVersion > 0);
        }
    }
}
