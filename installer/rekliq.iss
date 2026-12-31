[Setup]
AppId={{6B0E2C1A-52F5-4B0B-9C1D-7E3A5D0F4C18}
AppName=Rekliq
AppVersion={#AppVersion}
AppVerName=Rekliq {#AppVersion}
AppPublisher=vextazy
AppPublisherURL=https://github.com/vextazy/Rekliq
AppSupportURL=https://discord.gg/sDmQwDGDfn
AppMutex=Local\Rekliq.{%USERNAME}
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\Rekliq
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
ExtraDiskSpaceRequired=75000000
ChangesAssociations=yes
SetupIconFile=..\src\App\Assets\app.ico
UninstallDisplayIcon={app}\Rekliq.exe
WizardStyle=modern dark hidebevels
WizardBackColor=#161617
WizardSmallImageFile=
WizardImageFile=
DisableReadyPage=yes
DirExistsWarning=no
Compression=lzma2/ultra64
SolidCompression=yes
OutputDir=..\release
OutputBaseFilename=Rekliq-setup

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
RemoveData=Do you also want to remove the settings and downloaded maps of Rekliq? Your videos will stay.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[InstallDelete]
Type: filesandordirs; Name: "{app}\engine"

[Files]
Source: "obj\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Rekliq"; Filename: "{app}\Rekliq.exe"
Name: "{autodesktop}\Rekliq"; Filename: "{app}\Rekliq.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Rekliq.exe"; Description: "{cm:LaunchProgram,Rekliq}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\engine"

[Registry]
Root: HKCU; Subkey: "Software\Classes\Rekliq.File"; ValueType: string; ValueData: "Rekliq"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\Rekliq.File\Application"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Rekliq"
Root: HKCU; Subkey: "Software\Classes\Rekliq.File\shell\open\command"; ValueType: string; ValueData: """{app}\Rekliq.exe"" ""%1"""
Root: HKCU; Subkey: "Software\Classes\.osr\OpenWithProgids"; ValueType: string; ValueName: "Rekliq.File"; ValueData: ""; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\AppUserModelId\Rekliq"; Flags: uninsdeletekey dontcreatekey

[Code]
var
  Bar: TPanel;
  BarFill: TPanel;
  Focus: TNewEdit;
  LanguageForm: TSetupForm;
  EnterPressed: Boolean;
  InPolish: Boolean;

function Polish: Integer;
begin
  Result := 101;
end;

function English: Integer;
begin
  Result := 102;
end;

function CreateFocus(Form: TSetupForm): TNewEdit;
begin
  Result := TNewEdit.Create(Form);
  Result.Parent := Form;
  Result.SetBounds(-200, 0, 50, 20);
end;

procedure LanguageKeyPress(Sender: TObject; var Key: Char);
begin
  EnterPressed := Key = #13;
  Key := #0;
  if EnterPressed then
    LanguageForm.Close;
end;

procedure WizardKeyPress(Sender: TObject; var Key: Char);
begin
  if (Key = #13) and WizardForm.NextButton.Visible and WizardForm.NextButton.Enabled then
    WizardForm.NextButton.OnClick(WizardForm.NextButton);
  Key := #0;
end;

procedure LanguageButton(Form: TSetupForm; Text: String; Left, Choice: Integer);
var
  Button: TNewButton;
begin
  Button := TNewButton.Create(Form);
  Button.Parent := Form;
  Button.Caption := Text;
  Button.SetBounds(ScaleX(Left), ScaleY(56), ScaleX(130), ScaleY(32));
  Button.ModalResult := Choice;
end;

function ChooseLanguage: Integer;
var
  Form: TSetupForm;
  Text: TNewStaticText;
  Keys: TNewEdit;
begin
  Form := CreateCustomForm(ScaleX(320), ScaleY(112), False, False);
  try
    LanguageForm := Form;
    Form.Caption := 'Rekliq';
    Keys := CreateFocus(Form);
    Keys.OnKeyPress := @LanguageKeyPress;
    Text := TNewStaticText.Create(Form);
    Text.Parent := Form;
    Text.Caption := 'Choose your language';
    Text.Left := ScaleX(24);
    Text.Top := ScaleY(22);
    LanguageButton(Form, 'English', 24, English);
    LanguageButton(Form, 'Polski', 166, Polish);
    Form.ActiveControl := Keys;
    Result := Form.ShowModal;
    if EnterPressed then
      Result := English;
  finally
    Form.Free;
  end;
end;

function InitializeSetup: Boolean;
var
  Choice: Integer;
begin
  Result := True;
  if WizardSilent then
    Exit;
  Choice := ChooseLanguage;
  InPolish := Choice = Polish;
  Result := InPolish or (Choice = English);
end;

function CreateBar(Parent: TWinControl; Color: TColor): TPanel;
begin
  Result := TPanel.Create(WizardForm);
  Result.Parent := Parent;
  Result.BevelOuter := bvNone;
  Result.StyleElements := [];
  Result.ParentBackground := False;
  Result.Color := Color;
end;

procedure MoveToLeft(Control: TControl);
var
  Right: Integer;
begin
  Right := Control.Left + Control.Width;
  Control.Left := ScaleX(40);
  Control.Width := Right - Control.Left;
end;

procedure InitializeWizard;
var
  Gauge: TNewProgressBar;
begin
  WizardForm.NextButton.Default := False;
  WizardForm.WizardBitmapImage2.Visible := False;
  MoveToLeft(WizardForm.FinishedHeadingLabel);
  MoveToLeft(WizardForm.FinishedLabel);
  MoveToLeft(WizardForm.RunList);
  Focus := CreateFocus(WizardForm);
  Focus.OnKeyPress := @WizardKeyPress;
  Gauge := WizardForm.ProgressGauge;
  Gauge.Visible := False;
  WizardForm.StatusLabel.Visible := False;
  WizardForm.FilenameLabel.Visible := False;
  Bar := CreateBar(Gauge.Parent, $2B2929);
  Bar.SetBounds(Gauge.Left, Gauge.Top, Gauge.Width, ScaleY(6));
  Bar.Anchors := Gauge.Anchors;
  BarFill := CreateBar(Bar, $EBE9E9);
  BarFill.SetBounds(0, 0, 0, ScaleY(6));
end;

procedure CurInstallProgressChanged(CurProgress, MaxProgress: Integer);
begin
  if MaxProgress > 0 then
    BarFill.Width := Round(1.0 * Bar.Width * CurProgress / MaxProgress);
end;

procedure TranslatePage(Name, Description, Next: String);
begin
  WizardForm.PageNameLabel.Caption := Name;
  WizardForm.PageDescriptionLabel.Caption := Description;
  WizardForm.NextButton.Caption := Next;
  WizardForm.BackButton.Caption := '&Wstecz';
  WizardForm.CancelButton.Caption := 'Anuluj';
end;

procedure TranslateToPolish(CurPageID: Integer);
begin
  WizardForm.Caption := 'Instalacja Rekliq {#AppVersion}';
  case CurPageID of
    wpSelectDir:
      begin
        TranslatePage('Folder programu', 'Gdzie zainstalować Rekliq?', '&Dalej');
        WizardForm.SelectDirLabel.Caption := 'Rekliq zostanie zainstalowany w tym folderze.';
        WizardForm.SelectDirBrowseLabel.Caption := 'Kliknij Dalej, żeby kontynuować, albo Przeglądaj, żeby wybrać inny folder.';
        WizardForm.DirBrowseButton.Caption := '&Przeglądaj';
        WizardForm.DiskSpaceLabel.Caption := 'Program potrzebuje około 200 MB wolnego miejsca.';
      end;
    wpSelectTasks:
      begin
        TranslatePage('Skróty', 'Co jeszcze przygotować?', '&Zainstaluj');
        WizardForm.SelectTasksLabel.Caption := 'Zaznacz, co chcesz, i kliknij Zainstaluj.';
        WizardForm.TasksList.ItemCaption[0] := 'Utwórz skrót na pulpicie';
      end;
    wpInstalling:
      begin
        TranslatePage('Instalowanie', 'Poczekaj, to potrwa tylko chwilę.', '&Dalej');
      end;
    wpFinished:
      begin
        TranslatePage('', '', '&Zakończ');
        WizardForm.FinishedHeadingLabel.Caption := 'Rekliq jest gotowy';
        WizardForm.FinishedLabel.Caption := 'Program został zainstalowany. Znajdziesz go w menu Start.';
        WizardForm.RunList.ItemCaption[0] := 'Uruchom Rekliq';
      end;
  end;
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  if not InPolish then
    Exit;
  Confirm := False;
  Cancel := MsgBox('Przerwać instalację? Rekliq nie zostanie zainstalowany.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if InPolish then
    TranslateToPolish(CurPageID);
  WizardForm.DirEdit.SelLength := 0;
  WizardForm.ActiveControl := Focus;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;
  DelTree(ExpandConstant('{localappdata}\Rekliq\Engine'), True, True, True);
  if not DirExists(ExpandConstant('{localappdata}\Rekliq')) then
    Exit;
  if SuppressibleMsgBox(CustomMessage('RemoveData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
    DelTree(ExpandConstant('{localappdata}\Rekliq'), True, True, True);
end;
