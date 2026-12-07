# Milestone 1 — Arhitectură, jucător, cameră, mișcare

Scop: structura proiectului, stickman-ul din geometrie placeholder, camera third-person Cinemachine,
mișcare cu CharacterController, săritură, dublă săritură și dash, folosind Input System și URP.

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| Scripturile runtime (`EchoRun`) se compilează pe assembly-urile Unity + sursa Input System 1.20.3 | Da, 0 erori |
| Scriptul de editor (`EchoRun.Editor`) se compilează pe UnityEditor + sursa Cinemachine 3.1.8 | Da, 0 erori |
| Testele EditMode se compilează | Da |
| Regulile de mișcare (`PlayerMovementModel`) trec 20 de teste unitare (înălțimi de săritură, dublă săritură, coyote time, buffer, dash, cooldown, tavan) | Da, 20/20, rulate cu NUnit în afara Unity |
| Testele chiar prind greșeli (am stricat intenționat săritura, dash-ul și cooldown-ul) | Da, 5 teste au picat, apoi au trecut din nou după revenire |
| Proiectul deschis în Unity Editor, scena rulată în Play Mode | **Nu.** Unity nu poate rula în mediul meu |
| CharacterController, camera Cinemachine, input-ul real, materialele URP | **Neverificate în Unity.** Le testezi tu cu lista de mai jos |

Compilarea a folosit DLL-uri de referință Unity 2021.3 (nu 6000.3), deci pot apărea avertismente de
API depreciat în Unity 6.3. Nu folosesc API-uri care au fost eliminate.

## Fișiere create

```
.gitignore, .gitattributes, README.md
Docs/Milestone1.md
Assets/Art|Animations|Audio|Materials|Prefabs|Scenes/.gitkeep          (foldere goale cerute)
Assets/Scripts/Echo|UI|Levels|Multiplayer|SaveSystem/.gitkeep           (foldere goale cerute)
Assets/Scripts/EchoRun.asmdef                    assembly runtime (referă Unity.InputSystem)
Assets/Scripts/Player/PlayerMovementSettings.cs  ScriptableObject cu toți parametrii de mișcare
Assets/Scripts/Player/PlayerMovementModel.cs     regulile de mișcare, fără fizică (testabile)
Assets/Scripts/Player/PlayerMotor.cs             leagă input + model + CharacterController
Assets/Scripts/Player/IPlayerInput.cs            interfață input (touch în M4, rețea în M5)
Assets/Scripts/Player/PlayerInputReader.cs       citește Move/Jump/Dash din Input System
Assets/Scripts/Player/PlayerFallRecovery.cs      respawn la cădere sub o înălțime
Assets/Scripts/Player/StickmanProceduralAnimator.cs  animație placeholder (alergare, aer, dash, flip)
Assets/Scripts/Gameplay/CursorLockController.cs  blochează cursorul pe desktop pentru camera cu mouse
Assets/Settings/Input/EchoRunControls.inputactions   acțiunile Move, Look, Jump, Dash
Assets/Editor/EchoRun.Editor.asmdef
Assets/Editor/Milestone1Setup.cs                 meniul "Echo Run > Milestone 1"
Assets/Tests/EditMode/EchoRun.Tests.EditMode.asmdef
Assets/Tests/EditMode/PlayerMovementModelTests.cs
```

Fișiere modificate: niciunul (repo-ul era gol).

Fișiere pe care le generează unealta de setup în Unity (nu sunt în PR):
`Assets/Materials/M_*.mat`, `Assets/Settings/Player/DefaultPlayerMovementSettings.asset`,
`Assets/Prefabs/Player.prefab`, `Assets/Scenes/M1_MovementTest.unity`.

## Ce ar trebui să funcționeze (de confirmat în Unity)

- Alergare relativă la cameră: WASD / săgeți / stick stânga, accelerare și frânare.
- Săritură: Space / butonul A (South). Ținut = 1.6 m; eliberat devreme = săritură scurtă.
- Dublă săritură: încă o apăsare în aer (+1.3 m, în total ~2.9 m dacă e făcută la apex).
- Coyote time 0.12 s (poți sări imediat după ce ai ieșit de pe margine) și buffer 0.12 s (apăsarea
  puțin înainte de aterizare sare la aterizare).
- Dash: Left Shift / click dreapta / B (East) / RB. 5 m în 0.18 s, cooldown 0.6 s, un dash în aer
  pe săritură; în aer păstrează înălțimea. Space în timpul dash-ului îl anulează și sare.
