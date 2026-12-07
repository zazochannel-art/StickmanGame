# Milestone 6 — Optimizare, testare, build Android

Scop: punctele MVP care lipseau (platforme mobile, sunete și efecte vizuale), setările Android pentru Google Play,
build-uri dintr-un click și unelte de măsurat performanța pe telefon.

Se construiește peste Milestone 5 (branch-ul `milestone-6-optimisation-android` pornește din `milestone-5-online-coop`).

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| Runtime, editor, co-op și teste se compilează | Da, 0 erori (co-op tot pe semnăturile copiate, ca în M5) |
| Scriptul de setări Android se compilează | Pe API-ul Unity 2021 cu 3 înlocuiri mecanice (`NamedBuildTarget`, `AndroidApiLevel36`, `optimizedFramePacing`), pe care le-am verificat în documentația Unity 6.3 |
| Logica pură: drumul platformei mobile (așteptare, mers lin, fără salturi între cadre, repetare, decalaj) și sunetele generate (lungime, fără valori în afara intervalului, fără „clic” la început/sfârșit, deterministe, fiecare sunet are o rețetă) | 12 teste noi; 88/88 în total trec |
| Testele prind greșeli: am stricat intenționat așteptarea platformei și intrarea lină a sunetului, au picat 4 teste, apoi am pus codul la loc | Da |
| Cerințe Android: Unity 6.3 merge pe Android 7.1+ (API 25); Google Play cere target API 36 pentru aplicații noi și update-uri din 31 august 2026 | Din documentația Unity și Android (link-uri jos) |
| Jocul rulat în Unity sau pe telefon, build-ul APK/AAB făcut | **Nu.** Unity nu poate rula în mediul meu |

## Ce e nou în joc

**Platformă mobilă** în tutorial, după golul de 4.5 m:
```
 ... [CP1] gol 4.5 m [platformă + CP2]  ←— platformă portocalie 3×3 m, 10 m dus-întors —→  [platformă nouă + stâlp]
```
- Merge 3 s într-o direcție, stă 1.2 s la fiecare capăt. Te duce cu ea cât stai pe ea (și când sari pe loc).
- Cazi → revii la CP2. Golul are 14 m, deci nu se poate sări fără platformă (cea mai lungă săritură posibilă, cu dublă săritură și dash, e ~12.4 m; corectat odată cu nivelurile 2 și 3, înainte era 12 m).
- În co-op, platformele folosesc ceasul comun al rețelei, deci sunt în același loc pe toate telefoanele (nu se trimite nimic în plus).

**Sunete** (fără fișiere audio, generate din cod la pornire): săritură, dublă săritură, dash, aterizare (mai tare cu cât cazi
de mai sus), start înregistrare Echo, apariția clonei, ștergerea ei, placă apăsată/eliberată, checkpoint, final de nivel,
clic pe butoane. Volumul din Settings funcționează acum.
Le poți înlocui oricând cu sunete reale: `Assets/Settings/Audio/SoundLibrary.asset` > la fiecare sunet, câmpul **Clip**.

**Efecte vizuale**: praf la săritură/aterizare/dash, scântei la dublă săritură, la clona Echo (albastru), la placă (galben),
la checkpoint (turcoaz), confetti la final.

**Contor FPS** (stânga sus, sub starea Echo): doar în Editor și în build-urile Development; în release nu apare.
Arată FPS, timpul mediu și cel mai lung cadru din ultima jumătate de secundă (cel mai lung cadru arată sacadările).

## Optimizări pentru Android

În cod:
- Sunetele folosesc 8 AudioSource create o singură dată (pool); niciun obiect audio nu se creează în timpul jocului.
- Efectele nu creează obiecte: câte un singur sistem de particule pe tip emite la poziția cerută (`ParticleSystem.Emit`).
  Particulele sunt opace (fără transparență), deci nu încarcă GPU-ul cu suprapuneri.
- Clona Echo era deja refolosită (o singură instanță), iar HUD-ul folosea deja `SetText` fără alocări; am verificat restul
  scripturilor pentru alocări sau căutări (`Find`, `GetComponent`) în fiecare cadru: nu sunt.
