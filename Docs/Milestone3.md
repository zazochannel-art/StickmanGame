# Milestone 3 — Plăci de presiune, pod, nivel tutorial

Scop: plăci de presiune activate de jucător sau de clona Echo, pod și ușă activate de placă,
finish și completarea nivelului, restart, plus primul nivel jucabil cap-coadă.

Se construiește peste Milestone 2 (branch-ul `milestone-3-tutorial-level` pornește din `milestone-2-echo`).

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| Toate assembly-urile (runtime, editor, teste) se compilează pe Unity + Input System 1.20.3 + Cinemachine 3.1.8 | Da, 0 erori |
| Logica plăcii (`PlateOccupancy`) și a podului/ușii (`ActivationProgress`) | 10 teste noi; 39/39 în total trec |
| Un test a picat prima dată (rotunjire float: podul se retrăgea cu un frame mai târziu); am reparat codul, nu testul | Da |
| Distanțele nivelului comparate cu simularea mișcării: golul de 2.5 m până la placă se sare (max 3.6 m), golul de 13 m nu se poate trece fără pod (max 11.8 m cu dublă săritură + dash). *Actualizare (nivelurile 2–3): o simulare mai fină, cu coyote time și dash la momentul optim, dă ~12.4 m (+0.6 m raza capsulei), așa că podul are acum 14 m și startul e cu 1 m mai în spate.* | Da, din calcul |
| Nivelul jucat în Unity, detecția plăcii, podul, ușa, finish-ul | **Nu.** Unity nu poate rula în mediul meu |

## Nivelul tutorial (`Assets/Scenes/L01_Tutorial.unity`)

```
        [Platforma cu placă]  (placa portocalie)
               | 2.5 m gol
 [Start] ======== pod 14 m (apare doar cât e apăsată placa) ======== [ușă] [finish]
```

Cum se rezolvă:
1. Pornești pe platforma de start. Conturul albastru transparent arată unde va apărea podul.
2. **E**: începe înregistrarea. Sari pe platforma din dreapta și oprește-te pe placa portocalie
   (devine verde, podul se întinde, ușa se ridică, dar dispar imediat ce cobori).
3. **E** (sau aștepți 5 s): te întorci la start. Clona albastră repetă drumul și rămâne pe placă.
4. Placa rămâne apăsată de clonă: podul și ușa rămân deschise. Treci podul până la stâlpul galben.
5. Stâlpul devine verde, controalele se blochează, în Consolă apare timpul. **R** (gamepad: Select) repornește nivelul.

Dacă cazi în gol revii la start. Q șterge clona (podul se retrage).

## Fișiere

Create:
```
Assets/Scripts/Gameplay/IActivatable.cs          interfață pentru ce poate fi pornit/oprit (pod, ușă)
Assets/Scripts/Gameplay/PlateOccupancy.cs         cine stă pe placă (fără alocări, testat)
Assets/Scripts/Gameplay/ActivationProgress.cs    progres 0..1 pentru animații (testat)
Assets/Scripts/Gameplay/PressurePlate.cs          trigger: jucător și/sau Echo, mod momentan sau latch
Assets/Scripts/Gameplay/ActivatableBridge.cs      pod care se întinde/retrage + contur de previzualizare
Assets/Scripts/Gameplay/ActivatableDoor.cs        ușă care culisează
Assets/Scripts/Levels/LevelController.cs          timp, completare nivel, restart
Assets/Scripts/Levels/LevelGoal.cs                trigger de finish (doar jucătorul, nu clona)
Assets/Editor/Milestone3Setup.cs                  meniul "Echo Run > Milestone 3 > Build Tutorial Level"
Assets/Tests/EditMode/GameplayLogicTests.cs
Docs/Milestone3.md
```

Modificate:
```
Assets/Settings/Input/EchoRunControls.inputactions   acțiune nouă Restart (R / gamepad Select)
Assets/Editor/Milestone1Setup.cs, Milestone2Setup.cs   câteva funcții făcute "internal" ca să fie refolosite
README.md
```
Șters: `Assets/Scripts/Levels/.gitkeep`.

Generate de unealtă în Unity: materialele `M_StartPlatform`, `M_PlateBase`, `M_PlateIdle`,
`M_PlatePressed`, `M_Bridge`, `M_Door`, `M_Goal`, `M_GoalReached` și scena `L01_Tutorial`
(pusă prima în lista de scene a build-ului).

## Bug-uri și limitări cunoscute

1. **Nerulat în Unity încă** (nici M1, nici M2).
2. Unity nu trimite `OnTriggerExit` când un obiect e dezactivat în trigger (ex. clona ștearsă cu Q).
   Placa verifică ocupanții la fiecare pas de fizică, deci se eliberează în ≤ 0.02 s + 0.1 s întârziere.
   E tratat, dar e de confirmat în test.
