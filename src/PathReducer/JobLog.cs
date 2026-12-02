// Where Automation Manager writes a job's processing log, and what the extension adds to it.
// No ALPHACAM types here, so tests\PathReducer.Tests can test it.
using System.IO;
using System.Linq;

namespace PathReducer
{
    public static class JobLog
    {
        /// <summary>
        /// The processing log of a job: &lt;drawing output folder&gt;\&lt;job name&gt;\&lt;job name&gt;.log
        /// (AutomationManagerProcessing in AcamAddIns.dll, ALPHACAM 2026). A configuration setting with a
        /// compiled base name uses another name, so the caller checks that the file exists.
        /// Returns null when the folder or job name is empty or the name can't be a file name.
        /// </summary>
        public static string ProcessingLogPath(string drawingOutputLocation, string jobName)
        {
            if (string.IsNullOrWhiteSpace(drawingOutputLocation) || string.IsNullOrWhiteSpace(jobName))
                return null;
            if (jobName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || jobName.All(c => c == '.'))
                return null;
            return Path.Combine(drawingOutputLocation, jobName, jobName + ".log");
        }

        public static string CompletedMessage(string jobName) => $"Path Reducer: finished with job {jobName}.";
    }
}