- Platforma mobilă își calculează poziția din timp (nu acumulează erori) și sincronizează fizica o singură dată pe cadru.
- Ecranul nu se mai stinge în timpul jocului; doar landscape.

În setări (meniul **Echo Run > Milestone 6 > Apply Android Settings**):
- IL2CPP, doar ARM64 (cerut de Google Play), stripping Low (sigur pentru serviciile online).
- Min API 25 (Android 7.1), target API 36 (Android 16).
- Vulkan, cu OpenGL ES 3 de rezervă; Optimized Frame Pacing.
- Landscape stânga/dreapta; desenează și sub notch (UI-ul rămâne în zona sigură).
- Permisiunea de internet (pentru co-op).
- Pe asset-ul URP folosit de Android: HDR oprit, umbre până la 40 m, fără umbre de la luminile secundare.
- Numele produsului și package name-ul se schimbă **doar** dacă au valorile implicite Unity
  (devin „Stickman: Echo Run” și `com.echorun.stickmanechorun`). Pune-ți package name-ul tău înainte de prima publicare:
  după primul upload pe Google Play nu se mai poate schimba.

## Fișiere

Noi:
- `Assets/Scripts/Gameplay/PlatformPath.cs` (logică pură, testată), `PlatformClock.cs`, `MovingPlatform.cs`, `MobileRuntimeSettings.cs`
- `Assets/Scripts/Gameplay/Feedback/`: `SfxId.cs`, `ProceduralSfx.cs` (testat), `SoundLibrary.cs`, `AudioService.cs`,
  `ButtonClickSound.cs`, `VfxPlayer.cs`, `FeedbackHooks.cs`
- `Assets/Scripts/UI/PerformanceOverlay.cs`
- `Assets/Scripts/Multiplayer/NetworkPlatformClock.cs`
- `Assets/Editor/Milestone6Content.cs` (conținutul scenelor), `Assets/Editor/Milestone6Setup.cs` (setări Android, build)
- `Assets/Tests/EditMode/FeedbackAndPlatformTests.cs`

Modificate:
- `PlayerMotor.cs`: jucătorul e purtat de platforma pe care stă.
- `CoopLevelManager.cs`: pornește ceasul comun pentru platforme.
- `Milestone4Setup.cs`: adaugă conținutul Milestone 6 la fiecare construire a scenelor.

## Setup în Unity

1. Fă pull pe branch-ul `milestone-6-optimisation-android`. Așteaptă compilarea.
2. Reconstruiește scenele: **Echo Run > Milestone 5 > Build Online Co-op** (sau **Milestone 4 > Build Menus and Tutorial Level**
   dacă nu ai instalat pachetele de rețea). Ambele includ acum și Milestone 6. Prima dată se creează
   `Assets/Settings/Audio/SoundLibrary.asset`, `M_MovingPlatform` și `M_Particle`.
3. Pentru Android: Unity Hub > Installs > Unity 6.3 > **Add modules** > **Android Build Support**
   (cu OpenJDK și Android SDK & NDK Tools).
4. **File > Build Profiles** > Android > **Switch Platform**.
5. **Echo Run > Milestone 6 > Apply Android Settings**. Citește lista din fereastră.
6. Telefonul: activează Developer options și USB debugging, conectează-l prin USB.
7. **Echo Run > Milestone 6 > Build Development APK** → `Builds/Android/EchoRun-dev.apk`.
   Instalează-l (trage-l pe telefon sau `adb install -r Builds/Android/EchoRun-dev.apk`),
   sau folosește **Build And Run** din Build Profiles cu Development Build bifat.
8. Pentru Google Play: creează un keystore (Project Settings > Player > Android > Publishing Settings > Keystore Manager),
   bifează Custom Keystore, apoi **Echo Run > Milestone 6 > Build Release App Bundle (Google Play)** → fișier `.aab`.
   Păstrează keystore-ul și parolele în afara repository-ului; fără ele nu mai poți publica update-uri.

### Configurarea în Inspector (făcută automat, pentru verificare)

**L01_Tutorial**
- `Level/MovingPlatform`: cub 3×0.5×3 la (0, −0.25, 41), material `M_MovingPlatform`, **nu e Static**, Rigidbody Is Kinematic,
  MovingPlatform: Travel (0, 0, 8), Travel Time 3, Wait Time 1.2, Phase Offset 0.
