# Nivelurile 2 și 3

Scop: încă două niveluri după tutorial, cu puzzle-uri noi care folosesc clona Echo, plăcile și platformele mobile.
Branch-ul `levels-2-3` pornește din `milestone-6-optimisation-android`.

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| Runtime, editor, co-op, setările Android și testele se compilează | Da, 0 erori (co-op tot pe semnăturile copiate, ca în M5) |
| Distanțele nivelurilor, verificate cu modelul real de mișcare (`LevelReachTests`, 6 teste noi): ce trebuie sărit se poate sări, ce trebuie să ceară platformă/pod nu se poate sări | 94/94 teste trec |
| Simularea a prins 3 greșeli în primul meu plan, reparate înainte de commit: (1) golurile de 10–13 m se puteau sări (cea mai lungă săritură: săritură + dublă săritură + dash ≈ 12.4 m, plus 0.6 m raza capsulei); (2) în nivelul 2 puteai trece singur prin ușă de pe placa A (7.55 m în 0.6 s); (3) același lucru la podul de 13 m și golul de 12 m din tutorial | Da |
| Nivelurile jucate în Unity | **Nu.** Unity nu poate rula în mediul meu |

## Cum le generezi

1. Fă pull la branch-ul `levels-2-3`.
2. **Echo Run > Milestone 5 > Build Online Co-op** (sau **Milestone 4 > Build Menus and Tutorial Level** dacă nu ai pachetele de rețea).
   Unealta construiește acum, pe rând, toate nivelurile din listă (tutorial, nivelul 2, nivelul 3) și meniul principal,
   și le pune în Build Settings (MainMenu primul). Te întreabă înainte să înlocuiască o scenă care există deja.
3. Catalogul de niveluri (`Assets/Settings/Levels/LevelCatalog.asset`) primește automat nivelurile noi, în ordine.
   Dacă ai editat catalogul de mână, intrările tale rămân; doar cele lipsă se adaugă.
4. Scene noi: `Assets/Scenes/L02_Timing.unity` și `Assets/Scenes/L03_SkySteps.unity`.

Nivelul 2 se deblochează după ce termini tutorialul, nivelul 3 după nivelul 2 (din Level Select sau cu butonul **Next** de la final).

## Legenda culorilor

- **Placă portocalie**: o apasă oricine (tu sau clona).
- **Placă albastră** (nouă): o apasă **doar clona Echo**. Pe tine nu te simte.
- **Placă cu zăvor** (nouă, portocalie): odată apăsată rămâne apăsată.
- **Platformă portocalie**: platformă mobilă.

## Nivelul 2 — „Timing”

```
                     [Platforma finish + stâlp]          z 48..56
                            |  pod 14 m (placa B)
                     [coridor]                           z 28..34
      =====perete=====[ UȘA 2 ]=====perete=====          z 29   (placa A)
   [ camera mare 12×12:  placa A (-5, 20)   placa B (4.5, 18.5)   CP1 ]   z 16..28
                     [coridor, CP0]                      z 4..16
      =====perete=====[ UȘA 1 ]=====perete=====          z 8    (placa albastră)
 [prag 1.2 m + placă ALBASTRĂ]  [Start 8×8]              z -4..4
```

Soluția:
1. **Ușa 1**: placa albastră e pe un prag de 1.2 m, la 1.5 m de start. Apasă **E**, sari pe prag, stai pe placă, **E**.
   Clona stă pe placă, ușa se deschide.
2. **Ușa 2 + podul**: placa A deschide ușa, placa B scoate podul. Ești o singură persoană cu o singură clonă,
   deci clona trebuie să le apese pe amândouă, una după alta:
   - Stai lângă ușa 2 și apasă **E**.
   - Mergi pe placa A (~1.5 s) și **stai acolo ~1 s**.
   - Mergi pe placa B (~1.6 s) și apasă **E**. Total ~4 s din cele 5.
   - Revii la început. Cât clona stă pe A, ușa se deschide: treci prin ea. Apoi clona merge pe B și rămâne acolo
     (clona își păstrează ultima poziție), deci podul rămâne întins. Treci podul.
