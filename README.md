# STICKMAN: ECHO RUN

An original third-person 3D stickman platformer for Android: parkour, physics puzzles and the
**Echo Clone** — record up to 5 seconds of your movement and a translucent blue ghost replays it to
hold down pressure plates while you move on.

Unity 6.3 LTS · URP · Input System · Cinemachine 3 · CharacterController · Netcode for GameObjects (later)

## Status

| Milestone | Scope | Status |
|---|---|---|
| 1 | Project architecture, stickman, camera, movement, jump, double jump, dash | In review — see [Docs/Milestone1.md](Docs/Milestone1.md) |
| 2 | EchoRecorder, EchoPlayback, EchoManager | In review — see [Docs/Milestone2.md](Docs/Milestone2.md) |
| 3 | Pressure plates, bridge, complete tutorial level | In review — see [Docs/Milestone3.md](Docs/Milestone3.md) |
| 4 | Menus, touch controls, checkpoints, saving | In review — see [Docs/Milestone4.md](Docs/Milestone4.md) |
| 5 | Online co-op (Netcode, sessions, Relay) | In review — see [Docs/Milestone5.md](Docs/Milestone5.md) |
| 6 | Moving platforms, sound and effects, Android settings and builds | In review — see [Docs/Milestone6.md](Docs/Milestone6.md) |
| + | Levels 2 "Timing" and 3 "Sky Steps" (Echo-only plates, latching plates, moving platform chains) | In review — see [Docs/Levels.md](Docs/Levels.md) |
| + | Art style: floating grass islands, water, rocks, trees, sky (all generated in code) | In review — see [Docs/Graphics.md](Docs/Graphics.md) |

## Repository layout

The repository root is the Unity project root. Unity-generated folders (`Library/`, `Temp/`, `Logs/`,
`UserSettings/`) are ignored.

```
Assets/
  Art/ Animations/ Audio/ Materials/ Prefabs/ Scenes/
  Settings/Input/EchoRunControls.inputactions   Input System actions (Move, Look, Jump, Dash)
  Settings/Player/                              PlayerMovementSettings asset (created by the setup tool)
  Settings/Echo/                                EchoSettings asset (created by the setup tool)
  Settings/Levels/                              LevelCatalog asset (created by the setup tool)
  Settings/Network/                             Network prefab list (created by the setup tool)
  Scripts/                                      EchoRun runtime assembly
    Player/ Echo/ Gameplay/ UI/ Levels/ Multiplayer/ SaveSystem/ Visuals/
  Editor/                                       EchoRun.Editor assembly (setup tools)
  Editor/Levels/                                Level definitions and level builders (one class per level)
  Editor/Multiplayer/                           Online co-op setup tool (needs the Netcode packages)
  Settings/Audio/                               Sound library (created by the setup tool)
  Art/Style/                                    Palette, water pattern, scenery materials (created by the setup tool)
  Tests/EditMode/                               Unit tests (movement, Echo buffer, plates, save system, co-op, platforms, sounds, level distances, generated scenery meshes)
Docs/                                           Milestone reports and setup guides
```

## Getting started

Follow the setup steps in [Docs/Milestone1.md](Docs/Milestone1.md#setup-în-unity).
