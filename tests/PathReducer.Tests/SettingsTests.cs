using System.Linq;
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
        public void The_row_keys_are_unique_to_this_extension_and_to_each_other()
        {
            var keys = new[] { Settings.ToleranceKey, Settings.GenerateReportsKey, Settings.ModeKey };
            Assert.All(keys, k => Assert.StartsWith("PathReducer", k));
            Assert.Equal(keys.Length, keys.Distinct().Count());
        }

        [Theory]
        [InlineData("None", OptimisationMode.None)]
        [InlineData("Common Line Cutting", OptimisationMode.CommonLineCutting)]
        [InlineData("linear", OptimisationMode.Linear)]
        [InlineData(" LINEAR ", OptimisationMode.Linear)]
        public void ParseMode_reads_the_list_choices(string value, OptimisationMode expected)
        {
            Assert.Equal(expected, Settings.ParseMode(value, OptimisationMode.None));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Rotary")]
        public void ParseMode_falls_back_for_anything_else(string value)
        {
            Assert.Equal(OptimisationMode.Linear, Settings.ParseMode(value, OptimisationMode.Linear));
        }

        [Fact]
        public void Every_choice_in_the_list_is_understood()
        {
            var items = Settings.ModeListItems.Split(';');
            Assert.Equal(3, items.Length);
            Assert.Equal(items.Length, items.Select(i => Settings.ParseMode(i, (OptimisationMode)(-1))).Distinct().Count());
            Assert.DoesNotContain((OptimisationMode)(-1), items.Select(i => Settings.ParseMode(i, (OptimisationMode)(-1))));
        }

        [Theory]
        [InlineData("0.01", 0.01)]
        [InlineData(" 0.005 ", 0.005)]
        [InlineData("1e-3", 0.001)]
        public void ParseTolerance_reads_numbers(string value, double expected)
        {
            Assert.Equal(expected, Settings.ParseTolerance(value, 99), 12);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("Infinity")]
        public void ParseTolerance_falls_back_for_unusable_values(string value)
        {
            Assert.Equal(0.25, Settings.ParseTolerance(value, 0.25));
        }

        [Fact]
        public void Apply_sets_the_option_a_caption_names_and_ignores_others()
        {
            var options = new OptimisationOptions();
            Settings.Apply(options, Settings.ToleranceCaption, "0.02");
            Settings.Apply(options, Settings.GenerateReportsCaption, "True");
            Settings.Apply(options, Settings.ModeCaption, "Linear");
            Settings.Apply(options, "Something else", "x");
            Assert.Equal(0.02, options.Tolerance);
            Assert.True(options.GenerateReports);
            Assert.Equal(OptimisationMode.Linear, options.Mode);
        }

        [Fact]
        public void The_defaults_do_nothing_until_the_user_chooses()
        {
            var options = new OptimisationOptions();
            Assert.Equal(OptimisationMode.None, options.Mode);
            Assert.False(options.GenerateReports);
            Assert.Equal(0.005, options.Tolerance);
        }

        [Fact]
        public void The_extension_version_is_positive()
        {
            Assert.True(Settings.ExtensionVersion > 0);
        }
    }
}
