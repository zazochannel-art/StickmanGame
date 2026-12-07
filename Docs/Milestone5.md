# Milestone 5 — Multiplayer online (co-op)

Scop: 2–4 jucători parcurg nivelurile împreună, pe internet. Unul creează jocul („Host game”) și primește un cod,
ceilalți scriu codul („Join”). Merge și pe date mobile, fără porturi deschise (traficul trece prin Unity Relay).

Se construiește peste Milestone 4 (branch-ul `milestone-5-online-coop` pornește din `milestone-4-menus-touch-saving`).

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| Codul de joc (runtime, editor, teste) se compilează, inclusiv modificările din Milestone 1–4 | Da, 0 erori |
| Codul de rețea se compilează pe API-ul Netcode for GameObjects 2.14 și Multiplayer Services 2.5 | Da, dar **pe copii scrise de mine ale semnăturilor** (stub-uri), nu pe pachetele reale. Semnăturile Netcode le-am copiat din sursa 2.14.0; cele Multiplayer Services, din documentația 2.5 (pachetul nu e public pe GitHub). Unity poate găsi diferențe mici |
| Logica pură: sloturile jucătorilor, masca de biți pentru plăci, viteza estimată a celorlalți jucători | 13 teste noi; 76/76 în total trec |
| Testele prind greșeli: am stricat intenționat eliberarea slotului și filtrul de teleport, au picat 2 teste, apoi am pus codul la loc | Da |
| Conectarea, sincronizarea, plăcile și finalul rulate în Unity cu 2+ instanțe | **Nu.** Unity nu poate rula în mediul meu |

## Cum funcționează (pe scurt)

- **Fiecare telefon își mișcă propriul stickman** exact ca în single-player (aceeași fizică, aceleași controale,
  fără întârziere). Poziția lui e trimisă celorlalți printr-un „avatar” de rețea (`NetworkPlayerAvatar`),
  care la ceilalți arată stickman-ul colorat după slot: negru (host), roșu, verde, mov.
- **Clona Echo** a fiecăruia apare și la ceilalți (`NetworkEchoAvatar`, albastru transparent).
- **Host-ul decide plăcile**: el vede toți jucătorii și toate clonele, deci el calculează ce plăci sunt apăsate
  și trimite rezultatul (un singur număr, un bit pe placă). Celorlalți li se aplică exact aceeași stare, deci podul
  și ușa sunt la fel pe toate ecranele. Poți ține placa cu clona ta **sau cu un coechipier**.
- **Final**: primul care ajunge la stâlp termină nivelul pentru toată echipa (timpul lui).
- **Restart level** (din pauză sau de pe ecranul de final) repornește nivelul pentru toți, fiecare la locul lui de start.
  **Restart from checkpoint** te mută doar pe tine.
- **Pauza nu oprește jocul online** (ceilalți joacă în continuare); doar deschide meniul.
- **Recordurile și checkpoint-urile nu se salvează în co-op**, ca să nu se amestece cu progresul single-player.
- **Main menu** din pauză te scoate din joc. Dacă host-ul iese, toți se întorc în meniu cu mesajul „The game was closed.”
- Cine intră după ce nivelul a pornit apare la locul lui de start; nivelul nu se repornește.

Serviciile Unity folosite: **Authentication** (cont anonim, automat), **Multiplayer Services sessions** (codul jocului)
și **Relay** (conexiunea). Sunt gratuite în limitele planului Unity Gaming Services; pentru un joc mic de test nu plătești nimic.

## Fișiere

Noi:
- `Assets/Scripts/Multiplayer/EchoRun.Multiplayer.asmdef`: assembly separat; se compilează doar după ce instalezi
  pachetele de rețea, deci proiectul nu se strică fără ele.
