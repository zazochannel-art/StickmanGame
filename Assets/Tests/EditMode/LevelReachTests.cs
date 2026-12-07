using EchoRun.Player;
using NUnit.Framework;
using UnityEngine;

namespace EchoRun.Tests
{
    /// <summary>
    /// Checks the level layouts of levels 2 and 3 against the real movement model (default tuning):
    /// the jumps the puzzles need can be made, and the gaps meant to need a moving platform or a bridge
    /// cannot be crossed by jumping and dashing alone. If the movement tuning changes, these tests say
    /// which level numbers (in Assets/Editor/Levels) must change with it.
    /// </summary>
    public class LevelReachTests
    {
        // Numbers copied from Level02Timing / Level03SkySteps.
        private const float Level2LedgeTop = 1.2f;
        private const float Level2LedgeGap = 1.5f;          // start platform edge x -4 to ledge edge x -5.5
        private const float Level3HighLedgeTop = 2.4f;
        private const float ShortestNoPlatformGap = 14f;    // tutorial bridge and moving platform, level 2 bridge, every level 3 gap
        private const float CapsuleRadius = 0.3f;           // CharacterController radius: you can stand this far past an edge
        private const float MoverGap = 0.5f;                // moving platforms stop this far from the platforms
        private const float Level2DoorDistance = 10.5f;     // from plate A (-5, 20) to the far side of door 2 (0, 29.3)
        private const float DoorCloseTime = 0.5f;
        private const float PlateReleaseDelay = 0.1f;

        private PlayerMovementSettings _settings;

        [SetUp]
        public void SetUp() => _settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        [Test]
        public void SingleJump_ReachesTheLevel2Ledge()
        {
            float reach = BestReach(targetHeight: Level2LedgeTop, allowAirJump: false, allowDash: false);
            Assert.That(reach, Is.GreaterThan(Level2LedgeGap + 0.5f), "The level 2 Echo ledge must be reachable with one jump.");
        }

        [Test]
        public void SingleJump_CannotReachTheLevel3HighLedge()
        {
            float apex = Apex(airJump: false);
            Assert.That(apex, Is.LessThan(Level3HighLedgeTop), "The level 3 high ledge is meant to need a double jump.");
        }

        [Test]
        public void DoubleJump_ReachesTheLevel3HighLedge()
        {
            float apex = Apex(airJump: true);
            Assert.That(apex, Is.GreaterThan(Level3HighLedgeTop + 0.2f));
        }

        [Test]
        public void EverythingTogether_CannotCrossTheGapsThatNeedAMovingPlatform()
        {
            // Take off with the capsule's edge on one ledge and land with its edge on the other.
            float reach = BestReach(targetHeight: 0f, allowAirJump: true, allowDash: true) + 2f * CapsuleRadius;
            Assert.That(reach, Is.LessThan(ShortestNoPlatformGap - 0.5f),
                $"Best jump + double jump + air dash covers {reach:0.00} m; the moving-platform gaps can be skipped.");
        }

        [Test]
        public void StepOntoAMovingPlatform_IsAnEasyJump()
        {
            float reach = BestReach(targetHeight: 0f, allowAirJump: false, allowDash: false);
            Assert.That(reach, Is.GreaterThan(MoverGap * 4f));
        }

        [Test]
        public void Level2_PlayerOnPlateA_CannotGetThroughDoor2Alone()
        {
            // Best case: run (from standing) plus a ground dash, against the door's release + close time.
            float available = PlateReleaseDelay + DoorCloseTime;
            float covered = BestGroundDistance(available);
            Assert.That(covered, Is.LessThan(Level2DoorDistance),
                $"In {available:0.00} s a player covers {covered:0.00} m; standing on plate A and running through door 2 must be impossible.");
        }

        // ------------------------------------------------------------------ simulation

        private const float Dt = 1f / 120f;

        private float Apex(bool airJump)
        {
            var model = Grounded();
            float y = 0f, apex = 0f, t = 0f;
            bool jumped = false, airJumped = false;
            float lastVy = 0f;
            for (int i = 0; i < 600; i++, t += Dt)
            {
                bool request = !jumped || (airJump && !airJumped && jumped && lastVy <= 0.5f && t > 0.05f);
                MovementStepResult r = model.Step(new MovementInput { JumpHeld = true, JumpRequested = request, Facing = Vector3.forward }, Dt);
                if (r.ConsumedJump) { if (jumped) airJumped = true; jumped = true; }
                y += r.Displacement.y;
                lastVy = model.VerticalSpeed;
                bool grounded = y <= 0f && i > 2;
                if (grounded) y = 0f;
                model.ApplyCollisions(grounded, false, out _);
                if (y > apex) apex = y;
                if (grounded) break;
            }
            return apex;
        }

