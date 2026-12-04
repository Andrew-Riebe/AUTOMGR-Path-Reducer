// Where the pre-optimisation reports go. No ALPHACAM types here, so tests\PathReducer.Tests can test it.
using System.IO;
using System.Linq;

namespace PathReducer
{
    public static class ReportPaths
    {
        public const string PreOptimisationFolderName = "ReportsPreOptimisation";

        /// <summary>
        /// &lt;report output folder&gt;\&lt;job name&gt;\ReportsPreOptimisation.
        /// Returns null when the folder or job name is empty or the job name can't be a folder name.
        /// </summary>
        public static string PreOptimisationFolder(string reportOutputLocation, string jobName)
        {
            if (string.IsNullOrWhiteSpace(reportOutputLocation) || string.IsNullOrWhiteSpace(jobName))
                return null;
            if (jobName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || jobName.All(c => c == '.'))
                return null;
            return Path.Combine(reportOutputLocation, jobName, PreOptimisationFolderName);
        }
    }
}
