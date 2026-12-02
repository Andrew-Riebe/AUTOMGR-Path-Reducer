using Xunit;

namespace PathReducer.Tests
{
    public class JobLogTests
    {
        [Fact]
        public void The_processing_log_is_in_the_job_folder_under_the_drawing_output_folder()
        {
            Assert.Equal(@"D:\Output\Job 1\Job 1.log", JobLog.ProcessingLogPath(@"D:\Output", "Job 1"));
            Assert.Equal(@"D:\Output\Job 1\Job 1.log", JobLog.ProcessingLogPath(@"D:\Output\", "Job 1"));
        }

        [Theory]
        [InlineData(null, "Job")]
        [InlineData("", "Job")]
        [InlineData(@"D:\Output", null)]
        [InlineData(@"D:\Output", " ")]
        [InlineData(@"D:\Output", "a/b")]
        [InlineData(@"D:\Output", "a:b")]
        [InlineData(@"D:\Output", "..")]
        public void There_is_no_path_without_a_usable_folder_and_job_name(string folder, string job)
        {
            Assert.Null(JobLog.ProcessingLogPath(folder, job));
        }

        [Fact]
        public void The_message_names_the_extension_and_the_job()
        {
            string message = JobLog.CompletedMessage("Job 1");
            Assert.Contains("Path Reducer", message);
            Assert.Contains("Job 1", message);
        }
    }
}
