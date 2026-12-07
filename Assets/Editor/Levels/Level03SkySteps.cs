using EchoRun.Gameplay;
using EchoRun.Levels;
using UnityEngine;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Level 3 "Sky Steps". Teaches: chains of moving platforms, a latching plate, and an Echo plate
    /// that needs a double jump.
    ///
    ///  Section 1: moving platform M1 (z 6 -> 16) to an island (z 18..20), moving platform M2 (z 22 -> 32,
    ///      half a cycle out of step with M1) to platform P1 (z 34..43).
    ///  Section 2: a 14 m gap ahead; its bridge is extended by a LATCHING plate on an island 14 m to the
    ///      side (x 19..23). A sideways moving platform M3 (x 7 -> 17) is the only way there and back.
    ///      Press the plate once: the bridge stays.
    ///  Section 3: door 3 is opened by a BLUE (Echo-only) plate on a 2.4 m ledge (double jump). Behind the
    ///      door, moving platform M4 (z 75 -> 85) crosses the last 14 m gap to the goal.
    ///
    /// Every gap without a platform is at least 14 m: the best jump + double jump + air dash covers about
    /// 12.4 m with the default tuning (LevelReachTests checks this). Moving platforms stop 0.5 m from the
    /// platforms at both ends of their path.
    /// </summary>
    internal static class Level03SkySteps
    {
        public const string Id = "L03_SkySteps";

        private const float MoverTravel = 10f;

        public static Checkpoint[] Build(out Milestone3Setup.TutorialScene t)
        {
            t = Milestone3Setup.BuildLevelBase(Id, new Vector3(0f, 0.05f, -2.5f));
            var kit = new LevelKit(t.Level);
            var forward = new Vector3(0f, 0f, MoverTravel);

            // ---- section 1: two moving platforms in a row
            kit.Platform("StartPlatform", new Vector3(0f, 0f, 0f), new Vector2(8f, 8f), material: kit.M.Start);            // z -4..4
            kit.Mover("MovingPlatform1", new Vector3(0f, 0f, 6f), forward, travelTime: 3f, waitTime: 1.2f);                 // z 4.5..7.5 -> 14.5..17.5
            kit.Platform("Island", new Vector3(0f, 0f, 19f), new Vector2(4f, 2f));                                          // z 18..20
            kit.Mover("MovingPlatform2", new Vector3(0f, 0f, 22f), forward, travelTime: 3f, waitTime: 1.2f, phase: 0.5f);   // z 20.5..23.5 -> 30.5..33.5
            kit.Platform("Platform1", new Vector3(0f, 0f, 38.5f), new Vector2(10f, 9f));                                    // z 34..43, x -5..5
            Checkpoint cp0 = kit.Checkpoint(0, new Vector3(0f, 0f, 36f), 10f);

            // ---- section 2: latching plate on a side island
            ActivatableBridge bridge = kit.Bridge("Bridge2", new Vector3(0f, 0f, 43f), 14f);                                // z 43..57
            kit.Mover("MovingPlatform3", new Vector3(7f, 0f, 38.5f), new Vector3(MoverTravel, 0f, 0f), travelTime: 3f, waitTime: 1.5f); // x 5.5..8.5 -> 15.5..18.5
            kit.Platform("LatchIsland", new Vector3(21f, 0f, 38.5f), new Vector2(4f, 4f));                                  // x 19..23
            kit.Plate("LatchPlate", new Vector3(21f, 0f, 38.5f), echoOnly: false, latch: true, bridge);

            // ---- section 3: Echo-only plate on a high ledge, door, last moving platform
            kit.Platform("Platform2", new Vector3(0f, 0f, 61.5f), new Vector2(10f, 9f));                                    // z 57..66
            Checkpoint cp1 = kit.Checkpoint(1, new Vector3(0f, 0f, 59f), 10f);
            kit.Platform("HighLedge", new Vector3(-3.5f, 0f, 62.5f), new Vector2(3f, 3f), topY: 2.4f, thickness: 2.4f);     // stands on Platform2
            kit.Platform("Corridor3", new Vector3(0f, 0f, 69.5f), new Vector2(4f, 7f));                                     // z 66..73
            ActivatableDoor door3 = kit.DoorWithWalls("Door3", 68.5f);
            PressurePlate blue = kit.Plate("EchoOnlyPlate", new Vector3(-3.5f, 2.4f, 62.5f), echoOnly: true, latch: false, door3);
            Checkpoint cp2 = kit.Checkpoint(2, new Vector3(0f, 0f, 71.5f), 4f);
            kit.Mover("MovingPlatform4", new Vector3(0f, 0f, 75f), forward, travelTime: 3f, waitTime: 1.2f, phase: 0.25f);  // z 73.5..76.5 -> 83.5..86.5

            kit.Platform("GoalPlatform", new Vector3(0f, 0f, 91f), new Vector2(8f, 8f));                                     // z 87..95
            t.Goal = Milestone3Setup.CreateGoal(t.Level, new Vector3(0f, 0f, 92f), t.LevelController, kit.M);
            t.Plate = blue;
            return new[] { cp0, cp1, cp2 };
        }
    }
}
