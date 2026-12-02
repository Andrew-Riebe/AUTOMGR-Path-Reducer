Attribute VB_Name = "Events"
' Generic Automation Manager extension shim
' (ALPHACAM-claude-plugins, skill new-automation-manager-plugin; New-ShimArb.ps1 writes it into each .arb)
'
' Automation Manager loads each .arb in AutomationManagerExtensions\<Folder>\ with App.LoadAddIn and calls
' App.Run "<VBA project name>.Events.<Procedure>". This module has no logic of its own. It forwards every
' event to a COM-visible .NET class whose ProgID is "<VBA project name>.Extension", for example
'   VBA project NestingHelper  ->  NestingHelper.Extension
' New-ShimArb.ps1 sets the project name, so this module is never edited per project.
' (App.Frame.PathOfThisAddin2 can't be used: during App.Run it returns Automation Manager's own DLL.)
'
' No references are needed: every object is passed late-bound (As Object). Keep the procedure
' names and parameter lists exactly as Automation Manager's own samples declare them.
'
' Errors never show a message box (Automation Manager can run unattended). They are returned to
' Automation Manager with AddError and appended to %TEMP%\AutomationManagerShim.log.
'
' .NET contract (method names the shim calls; COM dispatch ignores case):
'   Attach(App)                                   once, after CreateObject
'   Initialise(Extension) As Integer              0 = loaded; non-zero = don't load the extension
'   SetProcessingData(Extension, AutomationManager)
'   one method per event below, named without the "AutomationManager" prefix

Option Explicit

Private Const ProgIdSuffix As String = ".Extension"

Private mTarget As Object       ' the .NET class
Private mAMExtension As Object  ' AutomationManagerExtension from Initialise, for AddError
Private mName As String         ' name of this VBA project

' ---- Plumbing -------------------------------------------------------------------

' Name of this VBA project: in a standard module, Err.Source defaults to it.
Private Function ShimName() As String
  On Error Resume Next
  Err.Raise vbObjectError + 513
  ShimName = Err.Source
  Err.Clear
End Function

Private Function Target() As Object
  If mTarget Is Nothing Then
    If mName = "" Then mName = ShimName()
    Set mTarget = CreateObject(mName & ProgIdSuffix)
    mTarget.Attach App
  End If
  Set Target = mTarget
End Function

' Called from an error handler with Err's values (On Error below would clear Err).
Private Sub ReportError(ByVal Where As String, ByVal Number As Long, ByVal Description As String)
  Dim msg As String, f As Integer
  msg = mName & ProgIdSuffix & " " & Where & ": " & Description & " (" & Number & ")"
  On Error Resume Next
  If Not mAMExtension Is Nothing Then mAMExtension.AddError msg
  f = FreeFile
  Open Environ$("TEMP") & "\AutomationManagerShim.log" For Append As #f
  Print #f, Format$(Now, "yyyy-mm-dd hh:nn:ss") & "  " & msg
  Close #f
End Sub

' ---- Extension set-up -------------------------------------------------------------

Function AutomationManagerExtensionInitialise(Extension As Object) As Integer
  On Error GoTo Failed
  Set mAMExtension = Extension
  mName = ShimName()
  AutomationManagerExtensionInitialise = Target().Initialise(Extension)
  Exit Function
Failed:
  ReportError "Initialise", Err.Number, Err.Description
  AutomationManagerExtensionInitialise = 1
End Function

Sub AutomationManagerExtensionSetProcessingData(Extension As Object, AutomationManagerAddin As Object)
  On Error GoTo Failed
  Set mAMExtension = Extension
  Target().SetProcessingData Extension, AutomationManagerAddin
  Exit Sub
Failed:
  ReportError "SetProcessingData", Err.Number, Err.Description
End Sub

' ---- Job processing ---------------------------------------------------------------

Sub AutomationManagerBeforeProcessingStart(Job As Object, ConfigurationSetting As Object, Customer As Object)
  On Error GoTo Failed
  Target().BeforeProcessingStart Job, ConfigurationSetting, Customer
  Exit Sub
Failed:
  ReportError "BeforeProcessingStart", Err.Number, Err.Description
End Sub

Sub AutomationManagerProcessingComplete(Job As Object, ConfigurationSetting As Object, Customer As Object)
  On Error GoTo Failed
  Target().ProcessingComplete Job, ConfigurationSetting, Customer
  Exit Sub
Failed:
  ReportError "ProcessingComplete", Err.Number, Err.Description
End Sub

Sub AutomationManagerBeforeJobFileMachining(Job As Object, ConfigurationSetting As Object, Setup As Object, JobFile As Object)
  On Error GoTo Failed
  Target().BeforeJobFileMachining Job, ConfigurationSetting, Setup, JobFile
  Exit Sub
Failed:
  ReportError "BeforeJobFileMachining", Err.Number, Err.Description