- `Assets/Scripts/Multiplayer/CoopSession.cs`: logare, Host/Join cu cod, ieșire, mesaje de eroare.
- `Assets/Scripts/Multiplayer/CoopLevelManager.cs`: în fiecare nivel; sloturi, avatare, plăci, final, restart.
- `Assets/Scripts/Multiplayer/NetworkPlayerAvatar.cs`, `NetworkEchoAvatar.cs`: avatarele de rețea.
- `Assets/Scripts/Multiplayer/CoopMenuPanel.cs`, `CoopHud.cs`: ecranul Co-op din meniu și textul „CODE … n/4 players”.
- `Assets/Scripts/Multiplayer/NetworkManagerGuard.cs`: păstrează un singur NetworkManager când revii în meniu.
- `Assets/Scripts/Gameplay/IPlateOccupant.cs`, `CoopSlots.cs`, `AvatarMotion.cs`: logică pură (testată).
- `Assets/Scripts/Levels/NetworkSessionBridge.cs`: legătura dintre fluxul nivelului și rețea (fără dependență de pachetele de rețea).
- `Assets/Editor/Multiplayer/Milestone5Setup.cs` + `EchoRun.Multiplayer.Editor.asmdef`, `Assets/Editor/AssemblyInfo.cs`.
- `Assets/Tests/EditMode/CoopLogicTests.cs`.

Modificate:
- `PressurePlate.cs`: acceptă avatarele de rețea; poate fi controlată din exterior (de host).
- `LevelController.cs`: final și restart prin rețea când ești online; `ResetRun`; nu salvează în co-op.
- `CheckpointSystem.cs`, `SceneLoader.cs`, `GamePause.cs`, `PlayerFallRecovery.cs`: comportament online (vezi mai sus).
- `LevelCompletePanel.cs`: Next level doar pentru host; se ascunde la restart.
- `MainMenuController.cs`: butonul și panoul Co-op.
- `Milestone4Setup.cs`: împărțit în pași reutilizabili (Milestone 5 adaugă piesele de rețea peste aceleași scene).

## Setup în Unity

1. Fă pull pe branch-ul `milestone-5-online-coop`.
2. **Instalează pachetele** (Window > Package Manager > **+** > *Install package by name*):
   - `com.unity.netcode.gameobjects` versiunea `2.14.0` (sau ultima 2.x; 3.x cere Unity 6.7)
   - `com.unity.services.multiplayer` (ultima versiune; aduce Authentication și Relay)
   - pentru test pe un singur PC: `com.unity.multiplayer.playmode`
3. Așteaptă compilarea (Console fără erori roșii). Abia acum apare meniul **Echo Run > Milestone 5**.
4. **Leagă proiectul de Unity Cloud**: Edit > Project Settings > **Services** > alege organizația > *Create project ID*
   (sau *Link* la unul existent). Fără asta, Host/Join dau eroarea „Online services are not available”.
5. Rulează **Echo Run > Milestone 5 > Build Online Co-op**. Confirmă înlocuirea scenelor. Prima dată creează:
   `Assets/Prefabs/NetworkPlayerAvatar.prefab`, `NetworkEchoAvatar.prefab`,
   `Assets/Settings/Network/EchoNetworkPrefabs.asset`, materialele `M_Player2..4`.
6. Se deschide `MainMenu`. Play.

Meniul Milestone 4 încă merge, dar construiește scenele fără rețea. De acum folosește-l pe cel din Milestone 5.

### Configurarea în Inspector (făcută automat de meniu, pentru verificare)

**MainMenu**
- `NetworkManager`: componentele NetworkManagerGuard, UnityTransport, NetworkManager.
  NetworkManager: Network Transport = UnityTransport, Player Prefab = gol (avatarele le creează CoopLevelManager),
  Enable Scene Management bifat, Network Prefabs Lists = `EchoNetworkPrefabs`.
- `MenuUI/SafeArea/MainPanel/Buttons`: Continue, Play, **Co-op online**, Settings, Quit.
- `MenuUI/SafeArea/CoopPanel` (inactiv): CoopMenuPanel cu Catalog, Host Button, Join Button, Code Input (TMP Input Field,
  max 12 caractere, alfanumeric), Status Text, Disable While Busy = Back.
- `MainMenuController`: Coop Panel, Coop Button, Coop Back Button.

**L01_Tutorial**
- `CoopLevelManager`: NetworkObject + CoopLevelManager. Level = LevelController, Catalog, Plates = placa nivelului,
  Spawn Points = `CoopSpawnPoints/CoopSpawn0..3` (x = −1.5, −0.5, 0.5, 1.5; z = −1.5), Player Avatar Prefab, Echo Avatar Prefab.
- `GameUI/SafeArea/CoopStatus`: CoopHud, Label = copilul `Label` (TextMeshPro, sus la mijloc). CoopHud stă pe părinte pentru că ascunde textul offline.