        /// <summary>
        /// Longest horizontal distance from a ledge (left at full run speed, using coyote time) to a landing
        /// <paramref name="targetHeight"/> above it, searching over when to double jump and when to dash.
        /// </summary>
        private float BestReach(float targetHeight, bool allowAirJump, bool allowDash)
        {
            float best = 0f;
            float[] airJumpTimes = allowAirJump ? Range(0f, 1.2f, 0.025f) : new[] { -1f };
            float[] dashTimes = allowDash ? Range(0f, 1.6f, 0.025f) : new[] { -1f };
            foreach (float coyote in new[] { 0f, _settings.coyoteTime * 0.95f })
            foreach (float tj in airJumpTimes)
            foreach (float td in dashTimes)
                best = Mathf.Max(best, Flight(targetHeight, coyote, tj, td));
            return best;
        }

        private float Flight(float targetHeight, float coyoteDelay, float airJumpAt, float dashAt)
        {
            PlayerMovementModel model = Grounded();
            // Get up to full run speed on the ground.
            for (int i = 0; i < 120; i++) Step(model, run: true, jump: false, dash: false, grounded: true);

            float x = 0f, y = 0f, t = -coyoteDelay;
            bool jumped = false, airJumped = false, dashed = false, rising = false;
            float highest = 0f;
            for (int i = 0; i < 900; i++)
            {
                bool jumpNow = (!jumped && t >= 0f) || (airJumpAt >= 0f && !airJumped && t >= airJumpAt && jumped);
                bool dashNow = dashAt >= 0f && !dashed && t >= dashAt;
                MovementStepResult r = model.Step(new MovementInput
                {
                    Direction = Vector3.forward, Amount = 1f, JumpHeld = true,
                    JumpRequested = jumpNow, DashRequested = dashNow, Facing = Vector3.forward,
                }, Dt);
                if (r.ConsumedJump) { if (jumped) airJumped = true; jumped = true; }
                if (r.ConsumedDash) dashed = true;
                x += r.Displacement.z;
                y += r.Displacement.y;
                if (y > highest) highest = y;
                if (y > targetHeight) rising = true;
                model.ApplyCollisions(false, false, out _);
                t += Dt;
                // Lands when coming down through the target height after having been above it.
                if (model.VerticalSpeed <= 0f && y <= targetHeight && (rising || targetHeight <= 0f) && i > 2) return x;
                if (y < targetHeight - 5f) return 0f;
            }
            return 0f;
        }

        private float BestGroundDistance(float seconds)
        {
            float best = 0f;
            foreach (float dashAt in Range(0f, seconds, Dt * 2f))
            {
                PlayerMovementModel model = Grounded();
                float x = 0f, t = 0f;
                bool dashed = false;
                while (t < seconds)
                {
                    bool dashNow = !dashed && t >= dashAt;
                    MovementStepResult r = model.Step(new MovementInput
                    {
                        Direction = Vector3.forward, Amount = 1f, DashRequested = dashNow, Facing = Vector3.forward,
                    }, Dt);
                    if (r.ConsumedDash) dashed = true;
                    x += r.Displacement.z;
                    model.ApplyCollisions(true, false, out _);
                    t += Dt;
                }
                best = Mathf.Max(best, x);
            }
            return best;
        }

        private PlayerMovementModel Grounded()
        {
            var model = new PlayerMovementModel(_settings);
            for (int i = 0; i < 6; i++) Step(model, run: false, jump: false, dash: false, grounded: true);
            return model;
        }

        private static void Step(PlayerMovementModel model, bool run, bool jump, bool dash, bool grounded)
        {
            model.Step(new MovementInput
            {
                Direction = run ? Vector3.forward : Vector3.zero, Amount = run ? 1f : 0f,
                JumpRequested = jump, DashRequested = dash, Facing = Vector3.forward,
            }, Dt);
            model.ApplyCollisions(grounded, false, out _);
        }

        private static float[] Range(float from, float to, float step)
        {
            int n = Mathf.Max(1, Mathf.FloorToInt((to - from) / step) + 1);
            var values = new float[n];
            for (int i = 0; i < n; i++) values[i] = from + i * step;
            return values;
        }
    }
}