End Sub

Sub AutomationManagerAfterJobFileMachining(Job As Object, ConfigurationSetting As Object, Setup As Object, JobFile As Object)
  On Error GoTo Failed
  Target().AfterJobFileMachining Job, ConfigurationSetting, Setup, JobFile
  Exit Sub
Failed:
  ReportError "AfterJobFileMachining", Err.Number, Err.Description
End Sub

Sub AutomationManagerAfterPartAlignment(JobFile As Object, Setup As Object)
  On Error GoTo Failed
  Target().AfterPartAlignment JobFile, Setup
  Exit Sub
Failed:
  ReportError "AfterPartAlignment", Err.Number, Err.Description
End Sub

Sub AutomationManagerAfterOpenFile(JobFile As Object)
  On Error GoTo Failed
  Target().AfterOpenFile JobFile
  Exit Sub
Failed:
  ReportError "AfterOpenFile", Err.Number, Err.Description
End Sub

' ---- Adding files and CSV import ----------------------------------------------------

Sub AutomationManagerBeforeAddingFileToJob(Job As Object, Filename As String)
  On Error GoTo Failed
  Target().BeforeAddingFileToJob Job, Filename
  Exit Sub
Failed:
  ReportError "BeforeAddingFileToJob", Err.Number, Err.Description
End Sub

Sub AutomationManagerAfterAddingFileToJob(Job As Object, JobFile As Object, Filename As String)
  On Error GoTo Failed
  Target().AfterAddingFileToJob Job, JobFile, Filename
  Exit Sub
Failed:
  ReportError "AfterAddingFileToJob", Err.Number, Err.Description
End Sub

Sub AutomationManagerBeforeCSVImport(Job As Object, ImportSetting As Object, CSVFilename As String)
  On Error GoTo Failed
  Target().BeforeCSVImport Job, ImportSetting, CSVFilename
  Exit Sub
Failed:
  ReportError "BeforeCSVImport", Err.Number, Err.Description
End Sub

Sub AutomationManagerAfterCSVImport(Job As Object, ImportSetting As Object, CSVFilename As String)
  On Error GoTo Failed
  Target().AfterCSVImport Job, ImportSetting, CSVFilename
  Exit Sub
Failed:
  ReportError "AfterCSVImport", Err.Number, Err.Description
End Sub

' ---- Nesting ------------------------------------------------------------------------

Sub AutomationManagerBeforeNestingMaterial(Job As Object, ConfigurationSetting As Object, MaterialNestList As Object, MaterialSheetList As Object)
  On Error GoTo Failed
  Target().BeforeNestingMaterial Job, ConfigurationSetting, MaterialNestList, MaterialSheetList
  Exit Sub
Failed:
  ReportError "BeforeNestingMaterial", Err.Number, Err.Description
End Sub

Sub AutomationManagerAfterNestingMaterial(Job As Object, ConfigurationSetting As Object, Material As Object)
  On Error GoTo Failed
  Target().AfterNestingMaterial Job, ConfigurationSetting, Material
  Exit Sub
Failed:
  ReportError "AfterNestingMaterial", Err.Number, Err.Description
End Sub

' Returns a Nestlist to nest next, or Nothing. The .NET method must return its result as
' IDispatch ([return: MarshalAs(UnmanagedType.IDispatch)]) so that null arrives as Nothing.
Function AutomationManagerNestingComplete(Job As Object, ConfigurationSetting As Object, NonNestedParts As Object) As Object
  On Error GoTo Failed
  Set AutomationManagerNestingComplete = Target().NestingComplete(Job, ConfigurationSetting, NonNestedParts)
  Exit Function
Failed:
  ReportError "NestingComplete", Err.Number, Err.Description
  Set AutomationManagerNestingComplete = Nothing
End Function

Sub AutomationManagerAfterPartsFailToNest(RejectedPartsJob As Object)
  On Error GoTo Failed
  Target().AfterPartsFailToNest RejectedPartsJob
  Exit Sub
Failed:
  ReportError "AfterPartsFailToNest", Err.Number, Err.Description
End Sub

' ---- NC output ----------------------------------------------------------------------

' Return "" or "0" to output NC normally, "2" to cancel it, or a file path to write it elsewhere.
Function AutomationManagerBeforeOutputNc(OutputFilePath As String) As String
  On Error GoTo Failed
  AutomationManagerBeforeOutputNc = Target().BeforeOutputNc(OutputFilePath)
  Exit Function
Failed:
  ReportError "BeforeOutputNc", Err.Number, Err.Description
  AutomationManagerBeforeOutputNc = ""
End Function

Sub AutomationManagerAfterOutputNc(Filename As String)
  On Error GoTo Failed
  Target().AfterOutputNc Filename
  Exit Sub
Failed:
  ReportError "AfterOutputNc", Err.Number, Err.Description
End Sub
