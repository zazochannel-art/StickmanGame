# Milestone 4 — Meniuri, controale tactile, checkpoint-uri, salvare

Scop: meniu principal cu selecție de nivel, setări, meniu de pauză, ecran de final cu timp și record,
HUD, controale tactile pentru Android, checkpoint-uri și salvarea progresului pe telefon.

Se construiește peste Milestone 3 (branch-ul `milestone-4-menus-touch-saving` pornește din `milestone-3-tutorial-level`).

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| Toate assembly-urile (runtime, editor, teste) se compilează pe Unity + Input System 1.20.3 (cu UI și controale on-screen) + uGUI + TextMeshPro + Cinemachine 3.1 | Da, 0 erori |
| Regulile salvării: record, checkpoint doar înainte, ștergerea checkpoint-ului la final, reparare fișier stricat, folosirea copiei de rezervă, scriere sigură în fișier, deblocarea nivelurilor, formatul timpului | 24 de teste noi; 63/63 în total trec |
| Testele chiar prind greșeli: am stricat intenționat regula recordului și a checkpoint-ului, au picat 3 teste, apoi am pus codul la loc | Da |
| Distanțele noii secțiuni de sărituri comparate cu simularea mișcării: gol 2.5 m (o săritură ajunge 3.6 m), gol 4.5 m (dubla săritură ajunge 6.8 m) | Da, din calcul |
| Meniurile, HUD-ul, controalele tactile și checkpoint-urile rulate în Unity sau pe telefon | **Nu.** Unity nu poate rula în mediul meu |

Compilarea s-a făcut pe sursele uGUI 1.0 / TextMeshPro 3.0.6. În Unity 6, TextMeshPro e inclus în pachetul uGUI 2.0;
funcțiile folosite (TMP_Text, Button, Slider, Image) sunt aceleași, dar asta se confirmă doar în Unity.

## Ce e nou în joc

**Meniu principal** (`Assets/Scenes/MainMenu.unity`, prima scenă din build):
- **Continue**: pornește ultimul nivel jucat, de la ultimul checkpoint. Apare doar dacă ai jucat deja.
- **Play**: lista de niveluri, cu cel mai bun timp. Un nivel se deblochează după ce îl termini pe cel dinainte.
- **Settings**: sensibilitatea camerei, volum, inversare axă Y, controale tactile (AUTO / ON / OFF), 30 sau 60 FPS.
- **Quit** (ascuns pe iOS, unde aplicațiile nu au voie să se închidă singure).
- Escape / butonul Back de pe Android închide sub-meniul deschis.

**Nivelul tutorial** are acum o secțiune nouă după ușă:
```
 ... [ușă] [CP0]  gol 2.5 m  [CP1]  gol 4.5 m (dublă săritură)  [platformă finish + stâlp]
```
- Steagurile sunt checkpoint-uri: devin albastre când treci pe lângă ele, apare mesajul „Checkpoint”.
- Dacă cazi, revii la ultimul checkpoint (nu la start). Clona Echo rămâne unde era.
- Checkpoint-ul se salvează: dacă închizi jocul și apeși Continue, pornești de la el.
- Timpul de la checkpoint se salvează și el, deci repornirea de la checkpoint nu îți scurtează recordul.

**HUD**: timpul în stânga sus, starea Echo („Echo ready” / „REC 2.3 / 5.0s” cu bară roșie / „Echo active”).

**Pauză**: Escape (Android: Back, gamepad: Start, pe ecran: butonul II). Jocul se oprește complet.
Butoane: Resume, Restart from checkpoint, Restart level (de la zero, uită checkpoint-ul), Settings, Main menu.
Pe telefon, jocul intră singur în pauză când ieși din aplicație (buton Home, apel).

**Final de nivel**: timpul, recordul, „NEW RECORD!”, Next level (ascuns dacă nu mai e alt nivel), Play again, Main menu.