3. Dacă podul se retrage cât stai pe el (ștergi clona), cazi. E intenționat.
4. Ușa nu împinge jucătorul: dacă se închide peste el, poate rămâne în ea. În tutorial nu se
   întâmplă, pentru că placa nu se eliberează cât clona stă pe ea.
5. Fără UI: completarea se vede doar prin stâlpul verde, controalele blocate și mesajul din
   Consolă. Ecranul de final, meniurile, checkpoint-urile și salvarea vin în Milestone 4.
6. Platformele mobile (din lista MVP) nu sunt în acest milestone. Le pot adăuga în M4 sau separat.
7. Fără sunete și efecte vizuale încă.

## Setup în Unity

1. Rulează întâi uneltele din M1 și M2 (`Echo Run > Milestone 1 > Build Player and Test Scene`,
   apoi `Echo Run > Milestone 2 > Add Echo System`).
2. Ia branch-ul `milestone-3-tutorial-level` (sau main după merge) și așteaptă recompilarea.
3. **Echo Run > Milestone 3 > Build Tutorial Level**. Creează și deschide `L01_Tutorial`.
4. Play.

### Configurarea din Inspector (ce face unealta)

**PressurePlate** (pe platforma din dreapta, poziția (7.5, 0, 0.5)):
- `Box Collider`: Is Trigger, Center (0, 0.6, 0), Size (1.8, 1.2, 1.8).
- `Pressure Plate`: Accept Player și Accept Echo bifate, Latch nebifat, Release Delay 0.1,
  Targets = `Bridge` (ActivatableBridge) și `Door` (ActivatableDoor), Plate Top = `Top`,
  Pressed Depth 0.06, Indicator = MeshRenderer de pe `Top`, Idle Material `M_PlateIdle`,
  Pressed Material `M_PlatePressed`.
- Copii: `Base` (solid, 2.2 × 0.1 × 2.2) și `Top` (vizual, fără collider).

**Bridge** (start la (0, 0, 3)):
- Copil `Deck`: Scale (1, 1, 13), `Rigidbody` Is Kinematic; copilul lui `Slab` la (0, -0.2, 0.5),
  Scale (2.4, 0.4, 1), Box Collider.
- Copil `InactivePreview`: cub 2.4 × 0.04 × 13 cu `M_Echo`, fără collider, fără umbre.
- `Activatable Bridge`: Deck = `Deck`, Inactive Preview = `InactivePreview`, Extend Time 0.6,
  Retract Time 0.35, Start Activated nebifat.

**Door** (la (0, 0, 17.5)): stâlpi și buiandrug statici; `Leaf` 6 × 4 × 0.4 cu `Rigidbody`
kinematic; `Activatable Door`: Leaf = `Leaf`, Open Offset (0, 4.2, 0), Open Time 0.8, Close Time 0.5.

**Goal** (la (0, 0, 21)): `Box Collider` Is Trigger, Center (0, 1.5, 0), Size (2.5, 3, 2.5);
`Level Goal`: Level = `LevelController`, Beacon = MeshRenderer de pe `Beacon`, Reached Material `M_GoalReached`.

**GameSystems/LevelController**: Level Id `L01_Tutorial`, Player Input = `Player Input Reader`
de pe Player, Echo Manager = `EchoManager`, Restart Action = `Player/Restart`.

**GameSystems/EchoManager** și **CursorLockController**: la fel ca în M2/M1.

## Checklist de testare (acceptanță Milestone 3)

- [ ] Consola fără erori la recompilare, la rularea uneltei și la Play.
- [ ] Test Runner > EditMode: toate cele 39 de teste trec.
- [ ] La start podul nu există; se vede doar conturul albastru transparent. Ușa e închisă.
- [ ] Golul de 13 m nu poate fi trecut fără pod (încearcă dublă săritură + dash: cazi și revii la start).
- [ ] Sari pe platforma din dreapta: reușești din prima săritură.
- [ ] Stai pe placă: devine verde și coboară puțin, podul se întinde în ~0.6 s, ușa se ridică.
- [ ] Cobori de pe placă: devine portocalie, podul se retrage, ușa coboară.
- [ ] Rezolvarea completă cu Echo (pașii de mai sus) funcționează cap-coadă.
- [ ] Clona ținând placa: podul și ușa rămân deschise cât timp clona stă acolo.
- [ ] Q în timp ce clona ține placa: clona dispare, placa se eliberează, podul se retrage.
- [ ] Clona care doar trece peste placă (fără să rămână) o apasă doar cât e pe ea.
- [ ] La finish: stâlpul devine verde, controalele și Echo se blochează, Consola afișează timpul.
- [ ] R repornește nivelul (și în timpul jocului, nu doar la final).
- [ ] Căzut în gol: revii la start.
