namespace PathReducer
{
    /// <summary>
    /// Where problems go. Automation Manager can run unattended, so nothing here may show a message box;
    /// the extension implements this with AutomationManagerExtension.AddError.
    /// </summary>
    public interface IProblemReporter
    {
        void Report(string message);
    }
}