**Controale tactile** (pe telefon apar automat; în Editor: Settings > Touch controls: ON):
- stânga: joystick pentru mers;
- jumătatea dreaptă a ecranului: tragi cu degetul ca să rotești camera;
- dreapta jos: JUMP (mare), DASH, ECHO (scrie STOP cât înregistrezi), DEL (șterge clona);
- dreapta sus: II (pauză).

Butoanele sunt un gamepad virtual (componentele OnScreenStick / OnScreenButton din Input System),
deci folosesc exact aceleași acțiuni ca tastatura și gamepad-ul. Codul de mișcare și de Echo nu s-a schimbat.

**Salvarea** e în `Application.persistentDataPath/echorun_save.json` (pe Android, în folderul privat al aplicației).
Se scrie la final de nivel, la checkpoint, când închizi Settings și când aplicația trece în fundal sau se închide.
Scrierea merge întâi într-un fișier temporar care apoi îl înlocuiește pe cel vechi, iar versiunea anterioară
rămâne ca `.bak`. Dacă fișierul principal e stricat, se citește copia; dacă nici ea nu merge, jocul pornește cu valori implicite.
Meniul **Echo Run > Milestone 4 > Delete Save File** șterge salvarea (pentru teste).

## Fișiere

Create:
```
Assets/Scripts/SaveSystem/SaveData.cs           datele salvate + regulile (record, checkpoint, reparare), testat
Assets/Scripts/SaveSystem/ISaveStorage.cs       unde se ține salvarea (fișier acum, cloud mai târziu)
Assets/Scripts/SaveSystem/FileSaveStorage.cs    scriere sigură cu fișier temporar + copie .bak, testat
Assets/Scripts/SaveSystem/SaveLoader.cs         principal -> copie -> valori implicite, testat
Assets/Scripts/SaveSystem/SaveService.cs        încarcă înainte de prima scenă, aplică FPS/volum, salvează la pauza aplicației
Assets/Scripts/Gameplay/GamePause.cs            pauza globală (timp + sunet)
Assets/Scripts/Gameplay/GameUiState.cs          meniu deschis / controale tactile active (pentru cursor)
Assets/Scripts/Gameplay/CameraSettingsApplier.cs  sensibilitate + inversare Y pentru mouse și gamepad
Assets/Scripts/Gameplay/TouchCameraLook.cs      rotirea camerei din degete
Assets/Scripts/Levels/LevelCatalog.cs           lista nivelurilor + scena meniului, testat
Assets/Scripts/Levels/SceneLoader.cs            singurul loc care schimbă scenele (scoate pauza, salvează)
Assets/Scripts/Levels/Checkpoint.cs             trigger + steag
Assets/Scripts/Levels/CheckpointSystem.cs       ultimul checkpoint, respawn, salvare și restaurare
Assets/Scripts/UI/MainMenuController.cs, LevelSelectView.cs, SettingsPanel.cs, PauseMenu.cs,
                  LevelCompletePanel.cs, HudController.cs, TouchControlsView.cs, TouchLookArea.cs,
                  SafeAreaFitter.cs (UI-ul nu intră sub notch), UiTime.cs (format timp, testat)
Assets/Editor/Milestone4Setup.cs                meniul "Echo Run > Milestone 4 > ..."
Assets/Editor/EchoUiBuilder.cs                  funcții care creează butoane, panouri, texte
Assets/Tests/EditMode/SaveSystemTests.cs
Docs/Milestone4.md
```