3. De ce nu merge altfel: de pe placa A până dincolo de ușă sunt 10.5 m; când cobori de pe placă, ușa se închide
   în 0.6 s, timp în care ajungi cel mult ~7.6 m (cu dash). Placa B e la 9.6 m de A, deci clona nu le poate ține pe amândouă deodată.

Checkpoint-uri: CP0 în coridorul de după ușa 1, CP1 la intrarea în camera mare (înainte de ușa 2, ca să nu rămâi blocat
în spatele unei uși închise).

## Nivelul 3 — „Sky Steps”

```
                       [Finish + stâlp]                    z 87..95
                            ↕  platforma mobilă M4
                     [coridor, CP2]                        z 66..73
      =====perete=====[ UȘA 3 ]=====perete=====            z 68.5  (placa albastră de pe prag)
   [ Platforma 2, CP1, prag înalt 2.4 m + placă ALBASTRĂ ]  z 57..66
                            |  pod 14 m (placa cu zăvor)
   [ Platforma 1, CP0 ] ←→ platforma mobilă M3 ←→ [insulă + placă cu ZĂVOR]   z 34..43, x 19..23
                            ↕  platforma mobilă M2
                       [insulă]                            z 18..20
                            ↕  platforma mobilă M1
                       [Start]                             z -4..4
```

Soluția:
1. **M1 și M2**: două platforme mobile la rând (10 m dus-întors, 3 s drumul, 1.2 s pauză). M2 e decalată cu jumătate
   de ciclu față de M1: când ajungi pe insulă, M2 tocmai pleacă sau vine — aștepți pe insulă.
2. **Placa cu zăvor**: podul de 14 m din față apare doar după ce apeși placa de pe insula din dreapta. M3 merge lateral
   până acolo. Calci o dată pe placă: podul rămâne. Te întorci cu M3 și treci podul.
3. **Ușa 3**: placa albastră e pe un prag de 2.4 m — trebuie **dublă săritură**. Doar clona o poate apăsa:
   **E**, dublă săritură pe prag, stai pe placă, **E**. Clona ține ușa deschisă.
4. **M4**: ultima platformă mobilă te duce peste ultimul gol de 14 m la finish.

Fiecare gol fără platformă are 14 m (cea mai lungă săritură posibilă ~13 m cu tot cu capsula), deci nu se poate trișa.
Platformele mobile se opresc la 0.5 m de margini.

## Alte schimbări

- **Tutorial**: podul are acum 14 m (era 13 m) și startul, placa și punctul de start sunt cu 1 m mai în spate; golul
  platformei mobile are 14 m (era 12 m), platforma merge 10 m, finish-ul e la z 57. Motivul e în tabelul de sus.
- **Co-op**: punctele de start co-op se pun acum lângă punctul de start al fiecărui nivel (înainte erau fixe, doar pentru tutorial).
- **Co-op + placa cu zăvor**: la **Restart** în co-op scena nu se reîncarcă, așa că gazda eliberează acum plăcile cu zăvor
  (`PressurePlate.ResetLatch`). O placă pe care stă cineva în acel moment se eliberează imediat ce pleacă. Offline,
  restartul reîncarcă scena, deci nu se schimbă nimic.

## Fișiere

Noi:
- `Assets/Editor/Levels/LevelDefinitions.cs` — lista nivelurilor (id, nume, scenă, cine le construiește). Un nivel nou = o linie aici + o clasă.
- `Assets/Editor/Levels/LevelKit.cs` — piese comune: platformă, ușă cu pereți, placă (normală/albastră/cu zăvor), pod, platformă mobilă, checkpoint.
- `Assets/Editor/Levels/Level02Timing.cs`, `Assets/Editor/Levels/Level03SkySteps.cs` — cele două niveluri.
- `Assets/Tests/EditMode/LevelReachTests.cs` — verifică distanțele cu modelul de mișcare.

