; Installateur d'IST Network Lab. Compiler : ISCC.exe [/DSEUL=Leger|Complet] IST-Network-Lab.iss
#define Nom "IST Network Lab"
#ifndef Version
  #define Version "1.0"
#endif
#ifndef Source
  #define Source "E:\IST_Network_Lab\Livraison\IST Network Lab"
#endif
#ifndef Sortie
  #define Sortie "E:\IST_Network_Lab\Livraison\Installateur"
#endif
#ifndef SEUL
  #define SEUL ""
#endif
#ifndef Taille
  #define Taille "lzma2/max"
#endif

[Setup]
AppId={{7C1B6C1E-5E0B-4B7B-9A53-1D5EC0157AB1}
AppName={#Nom}
AppVersion={#Version}
AppVerName={#Nom} {#Version}
AppPublisher=DEDSEC TECHNOLOGIES
AppCopyright=DEDSEC TECHNOLOGIES, Club Informatique de l'IST
AppComments=Le réseau, les mains dedans
VersionInfoVersion={#Version}
VersionInfoDescription=Installateur d'IST Network Lab
DefaultDirName={autopf}\{#Nom}
DefaultGroupName={#Nom}
DisableProgramGroupPage=yes
DisableWelcomePage=no
; sans droits d'administrateur : marche aussi sur un poste d'école
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
Compression={#Taille}
SolidCompression=yes
LZMANumBlockThreads=4
LZMAUseSeparateProcess=yes
OutputDir={#Sortie}
#if SEUL != ""
OutputBaseFilename=Installer {#Nom} ({#SEUL})
#else
OutputBaseFilename=Installer {#Nom}
#endif
SetupIconFile=E:\IST_Network_Lab\Identite\icone.ico
UninstallDisplayIcon={app}\{#Nom}.exe
UninstallDisplayName={#Nom}
WizardStyle=modern
WizardImageFile=images\bandeau_100.png,images\bandeau_125.png,images\bandeau_150.png,images\bandeau_200.png,images\bandeau_250.png
WizardSmallImageFile=images\vignette_100.png,images\vignette_125.png,images\vignette_150.png,images\vignette_200.png,images\vignette_250.png
CloseApplications=yes
#ifdef SIGNER
SignTool=dedsec $f
SignedUninstaller=yes
#endif

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[Messages]
WelcomeLabel1=Bienvenue dans IST Network Lab
WelcomeLabel2=Le réseau, les mains dedans.%n%nCe programme installe le jeu sur ce PC. Tout est dans ce fichier : aucune connexion n'est nécessaire.%n%nUn jeu du Club Informatique de l'IST, créé par DEDSEC TECHNOLOGIES.
WizardSelectComponents=Version du jeu
SelectComponentsDesc=Laquelle installer sur ce PC ?
WizardSelectTasks=Raccourci
SelectTasksDesc=Pour retrouver le jeu facilement
SelectTasksLabel2=Le jeu sera aussi dans le menu Démarrer.
FinishedHeadingLabel=Le jeu est prêt
FinishedLabel=IST Network Lab est installé. Bonne partie !

[Types]
Name: "choix"; Description: "Personnalisée"; Flags: iscustom

[Components]
#if SEUL == "" || SEUL == "Complet"
Name: "complet"; Description: "Version complète (la plus belle, un peu plus lourde)"; Types: choix
#endif
#if SEUL == "" || SEUL == "Leger"
Name: "leger"; Description: "Version légère (le même jeu, moins gourmand)"; Types: choix
#endif

[Tasks]
Name: "bureau"; Description: "Créer un raccourci sur le Bureau"

[Files]
Source: "{#Source}\{#Nom}.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Source}\Lisez-moi.txt"; DestDir: "{app}"; Flags: ignoreversion
#if SEUL == "" || SEUL == "Leger"
Source: "{#Source}\Leger\*"; DestDir: "{app}\Leger"; Components: leger; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
#if SEUL == "" || SEUL == "Complet"
Source: "{#Source}\Complet\*"; DestDir: "{app}\Complet"; Components: complet; Flags: ignoreversion recursesubdirs createallsubdirs
#endif

[InstallDelete]
; une mise à jour ne garde aucun ancien fichier du jeu ; les parties sont ailleurs
Type: filesandordirs; Name: "{app}\Complet"
Type: filesandordirs; Name: "{app}\Leger"

[Icons]
Name: "{autoprograms}\{#Nom}"; Filename: "{app}\{#Nom}.exe"
Name: "{autodesktop}\{#Nom}"; Filename: "{app}\{#Nom}.exe"; Tasks: bureau

[Run]
Filename: "{app}\{#Nom}.exe"; Description: "Lancer le jeu"; Flags: nowait postinstall skipifsilent
Filename: "{app}\Lisez-moi.txt"; Description: "Lire les touches du jeu"; Flags: shellexec postinstall skipifsilent unchecked

[Code]
{ Le lanceur du jeu connaît déjà la règle : il répond 11 pour la complète, 10 pour la légère. }
function Conseil: Boolean;
var r: Integer;
begin
  Result := False;
  try
    ExtractTemporaryFile('{#Nom}.exe');
    if Exec(ExpandConstant('{tmp}\{#Nom}.exe'), '-dire', '', SW_HIDE, ewWaitUntilTerminated, r) then Result := (r = 11);
  except
  end;
end;

procedure InitializeWizard;
begin
#if SEUL == ""
  WizardForm.TypesCombo.Visible := False;
  WizardForm.ComponentsList.Height := WizardForm.ComponentsList.Height + WizardForm.ComponentsList.Top - WizardForm.TypesCombo.Top;
  WizardForm.ComponentsList.Top := WizardForm.TypesCombo.Top;
  if ExpandConstant('{param:COMPONENTS|}') = '' then
    if Conseil then begin
      WizardSelectComponents('complet,!leger'); WizardForm.SelectComponentsLabel.Caption := 'Les deux versions contiennent le même jeu, en entier. La complète est cochée : c''est la plus belle, et elle se règle toute seule sur ce PC. On peut aussi prendre les deux.';
    end else begin
      WizardSelectComponents('complet,leger'); WizardForm.SelectComponentsLabel.Caption := 'Les deux versions contiennent le même jeu, en entier. Les deux sont cochées : le jeu s''ouvrira en version légère, la plus fluide ici, et la complète s''essaie dans les paramètres.';
    end;
#endif
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpSelectComponents) and (WizardSelectedComponents(False) = '') then begin
    MsgBox('Cochez au moins une version du jeu.', mbInformation, MB_OK); Result := False;
  end;
end;

{ Les parties sauvegardées restent, sauf demande claire. }
procedure CurUninstallStepChanged(s: TUninstallStep);
var d: String;
begin
  if s = usPostUninstall then begin
    d := ExpandConstant('{%USERPROFILE}\AppData\LocalLow\DEDSEC TECHNOLOGIES\IST Network Lab');
    if DirExists(d) and not UninstallSilent then
      if MsgBox('Effacer aussi vos parties et vos réglages ?' + #13#10 + 'Répondez Non pour les retrouver si vous réinstallez le jeu.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then DelTree(d, True, True, True);
  end;
end;