Modificate:
```
Assets/Scripts/Levels/LevelController.cs        pauză, salvarea rezultatului, restart de la checkpoint / de la zero
Assets/Scripts/Gameplay/CursorLockController.cs cursorul rămâne liber în meniuri și cu controale tactile
Assets/Scripts/EchoRun.asmdef                    referințe noi: Unity.Cinemachine, UnityEngine.UI, Unity.TextMeshPro
Assets/Editor/EchoRun.Editor.asmdef              referințe noi: UnityEngine.UI, Unity.TextMeshPro
Assets/Settings/Input/EchoRunControls.inputactions  acțiune nouă Pause (Escape / gamepad Start)
Assets/Editor/Milestone3Setup.cs                 construcția nivelului împărțită în pași refolosiți de Milestone 4
README.md
```
Șterse: `Assets/Scripts/SaveSystem/.gitkeep`, `Assets/Scripts/UI/.gitkeep`.

Tasta **R** repornește acum de la ultimul checkpoint (înainte: de la start). Fără checkpoint, e același lucru.

## Setup în Unity

1. Fă pull pe branch-ul `milestone-4-menus-touch-saving` și așteaptă compilarea (Console fără erori roșii).
2. Rulează **Echo Run > Milestone 4 > Build Menus and Tutorial Level**.
   - Prima dată poate apărea mesajul că se importă **TextMeshPro Essential Resources**. Apasă OK, așteaptă
     importul și rulează meniul încă o dată.
   - Confirmă înlocuirea scenelor `MainMenu` și `L01_Tutorial` dacă te întreabă.
3. La final se deschide `MainMenu`. Build Profiles conține acum: `MainMenu` (0), `L01_Tutorial` (1), apoi celelalte.
4. Apasă Play.

Folosește de acum meniul Milestone 4. Meniul vechi **Milestone 3 > Build Tutorial Level** reconstruiește nivelul
fără meniuri, HUD și checkpoint-uri.

### Configurarea în Inspector (făcută automat de meniu, pentru verificare sau refacere manuală)

**L01_Tutorial**
- `GameSystems/LevelController`: Level Id `L01_Tutorial`, Player Input = Player, Echo Manager = EchoManager,
  Checkpoints = CheckpointSystem, Restart Action = `Player/Restart`, Pause Action = `Player/Pause`.
- `GameSystems/CheckpointSystem`: Level, Player (PlayerMotor), Follow Camera = PlayerFollowCamera,
  Checkpoints = `Checkpoint_0`, `Checkpoint_1`.
- `Level/Checkpoint_N`: BoxCollider Is Trigger (lățimea platformei × 3 × 1 m, centru y = 1.5), Index 0 / 1, Spawn Point = copilul SpawnPoint,
  Indicator = Flag, materiale `M_CheckpointIdle` / `M_CheckpointActive`.
- `PlayerFollowCamera`: în plus `TouchCameraLook` (Orbit = CinemachineOrbitalFollow, 220° / 140° pe înălțimea ecranului)
  și `CameraSettingsApplier` (Axis Controller = CinemachineInputAxisController, Vertical Axis Name `Look Orbit Y`).
- `EventSystem`: EventSystem + Input System UI Input Module (acțiunile implicite).
- `GameUI` (Canvas Screen Space Overlay, Canvas Scaler Scale With Screen Size 1920×1080, Match 0.5) are componentele
  TouchControlsView, HudController, PauseMenu, LevelCompletePanel. Copilul `SafeArea` are SafeAreaFitter.
- `SafeArea/TouchControls/StickBase/StickKnob`: On-Screen Stick, Control Path `<Gamepad>/leftStick`, Movement Range 120.
- Butoanele tactile: On-Screen Button cu Control Path `<Gamepad>/buttonSouth` (JUMP), `buttonEast` (DASH),
  `buttonNorth` (ECHO), `buttonWest` (DEL). `LookArea` are Image transparentă cu Raycast Target bifat + TouchLookArea.

**MainMenu**: `MenuUI` are MainMenuController și LevelSelectView (Catalog = `Assets/Settings/Levels/LevelCatalog.asset`).

**LevelCatalog**: Main Menu Scene `MainMenu`; Levels[0] = `L01_Tutorial` / `Tutorial` / `L01_Tutorial`.
Pentru un nivel nou: adaugă-l aici, în Build Profiles, și pune în scenă un LevelController cu același Level Id.

