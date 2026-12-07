using EchoRun.Gameplay;
using EchoRun.Levels;
using UnityEngine;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Level 2 "Timing". Teaches: plates only the Echo can press, recording a jump, and an Echo that
    /// presses two plates one after the other.
    ///
    /// Top view (z grows upward, y = 0 is floor level):
    ///
    ///                     [Goal platform z 48..56]
    ///                            |  bridge B 14 m (plate B)
    ///                     [corridor z 28..34]
    ///        ====walls====[ DOOR 2 z 29 ]====walls====        (opened by plate A)
    ///     [ wide room z 16..28, x -6..6 :  plate A (-5, 20)   plate B (4.5, 18.5)   CP1 ]
    ///                     [corridor z 4..16, CP0]
    ///        ====walls====[ DOOR 1 z 8  ]====walls====        (opened by the blue plate)
    ///   [ledge, top 1.2 m, BLUE plate] [start z -4..4]
    ///
    /// Section 1: the blue plate accepts only the Echo. Record: jump onto the ledge, stand on the plate, stop.
    /// Section 2: the Echo must stand on A long enough for you to get through door 2, then walk to B and hold
    /// the bridge. A is 10.5 m from the far side of door 2: standing on A yourself, the door has closed before
    /// you get there (0.1 s release delay + 0.5 s close; the best run + dash covers about 7.6 m in that time,
    /// see LevelReachTests). B is 9.6 m from A, so one Echo cannot hold both.
    /// A working recording, starting next to door 2: walk to A (~1.5 s), wait there ~1 s while you (rewound to
    /// the start) go through the opening door, walk to B (~1.6 s) and stop: ~4.1 s of the 5. The Echo keeps
    /// its last pose, so it stays on B and the bridge stays out.
    /// Falling anywhere after CP1 respawns in the wide room, never behind a closed door.
    /// </summary>
    internal static class Level02Timing
    {
        public const string Id = "L02_Timing";

        public static Checkpoint[] Build(out Milestone3Setup.TutorialScene t)
        {
            t = Milestone3Setup.BuildLevelBase(Id, new Vector3(0f, 0.05f, -2.5f));
            var kit = new LevelKit(t.Level);

            // ---- section 1: Echo-only plate on a ledge
            kit.Platform("StartPlatform", new Vector3(0f, 0f, 0f), new Vector2(8f, 8f), material: kit.M.Start);
            kit.Platform("Ledge", new Vector3(-7f, 0f, 0f), new Vector2(3f, 3f), topY: 1.2f, thickness: 2.2f); // 1.5 m gap, 1.2 m up
            kit.Platform("Corridor1", new Vector3(0f, 0f, 10f), new Vector2(4f, 12f));                     // z 4..16
            ActivatableDoor door1 = kit.DoorWithWalls("Door1", 8f);
            PressurePlate blue = kit.Plate("EchoOnlyPlate", new Vector3(-7f, 1.2f, 0f), echoOnly: true, latch: false, door1);
            Checkpoint cp0 = kit.Checkpoint(0, new Vector3(0f, 0f, 13f), 4f);

            // ---- section 2: one Echo, two plates, in order
            kit.Platform("WideRoom", new Vector3(0f, 0f, 22f), new Vector2(12f, 12f));                     // z 16..28
            Checkpoint cp1 = kit.Checkpoint(1, new Vector3(0f, 0f, 17.5f), 12f);
            kit.Platform("Corridor2", new Vector3(0f, 0f, 31f), new Vector2(4f, 6f));                      // z 28..34
            ActivatableDoor door2 = kit.DoorWithWalls("Door2", 29f);
            ActivatableBridge bridge = kit.Bridge("BridgeB", new Vector3(0f, 0f, 34f), 14f);              // z 34..48
            kit.Plate("PlateA_Door", new Vector3(-5f, 0f, 20f), echoOnly: false, latch: false, door2);
            kit.Plate("PlateB_Bridge", new Vector3(4.5f, 0f, 18.5f), echoOnly: false, latch: false, bridge);

            kit.Platform("GoalPlatform", new Vector3(0f, 0f, 52f), new Vector2(8f, 8f));                   // z 48..56
            t.Goal = Milestone3Setup.CreateGoal(t.Level, new Vector3(0f, 0f, 53f), t.LevelController, kit.M);
            t.Plate = blue;
            return new[] { cp0, cp1 };
        }
    }
}
