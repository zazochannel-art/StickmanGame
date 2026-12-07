# Milestone 2 — Echo: EchoRecorder, EchoPlayback, EchoManager

Scop: înregistrarea mișcării jucătorului (până la 5 s), clona Echo albastră și transparentă care
reia exact traseul, o singură clonă, ștergere și refacere.

Milestone 2 se construiește peste Milestone 1 (branch-ul `milestone-2-echo` pornește din
`milestone-1-player-movement`). Testează întâi Milestone 1.

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| `EchoRun`, `EchoRun.Editor` și testele se compilează pe assembly-urile Unity + Input System 1.20.3 + Cinemachine 3.1.8 | Da, 0 erori |
| Bufferul de înregistrare (`EchoRecording`): capacitate fixă, ordine în timp, interpolare, evenimente de săritură, copiere | 9 teste noi, toate trec (29/29 în total, cu cele 20 din M1) |
| Testele prind greșeli (am stricat intenționat interpolarea și limita evenimentelor) | Da, 3 teste au picat, apoi au trecut după revenire |
| Înregistrarea, redarea și clona rulate în Unity, materialul transparent în URP | **Nu.** Unity nu poate rula în mediul meu; de confirmat cu lista de mai jos |

## Cum funcționează

1. **E** (gamepad: Y / North) pornește înregistrarea. La punctul de start apare un disc albastru.
2. **E** din nou, sau automat după **5 s**, oprește înregistrarea.
3. Jucătorul e mutat înapoi la punctul de start (se poate opri din `DefaultEchoSettings`).
4. După 0.15 s clona albastră pornește din același punct și reia exact traseul înregistrat, cu
   animația de alergare, flip la dubla săritură și înclinarea la dash.
5. La final clona rămâne în ultima poziție (ca să țină apăsată o placă în Milestone 3).
   Opțional, `Loop Playback` o face să reia traseul în buclă.
6. **Q** (gamepad: X / West) șterge clona sau anulează înregistrarea în curs.
7. **E** cât timp există o clonă: o șterge și pornește o înregistrare nouă. Există mereu cel mult o clonă.

Înregistrările mai scurte de 0.25 s sunt ignorate (apăsare dublă accidentală).

Clona reia **poziții**, nu input-uri, deci urmează traseul identic indiferent de FPS. Are un
Rigidbody kinematic și un collider de tip trigger: plăcile din Milestone 3 o vor detecta, iar
jucătorul și camera trec prin ea.

Performanță: bufferele (252 de cadre la 50 Hz × 5 s) sunt alocate o singură dată, la pornirea
scenei. Clona e creată o singură dată și reutilizată (pool de 1). Înregistrarea și redarea nu
alocă memorie în timpul jocului.

## Fișiere

Create:
```
Assets/Scripts/Echo/EchoSettings.cs        ScriptableObject: durată maximă, rată de eșantionare, buclă, întoarcere la start
Assets/Scripts/Echo/EchoFrame.cs           un eșantion: timp, poziție, rotație, viteză, flag-uri
Assets/Scripts/Echo/EchoRecording.cs       buffer fix + interpolare + evenimente (testat)
Assets/Scripts/Echo/EchoRecorder.cs        pe Player: eșantionează mișcarea în LateUpdate
Assets/Scripts/Echo/EchoPlayback.cs        pe clonă: reia înregistrarea, sursă de animație
Assets/Scripts/Echo/EchoManager.cs         stări Idle / Recording / Active, input, pool de 1
Assets/Scripts/Player/IStickmanMotionSource.cs   starea de mișcare pentru animator (jucător sau clonă)
Assets/Editor/Milestone2Setup.cs           meniul "Echo Run > Milestone 2 > Add Echo System"
Assets/Tests/EditMode/EchoRecordingTests.cs
Docs/Milestone2.md
```

Modificate:
```
Assets/Scripts/Player/PlayerMotor.cs              implementează IStickmanMotionSource (+ RunSpeed)
Assets/Scripts/Player/StickmanProceduralAnimator.cs   câmpul "motor" a devenit "Motion Source" (orice IStickmanMotionSource);
                                                  referințele vechi se păstrează (FormerlySerializedAs)
Assets/Settings/Input/EchoRunControls.inputactions    acțiuni noi: Echo (E / North), DeleteEcho (Q / West)
Assets/Editor/Milestone1Setup.cs                  construcția stickman-ului mutată în BuildStickmanVisual (refolosită pentru clonă)
README.md
```
Șters: `Assets/Scripts/Echo/.gitkeep` (folderul nu mai e gol).

Generate în Unity de unealta de setup: `Assets/Materials/M_Echo.mat`,
`Assets/Settings/Echo/DefaultEchoSettings.asset`, `Assets/Prefabs/Echo.prefab`, plus
`EchoRecorder` adăugat pe `Player.prefab` și `EchoManager` + `EchoRecordStartMarker` în scena de test.