## Checklist de test

Meniu și salvare (în Editor):
- [ ] Rulează **Delete Save File**, apoi Play în `MainMenu`: apar Play, Settings, Quit (fără Continue).
- [ ] Play → lista arată „1. Tutorial    New”. Click → se încarcă nivelul, cursorul se blochează la click.
- [ ] HUD: timpul crește; E → „REC x.x / 5.0s” și bara roșie; după oprire „Echo active”.
- [ ] Rezolvă puzzle-ul, treci de ușă: steagul CP0 devine albastru și apare „Checkpoint”.
- [ ] Cazi intenționat în golul de 2.5 m: revii la CP0, nu la start; clona e tot pe placă.
- [ ] Treci golul de 2.5 m (o săritură) → CP1. Golul de 4.5 m nu se trece cu o săritură, cu dubla da.
- [ ] Ieși din Play după CP1, intră iar: apare **Continue**; te pune la CP1 și timpul pornește de unde era.
- [ ] Ajungi la stâlp: ecranul de final arată timpul, recordul și „NEW RECORD!”. Next level e ascuns (e un singur nivel).
- [ ] Play again → nivelul pornește de la start (checkpoint-ul s-a șters la final). Termină mai încet: fără „NEW RECORD!”, recordul rămâne.
- [ ] Main menu → Play: lista arată „Best m:ss.cc”.

Pauză:
- [ ] Escape: jocul îngheață (clona, podul, timpul), cursorul e liber. Escape iar sau Resume: continuă, cursorul se blochează.
- [ ] În pauză, E / spațiu nu fac nimic.
- [ ] Restart from checkpoint: pornești la ultimul steag. Restart level: pornești de la start.
- [ ] Settings din pauză: sensibilitatea și Invert Y se simt imediat cu mouse-ul; Back revine la meniul de pauză.

Controale tactile în Editor (Settings > Touch controls: ON; cu mouse-ul se simulează un deget):
- [ ] Apar joystick-ul, butoanele și II; cursorul nu se mai blochează.
- [ ] Tragi joystick-ul: stickman-ul merge în direcția camerei. JUMP / DASH / ECHO / DEL funcționează. ECHO scrie STOP cât înregistrezi.
- [ ] Tragi pe jumătatea dreaptă: camera se rotește. Invert Y și sensibilitatea se aplică și aici.
- [ ] II deschide pauza; în pauză butoanele tactile dispar.

Pe telefon (după Milestone 6, sau acum dacă faci un build de test cu Android Build Support):
- [ ] Controalele apar singure; două degete în același timp (joystick + JUMP) merg.
- [ ] Butonul Home în timpul nivelului, apoi revii: jocul e în pauză.
- [ ] Închizi aplicația forțat după un checkpoint și o redeschizi: Continue te duce la checkpoint.
- [ ] Pe un telefon cu notch, nimic nu e acoperit (SafeAreaFitter).

## Probleme cunoscute și limite

- Nimic din Milestone 4 nu a fost rulat în Unity sau pe telefon; doar compilat și testat cu teste unitare.
- Când controalele tactile sunt pornite, camera nu mai ascultă de mouse sau stick-ul drept al gamepad-ului (doar de degete).
- Starea plăcilor, podului și clonei nu se salvează; după Continue de la un checkpoint ele sunt la starea inițială.
  Checkpoint-urile sunt puse după ușă, deci de acolo nivelul se poate termina fără clonă.
- Volumul nu are încă efect audibil: jocul nu are încă sunete (vin la Milestone 6).
- Textele UI sunt în engleză; traducerea poate veni mai târziu.
- Dacă Unity 6 cere actualizarea API-ului TextMeshPro (de ex. `enableWordWrapping`), nu am folosit așa ceva, dar Console va spune exact linia.
- Platformele mobile (MVP punctul 12) încă nu sunt făcute.