- `Level/FinishPlatform2` (0, −0.5, 56), 6×1×6; `Level/Goal` mutat la (0, 0, 57); `Level/PlatformLanding` = fosta GoalPlatform.
- `Level/Checkpoint_2` la (0, 0, 35), adăugat la CheckpointSystem > Checkpoints (al treilea).
- `AudioService` (rădăcină): Library = `SoundLibrary`, Voices 8.
- `GameSystems/Feedback`: FeedbackHooks (Player, Echo Manager, Level, Checkpoints, Plates = placa nivelului).
- `GameSystems/Feedback/Vfx`: VfxPlayer cu Dust, Sparkle, Confetti. Fiecare ParticleSystem: Simulation Space World,
  Play On Awake oprit, Emission dezactivat, Size over Lifetime 1→0, material `M_Particle` (URP Particles/Unlit).
- `GameUI/SafeArea/PerformanceOverlay`: TextMeshPro + PerformanceOverlay.
- Toate butoanele au ButtonClickSound.

**MainMenu**: `AudioService` (aceeași bibliotecă); toate butoanele (și șablonul din lista de niveluri) au ButtonClickSound.

## Checklist de test

În Editor:
- [ ] Rulează build-ul scenelor; Console fără erori. Play din MainMenu: butoanele fac „clic”.
- [ ] În nivel: săritură, dublă săritură, dash și aterizare au sunet și praf/scântei. Volumul din Settings îl schimbă; 0% = liniște.
- [ ] E: sunet de start; E iar: sunet + scântei albastre la clonă; ștergerea clonei are sunet.
- [ ] Clona pe placă: sunet + scântei galbene. Când pleacă de pe placă: alt sunet.
- [ ] Treci de CP0/CP1/CP2: sunet + scântei turcoaz.
- [ ] Platforma portocalie merge dus-întors. Urci pe ea: te duce cu ea, fără să aluneci și fără tremurat. Poți sări de pe ea.
- [ ] Stai pe ea la capătul îndepărtat, treci pe platforma finală, atingi stâlpul: sunet + confetti.
- [ ] Cazi între platforme: revii la CP2.
- [ ] Pauză (single-player): platforma se oprește și ea.
- [ ] Contorul FPS apare în Editor sub starea Echo.
- [ ] Co-op (2 ferestre): platforma e în același loc în ambele.

Pe telefon (build Development):
- [ ] Se instalează și pornește în landscape; ecranul nu se stinge cât joci.
- [ ] Contorul arată 60 FPS (sau 30 dacă ai ales 30 în Settings) pe un telefon mediu; „max” sub ~33 ms în mod normal.
- [ ] Jocul nu sacadează când apar efectele sau sunetele (urmărește „max” din contor).
- [ ] Pe un telefon cu notch, UI-ul nu e acoperit.
- [ ] Co-op pe două telefoane (Wi-Fi + date mobile).
- [ ] Opțional: Window > Analysis > Profiler conectat la telefon (build Development + Autoconnect Profiler).

## Probleme cunoscute și limite

- Nimic din Milestone 6 nu a fost rulat în Unity sau pe telefon.
- Clona Echo repetă pozițiile înregistrate. Dacă înregistrezi stând pe platforma mobilă, clona repetă drumul din aer
  (platforma nu mai e acolo când clona rulează). Nivelul e făcut astfel încât să nu ai nevoie de clonă după ușă.
- Platforma nu împinge jucătorul dacă te lovește din lateral (poate intra puțin în el). Drumul ei e doar peste gol.
- Sunetele sunt placeholder-e sintetizate (tonuri scurte); nu există muzică.
- Build-ul pentru iOS rămâne pentru mai târziu, cum ai cerut. Codul nu are nimic specific Android în afara meniului de setări.
- Package name-ul implicit `com.echorun.stickmanechorun` trebuie schimbat cu al tău înainte de Google Play.

Surse: [cerințe Android Unity 6.3](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/introducing/requirements-and-compatibility),
[cerința de target API Google Play](https://developer.android.com/google/play/requirements/target-sdk).
