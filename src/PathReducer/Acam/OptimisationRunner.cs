using AlphaCAMMill;
using Alphacam.AddIns;

namespace PathReducer.Acam
{
    /// <summary>Runs what the settings ask for on the current nest: reports first, then the optimisation.</summary>
    internal sealed class OptimisationRunner
    {
        readonly App _app;
        readonly IProblemReporter _reporter;

        public OptimisationRunner(App app, IProblemReporter reporter)
        {
            _app = app;
            _reporter = reporter;
        }

        public void Run(OptimisationOptions options, AutomationManagerConfigurationSetting settings, AutomationManagerJob job)
        {
            if (options.Mode == OptimisationMode.None && !options.GenerateReports)
                return;

            using (var scope = new ComScope())
            {
                License license = scope.Add(_app.License);
                if (!license.IsNamedOptionLicensed(Settings.LicenseAccessCode, Settings.LicenseName))
                {
                    _reporter.Report("The Path Reducer extension is not licensed. Please contact your supplier.");
                    return;
                }
            }

            using (new ViewUpdateSuspender(_app))
            {
                if (options.GenerateReports)
                    new ReportExporter(_app, _reporter).Export(settings, job);

                switch (options.Mode)
                {
                    case OptimisationMode.Linear:
                        new LinearCutOptimiser(_app, options.Tolerance).Run();
                        break;
                    case OptimisationMode.CommonLineCutting:
                        new CommonLineCutter(_app, options.Tolerance, _reporter).Run();
                        break;
                }
            }
        }
    }
}
