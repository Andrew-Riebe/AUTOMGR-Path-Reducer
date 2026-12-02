// The Path Reducer Automation Manager extension.
//
// Automation Manager loads shim\PathReducer.arb (VBA project PathReducer). The shim creates this
// class from its ProgID, "PathReducer.Extension", and passes every event on to it (shim\Events.bas).
//
// Rules (CLAUDE.md, "Architecture"):
//   - IExtension may use only object, string, int and bool. RegAsm loads this DLL without ALPHACAM's
//     assemblies next to it, so an ALPHACAM type in a COM-visible signature breaks registration.
//     Cast inside the method instead: var job = (AutomationManagerJob)jobObject;
//   - Never change the GUIDs or the ProgID: installed shims and registrations use them.
//   - No message boxes: Automation Manager can run unattended. An exception thrown here is caught
//     by the shim, reported with AddError and logged to %TEMP%\AutomationManagerShim.log.
//   - Keep logic that doesn't need ALPHACAM in Settings.cs / JobLog.cs (or new files like them), where
//     tests\PathReducer.Tests can reach it.
using System.IO;
using System.Runtime.InteropServices;
using Alphacam.AddIns;

// Only the types marked [ComVisible(true)] below are exposed to COM.
[assembly: ComVisible(false)]

namespace PathReducer
{
    /// <summary>The methods the shim calls. Method names are the event names without "AutomationManager".</summary>
    [ComVisible(true)]
    [Guid("040AE24F-0C23-4939-AE6E-F7BC1A19024D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IExtension
    {
        /// <summary>Called once, after the shim creates the class. app is ALPHACAM's App (AlphaCAMMill.App).</summary>
        void Attach(object app);
        /// <summary>Set up the extension: name, version and its settings rows. Return 0, or 1 to hide the extension.</summary>
        int Initialise(object extension);
        /// <summary>Before a job is processed: extension holds the rows with the values the configuration setting chose.</summary>
        void SetProcessingData(object extension, object automationManager);
        void BeforeProcessingStart(object job, object configurationSetting, object customer);
        void ProcessingComplete(object job, object configurationSetting, object customer);
        void BeforeJobFileMachining(object job, object configurationSetting, object setup, object jobFile);
        void AfterJobFileMachining(object job, object configurationSetting, object setup, object jobFile);
        void AfterPartAlignment(object jobFile, object setup);
        void AfterOpenFile(object jobFile);
        void BeforeAddingFileToJob(object job, string filename);
        void AfterAddingFileToJob(object job, object jobFile, string filename);
        void BeforeCSVImport(object job, object importSetting, string csvFilename);
        void AfterCSVImport(object job, object importSetting, string csvFilename);
        void BeforeNestingMaterial(object job, object configurationSetting, object materialNestList, object materialSheetList);
        void AfterNestingMaterial(object job, object configurationSetting, object material);
        /// <summary>Return a Nestlist to nest next, or null. IDispatch, so that null reaches VBA as Nothing.</summary>
        [return: MarshalAs(UnmanagedType.IDispatch)]
        object NestingComplete(object job, object configurationSetting, object nonNestedParts);
        void AfterPartsFailToNest(object rejectedPartsJob);
        /// <summary>Return "" to output NC normally, "2" to cancel it, or a file path to write it there instead.</summary>
        string BeforeOutputNc(string outputFilePath);
        void AfterOutputNc(string filename);
    }

    [ComVisible(true)]
    [Guid("3721A225-7380-466D-828B-FD24A15039D9")]
    [ProgId("PathReducer.Extension")]
    [ClassInterface(ClassInterfaceType.None)]
    public class Extension : IExtension
    {
        bool _enabled = Settings.EnabledDefault;

        /// <summary>ALPHACAM's App. Cast it when you need it: var app = (AlphaCAMMill.App)App;</summary>
        internal object App { get; private set; }

        public void Attach(object app) => App = app;

        public int Initialise(object extension)
        {
            var ext = (AutomationManagerExtension)extension;
            ext.ExtensionDisplayName = "Path Reducer";
            ext.ExtensionDescription = "Simplifies toolpath geometry (path reduction) as a post-processing step in Automation Manager.";
            // Raise Settings.ExtensionVersion when you add, remove or change a row.
            ext.ExtensionVersion = Settings.ExtensionVersion;

            var enabled = new AutomationManagerExtensionDataRow
            {
                Caption = Settings.EnabledCaption,
                Description = Settings.EnabledDescription,
                DataType = AutomationManagerExtensionDataRowType.Boolean,
            };
            enabled.AddBooleanValue(Settings.EnabledDefault, Settings.EnabledKey);
            ext.Add(enabled);
            return 0;
        }

        public void SetProcessingData(object extension, object automationManager)
        {
            _enabled = Settings.EnabledDefault;
            foreach (AutomationManagerExtensionDataRow row in (AutomationManagerExtension)extension)
            {
                if (row.Caption == Settings.EnabledCaption)
                    _enabled = Settings.ParseBoolean(row.UserValue, Settings.EnabledDefault);
            }
        }

        public void ProcessingComplete(object job, object configurationSetting, object customer)
        {
            if (!_enabled || !(job is AutomationManagerJob amJob) || !(configurationSetting is AutomationManagerConfigurationSetting setting))
                return;
            // Add a line to the job's processing log, if Automation Manager wrote one where JobLog expects it.
            string log = JobLog.ProcessingLogPath(setting.DrawingFileOutputLocation, amJob.JobName);
            if (log != null && File.Exists(log))
                AutomationManagerUtils.UpdateLogFile(JobLog.CompletedMessage(amJob.JobName), log, "", AppendToFile: true);
        }

        // ---- Events the starter doesn't use ------------------------------------------------------

        public void BeforeProcessingStart(object job, object configurationSetting, object customer) { }
        public void BeforeJobFileMachining(object job, object configurationSetting, object setup, object jobFile) { }
        public void AfterJobFileMachining(object job, object configurationSetting, object setup, object jobFile) { }
        public void AfterPartAlignment(object jobFile, object setup) { }
        public void AfterOpenFile(object jobFile) { }
        public void BeforeAddingFileToJob(object job, string filename) { }
        public void AfterAddingFileToJob(object job, object jobFile, string filename) { }
        public void BeforeCSVImport(object job, object importSetting, string csvFilename) { }
        public void AfterCSVImport(object job, object importSetting, string csvFilename) { }
        public void BeforeNestingMaterial(object job, object configurationSetting, object materialNestList, object materialSheetList) { }
        public void AfterNestingMaterial(object job, object configurationSetting, object material) { }
        public object NestingComplete(object job, object configurationSetting, object nonNestedParts) => null;
        public void AfterPartsFailToNest(object rejectedPartsJob) { }
        public string BeforeOutputNc(string outputFilePath) => "";
        public void AfterOutputNc(string filename) { }
    }
}