**Prefab-urile avatar**: NetworkObject; NetworkTransform cu Authority Mode = **Owner**, sincronizare doar poziție și
rotație Y; Rigidbody Is Kinematic; CapsuleCollider Is Trigger (înălțime 1.8, rază 0.35, centru y 0.9), dezactivat;
copilul `Visual` (stickman) dezactivat. `NetworkPlayerAvatar.Slot Materials` = M_Stickman, M_Player2, M_Player3, M_Player4.

## Checklist de test

Pregătire (un singur PC): Window > Multiplayer > **Multiplayer Play Mode** > bifează *Player 2* (și 3 dacă vrei).
Apasă Play: se deschid ferestre separate, fiecare e un „telefon”.

Single-player (nimic nu trebuie să se fi stricat):
- [ ] Play > Tutorial merge exact ca în Milestone 4 (puzzle, checkpoint-uri, pauza oprește timpul, recordul se salvează).
- [ ] Textul CODE nu apare în single-player.

Conectare:
- [ ] Fereastra principală: Co-op online > Host game. Statusul trece prin „Signing in… / Creating game… / Loading level…”
      și se încarcă nivelul. Sus scrie „CODE XXXXXX   1/4 players”.
- [ ] Player 2: Co-op online, scrie codul, Join. Se încarcă același nivel; la host scrie „2/4 players”.
- [ ] Cod greșit → „No game with that code.” (sau un mesaj de eroare clar), butoanele redevin active.
- [ ] Back e dezactivat cât timp se conectează.

În nivel:
- [ ] Fiecare își controlează doar stickman-ul lui; pe celălalt îl vezi mișcându-se lin, colorat (host negru, al doilea roșu).
- [ ] Animația celuilalt (mers, săritură) arată normal.
- [ ] Player 2 stă pe placă: podul și ușa se deschid **pe ambele ecrane**. Host-ul poate trece podul.
- [ ] Host-ul înregistrează un Echo și îl lasă pe placă: Player 2 vede clona albastră și podul deschis.
- [ ] Clona lui Player 2 ține placa pentru host.
- [ ] Cine ajunge primul la stâlp: ecranul de final apare la toți, cu timpul lui, fără „NEW RECORD!”.
      Next level apare doar la host (și doar dacă există alt nivel).
- [ ] Play again (oricine): toți revin la start, plăcile/podul se resetează, clonele dispar, ecranul de final se închide.
- [ ] Escape: meniul de pauză apare, dar jocul și celălalt jucător continuă să se miște.
- [ ] Restart from checkpoint te mută doar pe tine.

Ieșire:
- [ ] Player 2 > pauză > Main menu: el ajunge în meniu, la host scrie „1/4 players” și stickman-ul roșu dispare.
- [ ] Player 2 intră iar cu același cod: apare din nou la locul lui.
- [ ] Host > Main menu: Player 2 ajunge în meniu, pe ecranul Co-op scrie „The game was closed.” (sau „Disconnected…”).
- [ ] După ieșire, Play > Tutorial (single-player) merge normal și pauza oprește iar timpul.

Pe două telefoane (după Milestone 6 sau cu un build de test): același checklist, unul pe Wi-Fi și unul pe date mobile.

## Probleme cunoscute și limite

- Nimic din Milestone 5 nu a fost rulat în Unity; codul de rețea a fost compilat doar pe semnături copiate (vezi tabelul).
  Dacă Unity arată erori la `ISession`, `SessionOptions` sau `WithRelayNetwork`, trimite-mi textul din Console.
- Jucătorii trec unii prin alții (nu se împing și nu pot sta unul pe altul). E intenționat pentru moment: coliziunea între
  jucători controlați de telefoane diferite are nevoie de o soluție separată.
- Fiecare telefon decide singur unde e stickman-ul lui (bun pentru co-op între prieteni; nu e protejat împotriva trișatului).
- Un jucător cu internet slab se vede la ceilalți cu mică întârziere (interpolare ~100 ms).
- Clona altui jucător poate „aluneca” scurt în poziție când apare.
- Dacă host-ul pierde conexiunea, jocul se termină pentru toți (nu există migrare a host-ului).
- Starea plăcilor de pe dispozitivele clienților e doar afișată; dacă host-ul are lag, podul la tine se deschide puțin mai târziu.
- Maxim 4 jucători și 32 de plăci pe nivel.
- Platformele mobile (MVP punctul 12) încă nu sunt făcute.