Modificate:
- `Assets/Editor/Milestone3Setup.cs` — scena de bază (cameră, jucător, Echo, LevelController) separată de geometria tutorialului; placa poate fi „doar Echo” și „cu zăvor”; material nou `M_PlateEchoOnly`.
- `Assets/Editor/Milestone4Setup.cs` — construiește toate nivelurile din listă, catalogul primește nivelurile lipsă.
- `Assets/Editor/Milestone6Content.cs` — platforma mobilă din tutorial, funcție comună pentru platforme mobile.
- `Assets/Editor/Multiplayer/Milestone5Setup.cs` — puncte de start co-op relative la start.
- `Assets/Scripts/Gameplay/PressurePlate.cs` — `ResetLatch()`.
- `Assets/Scripts/Multiplayer/CoopLevelManager.cs` — eliberează plăcile cu zăvor la restart (pe gazdă).

## Setări în Inspector (dacă vrei să modifici de mână)

- **PressurePlate**: `Accept Player` debifat = placă doar pentru clonă; `Accept Echo` bifat; `Latch` bifat = rămâne apăsată;
  `Targets` = ușile/podurile pe care le acționează.
- **MovingPlatform**: `Travel` (cât și încotro merge), `Travel Time`, `Wait Time`, `Phase Offset` (0..1, decalaj în ciclu).
- Dacă schimbi valorile de mișcare (`PlayerMovementSettings`: săritură, dash, viteză), rulează testele: `LevelReachTests`
  îți spune dacă vreun gol a devenit prea scurt sau vreun prag prea înalt.

## Probleme cunoscute

- Nimic nu a fost jucat în Unity. Mai ales de verificat: dacă e destul timp la ușa 2 din nivelul 2 și dacă pauza
  platformelor mobile e confortabilă pe telefon.
- Sincronizarea ușii cu jucătorul care trece: am presupus că ușa te blochează imediat ce începe să se închidă (cazul cel mai sever).
- În co-op, pe nivelul 2 un coechipier poate ține placa A, deci puzzle-ul devine mai ușor. E intenționat (co-op).

## Checklist de testare

- [ ] Meniul de build construiește 3 niveluri + meniul fără erori în Consolă; Build Settings: MainMenu, L01, L02, L03.
- [ ] Level Select: 3 niveluri, 2 și 3 blocate la început; se deblochează pe rând.
- [ ] Tutorial: podul de 14 m ajunge la platforma finish; placa e la îndemână din start; platforma mobilă se oprește la ~0.5 m de margini.
- [ ] Nivelul 2: pe placa albastră nu se întâmplă nimic când stai tu; clona o apasă și ușa 1 se deschide.
- [ ] Nivelul 2: stând tu pe placa A și fugind spre ușă, ușa se închide înainte să treci.
- [ ] Nivelul 2: soluția cu clona (A, pauză, B) merge; clona rămâne pe B; podul rămâne.
- [ ] Nivelul 2: căzut de pe pod → revii la CP1 în camera mare.
- [ ] Nivelul 3: M1 și M2 te duc pe insulă și pe Platforma 1; nu poți sări golurile fără ele.
- [ ] Nivelul 3: placa cu zăvor rămâne verde după ce pleci; podul rămâne.
- [ ] Nivelul 3: pragul de 2.4 m se urcă doar cu dublă săritură; clona apasă placa albastră și ușa 3 se deschide.
- [ ] Nivelul 3: M4 te duce la finish; **Next** după nivelul 2 încarcă nivelul 3.
- [ ] Co-op: pe nivelurile 2 și 3 jucătorii apar pe platforma de start; Restart pe nivelul 3 retrage podul cu zăvor.