## Bug-uri și limitări cunoscute

1. **Nerulat în Unity încă.**
2. Clona reia pozițiile, nu fizica: dacă în Milestone 3 o platformă mobilă se mișcă altfel decât
   la înregistrare, clona va urma traseul vechi (poate „pluti”). De tratat în M3 dacă deranjează.
3. Încă nu există UI: nu se vede un cronometru al înregistrării, doar discul de start și log-ul.
   `EchoManager` expune `State`, `RecordingElapsed`, `MaxRecordDuration` și evenimentul
   `StateChanged` pentru UI-ul din Milestone 4.
4. Evenimentul de săritură al clonei poate întârzia cu până la un eșantion (20 ms) față de original.
5. Pe telefon nu există încă butoane touch pentru Echo (Milestone 4).
6. Dacă materialul `M_Echo` apare opac sau roz: URP nu era activ la crearea lui. Șterge
   `M_Echo.mat` și rulează din nou unealta; sau în Inspector pune Surface Type = Transparent și
   Base Color = (64, 166, 255, alpha 97).

## Setup în Unity

1. Milestone 1 trebuie să fie deja configurat (vezi `Docs/Milestone1.md`), inclusiv
   **Echo Run > Milestone 1 > Build Player and Test Scene**.
2. Ia branch-ul `milestone-2-echo` (sau main după merge) și așteaptă recompilarea.
3. Meniul **Echo Run > Milestone 2 > Add Echo System**. Deschide `M1_MovementTest`, o salvează
   cu Echo adăugat. Rularea repetată refolosește ce există.
4. Play.

### Configurarea din Inspector (ce face unealta)

**DefaultEchoSettings** (`Assets/Settings/Echo`): Max Record Duration 5, Sample Rate 50,
Min Record Duration 0.25, Return Player To Record Start bifat, Loop Playback nebifat,
Playback Start Delay 0.15.

**Player.prefab**: componenta nouă `Echo Recorder`, Settings = `DefaultEchoSettings`.

**Echo.prefab**:
- `Echo Playback` (Capacity 512).
- `Rigidbody`: Is Kinematic bifat, Use Gravity nebifat.
- `Capsule Collider`: Is Trigger bifat, Center (0, 0.9, 0), Height 1.8, Radius 0.3.
- Copil `Visual` cu `Stickman Procedural Animator`, Motion Source = `Echo Playback` de pe rădăcină.
  Toate MeshRenderer-ele folosesc `M_Echo`, Cast Shadows Off, Receive Shadows nebifat.

**M_Echo**: URP Lit, Surface Type Transparent, Blending Alpha, Base Color (0.25, 0.65, 1, 0.38),
Smoothness 0.6, Emission on (0.08, 0.28, 0.64).

**Scena, GameSystems/EchoManager**: Settings = `DefaultEchoSettings`, Recorder = `Echo Recorder`
de pe Player, Echo Prefab = `Echo.prefab`, Record Start Marker = `EchoRecordStartMarker`,
Echo Action = `Player/Echo`, Delete Echo Action = `Player/DeleteEcho`.

**EchoRecordStartMarker**: disc (cilindru 1 × 0.01 × 1) cu `M_Echo`, fără collider.

## Checklist de testare (acceptanță Milestone 2)

- [ ] Consola fără erori la recompilare, la rularea uneltei și la Play.
- [ ] Test Runner > EditMode: toate cele 29 de teste trec.
- [ ] În Hierarchy, la Play, apare un obiect `Echo` inactiv (creat o singură dată).
- [ ] E: apare discul albastru la picioarele jucătorului.
- [ ] Mergi, sari, dublă săritură, dash, apoi E: jucătorul revine pe disc, discul dispare.
- [ ] Clona albastră transparentă pornește din același loc și repetă exact traseul (inclusiv
      săriturile, flip-ul la dubla săritură și dash-ul).
- [ ] Clona nu aruncă umbre, se vede prin ea, iar jucătorul trece prin ea fără să se blocheze.
- [ ] La final clona rămâne pe loc, nemișcată.
- [ ] Înregistrare fără a apăsa E a doua oară: se oprește singură la 5 s și clona pornește.
- [ ] Q șterge clona. Q în timpul înregistrării o anulează (discul dispare, nu apare clonă).
- [ ] E cu o clonă existentă: clona dispare și începe o înregistrare nouă (niciodată două clone).
- [ ] O apăsare dublă rapidă pe E nu creează o clonă.
- [ ] În `DefaultEchoSettings`: Loop Playback bifat → clona reia traseul în buclă;
      Return Player To Record Start debifat → jucătorul rămâne unde a oprit înregistrarea.
- [ ] Gamepad: Y pornește/oprește, X șterge.
- [ ] Profiler (opțional): în timpul înregistrării și redării, GC Alloc 0 B pe frame pentru scripturile Echo.
