using System.IO;
using Xunit;

namespace PathReducer.Tests
{
    public class ReportPathsTests
    {
        [Fact]
        public void The_folder_is_report_location_job_name_and_ReportsPreOptimisation()
        {
            Assert.Equal(Path.Combine(@"C:\Reports", "Job1", "ReportsPreOptimisation"),
                         ReportPaths.PreOptimisationFolder(@"C:\Reports", "Job1"));
        }

        [Theory]
        [InlineData(null, "Job1")]
        [InlineData("", "Job1")]
        [InlineData(@"C:\Reports", null)]
        [InlineData(@"C:\Reports", " ")]
        [InlineData(@"C:\Reports", "..")]
        [InlineData(@"C:\Reports", "a|b")]
        [InlineData(@"C:\Reports", @"..\evil")]
        public void Unusable_input_gives_null(string location, string job)
        {
            Assert.Null(ReportPaths.PreOptimisationFolder(location, job));
        }
    }
}