- Camera: orbitează cu mouse-ul / stick dreapta, se trage în fața pereților (Deoccluder), nu intră
  în jucător. Esc eliberează cursorul, click în Game view îl blochează din nou.
- Căderea sub Y = -15 readuce jucătorul la `PlayerSpawn`.

Toate valorile se schimbă în `DefaultPlayerMovementSettings` (și în Play Mode).

## Bug-uri și limitări cunoscute

1. **Nimic nu a fost rulat în Unity încă**, deci comportamentul real al CharacterController-ului,
   al camerei și al input-ului este neconfirmat.
2. Nu există controale touch: pe telefon jucătorul nu poate fi controlat în M1. Joystick-ul virtual
   e în Milestone 4. Testează în Editor cu tastatura sau un gamepad.
3. Animația e procedurală (rotește pivoții membrelor). Nu există încă Animator Controller sau clipuri.
4. Dacă săritura lovește imediat un tavan foarte jos, evenimentul `Landed` poate fi emis fals
   (nu are efect vizibil acum, contează pentru sunetele din M4).
5. Pe pante mai abrupte de ~35° la coborâre rapidă jucătorul poate „sări” scurt de pe pantă
   (`groundStickSpeed` = 3 m/s). Rampa de test are 25°.
6. Când cursorul e liber (după Esc), camera nu mai primește input nici de la gamepad. E intenționat
   ca să nu se rotească camera când muți mouse-ul în Inspector.
7. Repo-ul `StickmanGame` este **public** pe GitHub.

## Setup în Unity

### 1. Creează proiectul Unity (o singură dată)

1. În Unity Hub instalează **Unity 6.3 LTS (6000.3.x)** cu modulul **Android Build Support**
   (cu OpenJDK și Android SDK & NDK Tools).
2. Hub > **New project** > șablonul **Universal 3D**, numele `StickmanGame`, într-un folder nou.
   Deschide-l o dată, apoi închide Unity.
3. **Window > Package Management > Package Manager > Unity Registry**: instalează **Cinemachine**
   (3.1.x). Input System și Test Framework vin deja cu șablonul; verifică doar că sunt instalate.
   Instalează Cinemachine *înainte* de pasul 4, altfel `EchoRun.Editor` nu se compilează.
4. Închide Unity și leagă folderul proiectului de repo (în folderul proiectului, în terminal):
   ```
   git init
   git remote add origin https://github.com/zazochannel-art/StickmanGame.git
   git fetch origin
   git checkout -b main --track origin/main
   ```
   Fișierele din repo nu se suprapun cu cele ale șablonului. Apoi salvează și restul proiectului:
   ```
   git add -A
   git commit -m "Add Unity project settings and packages"
   git push
   ```
5. Deschide proiectul. **Edit > Project Settings > Player > Other Settings > Active Input Handling**
   trebuie să fie **Input System Package (New)** sau **Both**. Dacă Unity cere restart, acceptă.
6. **File > Build Profiles**: alege **Android** și apasă **Switch Platform** (poate dura câteva minute).

### 2. Construiește conținutul Milestone 1

1. Meniul **Echo Run > Milestone 1 > Validate Project Setup**: trebuie să spună că Input System,
   URP și acțiunile sunt în regulă.
2. Meniul **Echo Run > Milestone 1 > Build Player and Test Scene**. Creează materialele, setările,
   prefab-ul `Player` și scena `Assets/Scenes/M1_MovementTest.unity`, pe care o și deschide și o
   adaugă în Build Profiles. Rularea a doua oară refolosește ce există și întreabă înainte de a
   înlocui prefab-ul sau scena.
3. Apasă **Play**. Click în Game view ca să blochezi cursorul.

### 3. Configurarea din Inspector (ce face unealta, ca să o poți reface manual)

**Player** (tag `Player`):
- `CharacterController`: Center (0, 0.9, 0), Height 1.8, Radius 0.3, Step Offset 0.35,
  Slope Limit 50, Skin Width 0.04, Min Move Distance 0.
- `Player Input Reader`: Move Action = `EchoRunControls > Player/Move`, Jump Action = `Player/Jump`,
  Dash Action = `Player/Dash`.
- `Player Motor`: Settings = `DefaultPlayerMovementSettings`, Camera Transform = `Main Camera`
  (gol = folosește Camera.main).
