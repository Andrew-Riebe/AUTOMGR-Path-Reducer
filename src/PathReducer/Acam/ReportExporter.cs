// Outputs the nested reports before the toolpaths are optimised, into <report folder>\<job>\ReportsPreOptimisation.
using System;
using System.IO;
using Alphacam.AddIns;
using AlphaCAMMill;

namespace PathReducer.Acam
{
    internal sealed class ReportExporter
    {
        readonly App _app;
        readonly IProblemReporter _reporter;

        public ReportExporter(App app, IProblemReporter reporter)
        {
            _app = app;
            _reporter = reporter;
        }

        public void Export(AutomationManagerConfigurationSetting settings, AutomationManagerJob job)
        {
            if (!SettingsAreValid(settings))
                return;

            string folder = ReportPaths.PreOptimisationFolder(settings.ReportFileOutputLocation, job.JobName);
            if (folder == null)
            {
                _reporter.Report($"Failed to output reports: '{job.JobName}' can't be used as a folder name.");
                return;
            }

            var addInsInterface = new Alphacam.AddIns.Interface.AddInsInterface();
            var addIns = addInsInterface.GetAddInsInterface(_app) as Alphacam.AddIns.AddIns;
            if (addIns == null)
            {
                _reporter.Report("Failed to output reports: could not find the ALPHACAM add-ins interface.");
                return;
            }

            Reports reports = addIns.GetReportsAddIn();
            if (reports == null)
            {
                _reporter.Report("Failed to output reports: could not get the ALPHACAM Reports add-in.");
                return;
            }

            var reportSettings = reports.Settings;
            reportSettings.SetDataOutputSettingsFromFile(settings.ReportsNestedReportDataOutputSettings);
            reportSettings.JobName = job.JobName;
            reportSettings.JobDescription = job.JobDescription;
            reportSettings.OrderDate = job.OrderDate;
            reportSettings.CustomerName = job.Customer.CustomerName;
            reportSettings.CreateDataFileOnly = false;
            reportSettings.ExportSettings.FileLocation = folder;

            SetLayout(reportSettings.ReportLayout1, settings.ReportsNestedReportLayout1, settings.ReportsExportFormat_NestedLayout1);
            SetLayout(reportSettings.ReportLayout2, settings.ReportsNestedReportLayout2, settings.ReportsExportFormat_NestedLayout2);
            SetLayout(reportSettings.ReportLayout3, settings.ReportsNestedReportLayout3, settings.ReportsExportFormat_NestedLayout3);
            SetLayout(reportSettings.ReportLayout4, settings.ReportsNestedReportLayout4, settings.ReportsExportFormat_NestedLayout4);

            using (var scope = new ComScope())
            {
                try
                {
                    var reportsJob = reports.CreateReportsJob(scope.Add(_app.ActiveDrawing));
                    if (reportsJob == null)
                        _reporter.Report("Failed to output reports: could not create the Reports job.");
                    else if (!reportsJob.Save())
                        _reporter.Report("Failed to output reports: could not save the Reports job.");
                    else
                        reportsJob.ExportReports();
                }
                catch (Exception ex)
                {
                    _reporter.Report("Failed to generate reports: " + ex.Message);
                }
            }
        }

        static void SetLayout(ReportsLayoutFileSettings layout, string designFile, ReportsExportType exportType)
        {
            if (!string.IsNullOrEmpty(designFile) && File.Exists(designFile))
            {
                layout.FileName = designFile;
                layout.Enabled = true;
                layout.ExportFormat = exportType;
            }
            else
            {
                layout.Enabled = false;
            }
        }

        bool SettingsAreValid(AutomationManagerConfigurationSetting settings)
        {
            if (!FileExists(settings.ReportsNestedReportDataOutputSettings, "Reports Settings", required: true))
                return false;

            // At least one of the four report designs must be a real file. An empty one is fine; a wrong path is reported.
            bool anyDesign = false;
            foreach (string design in new[]
            {
                settings.ReportsNestedReportLayout1, settings.ReportsNestedReportLayout2,
                settings.ReportsNestedReportLayout3, settings.ReportsNestedReportLayout4,
            })
            {
                if (FileExists(design, "Reports Design", required: false))
                    anyDesign = true;
            }
            if (!anyDesign)
            {
                _reporter.Report("Failed to output reports: no report design has been specified. Select at least one design file.");
                return false;
            }

            return EnsureFolder(settings.ReportFileOutputLocation, "Report Output Location");
        }

        bool FileExists(string path, string what, bool required)
        {
            if (string.IsNullOrEmpty(path))
            {
                if (required)
                    _reporter.Report($"Failed to output reports: the {what} file has not been defined. Check your user settings.");
                return false;
            }
            if (!File.Exists(path))
            {
                _reporter.Report($"Failed to output reports: the {what} file does not exist: {path}");
                return false;
            }
            return true;
        }

        bool EnsureFolder(string folder, string what)
        {
            if (string.IsNullOrEmpty(folder))
            {
                _reporter.Report($"Failed to output reports: the {what} has not been defined. Check your user settings.");
                return false;
            }
            try
            {
                Directory.CreateDirectory(folder);
                return true;
            }
            catch (Exception ex)
            {
                _reporter.Report($"Failed to output reports: could not create the {what} '{folder}': {ex.Message}");
                return false;
            }
        }
    }
}