- `Player Fall Recovery`: Kill Height -15, Respawn Point = `PlayerSpawn`.
- Copil `CameraTarget` la (0, 1.5, 0).
- Copil `Visual` cu `Stickman Procedural Animator`: Motor = Player, Body = `Body`,
  Left/Right Arm = `LeftArmPivot`/`RightArmPivot`, Left/Right Leg = `LeftLegPivot`/`RightLegPivot`.
  Primitivele stickman-ului nu au collidere (singurul collider e CharacterController-ul).

**Main Camera**: componenta `CinemachineBrain`, Near Clip 0.1, Far Clip 200.

**PlayerFollowCamera**:
- `CinemachineCamera`: Tracking Target = `Player/CameraTarget`, FOV 60.
- `CinemachineOrbitalFollow`: Orbit Style Sphere, Radius 5.5, Position Damping (0.15, 0.25, 0.15),
  Vertical Axis Range (-20, 70), Value și Center 15.
- `CinemachineRotationComposer`: Damping (0.2, 0.2).
- `CinemachineDeoccluder`: Collide Against Everything, Ignore Tag `Player`, Minimum Distance 0.4,
  Avoid Obstacles on, Camera Radius 0.25, Strategy Pull Camera Forward, Damping 0.3,
  Damping When Occluded 0.05.
- `CinemachineInputAxisController`: Look Orbit X → `Player/Look`, Gain 1; Look Orbit Y →
  `Player/Look`, Gain -1; Orbit Scale dezactivat.

**GameSystems**: `Cursor Lock Controller`, Lock On Start bifat,
Enabled Only While Locked = componenta `CinemachineInputAxisController` de pe PlayerFollowCamera.

### 4. Rulează testele unitare

**Window > General > Test Runner > EditMode > Run All**. Trebuie să treacă toate cele 20 de teste din
`PlayerMovementModelTests`.

## Checklist de testare (acceptanță Milestone 1)

Scena `M1_MovementTest`, Play Mode, tastatură + mouse (repetă ce poți cu gamepad):

- [ ] Consola nu are erori la deschiderea proiectului și la Play.
- [ ] Toate cele 20 de teste EditMode trec.
- [ ] Stickman-ul negru stă pe sol, nu se scufundă și nu plutește.
- [ ] WASD mișcă jucătorul relativ la cameră; corpul se rotește lin spre direcția de mers.
- [ ] Brațele și picioarele se balansează la alergare și se opresc când stai.
- [ ] Space sare; ținut mai mult = săritură mai înaltă decât o apăsare scurtă.
- [ ] Pe `Step_1m` urci cu o singură săritură.
- [ ] Pe `Ledge_2.5m` (portocaliu) **nu** ajungi cu o săritură, dar ajungi cu dublă săritură.
- [ ] A treia apăsare în aer nu face nimic.
- [ ] Dubla săritură face un flip al corpului.
- [ ] Ieși de pe o margine și apeși Space imediat: sare (coyote time) și mai ai și dubla săritură.
- [ ] Apeși Space cu puțin înainte de aterizare: sare imediat la aterizare.
- [ ] Shift face dash ~5 m în direcția de input (sau înainte fără input).
- [ ] Al doilea Shift imediat după nu face dash; după ~0.6 s funcționează iar.
- [ ] Dash în aer păstrează înălțimea; al doilea dash în aceeași săritură nu merge; după aterizare merge.
- [ ] Space în timpul dash-ului oprește dash-ul și sare.
- [ ] Sub `LowCeiling_2.4m` (roșu) săritura se oprește în tavan și jucătorul cade, fără să se lipească.
- [ ] Urci pe `Ramp_25deg` până pe `RampDeck` fără să aluneci și cobori fără să sari de pe rampă.
- [ ] Traseul de la nord (dincolo de marginea solului): gap 3 m cu o săritură, 5 m cu dublă săritură,
      8 m cu dublă săritură + dash. (Simulat, distanța maximă în aer este 3.6 m / 6.8 m / 11.8 m.)
- [ ] Căzut în gol: revii la start în mai puțin de o secundă.
- [ ] Mouse-ul orbitează camera; mouse în sus = camera privește în sus.
- [ ] Camera nu trece prin `CameraWall` când te întorci cu spatele la perete; nu intră în stickman.
- [ ] Esc eliberează cursorul și camera nu se mai rotește; click în Game view o reactivează.
- [ ] Cu gamepad: stick stânga, A sare, B/RB dash, stick dreapta rotește camera.
- [ ] Opțional: schimbă `Jump Height` în `DefaultPlayerMovementSettings` în Play Mode și vezi efectul imediat.

Trimite-mi orice punct care nu trece (cu mesajul din Consolă, dacă există) și îl repar înainte de Milestone 2.
