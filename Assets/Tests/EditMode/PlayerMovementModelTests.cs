using EchoRun.Player;
using NUnit.Framework;
using UnityEngine;

namespace EchoRun.Tests
{
    /// <summary>
    /// Checks the movement rules (jump heights, double jump, coyote time, buffering, dash distance,
    /// cooldowns) against a simple simulated floor. These run in the Unity Test Runner (EditMode)
    /// and do not need a scene. They test PlayerMovementModel, not the CharacterController itself.
    /// </summary>
    public class PlayerMovementModelTests
    {
        private PlayerMovementSettings _settings;

        [SetUp]
        public void SetUp()
        {
            // Default values from PlayerMovementSettings, so the tests track the shipped tuning.
            _settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        // ------------------------------------------------------------------ jump

        [Test]
        public void HeldJump_ReachesConfiguredHeight()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressJump(hold: true);
            float apex = sim.RunUntilApex();
            Assert.That(apex, Is.EqualTo(_settings.jumpHeight).Within(_settings.jumpHeight * 0.03f));
        }

        [Test]
        public void JumpHeight_IsFrameRateIndependent()
        {
            float apex30 = JumpApexAt(30f);
            float apex144 = JumpApexAt(144f);
            Assert.That(apex30, Is.EqualTo(apex144).Within(_settings.jumpHeight * 0.06f));
        }

        private float JumpApexAt(float fps)
        {
            var sim = new Sim(_settings, fps);
            sim.Settle();
            sim.PressJump(hold: true);
            return sim.RunUntilApex();
        }

        [Test]
        public void ReleasingJumpEarly_GivesLowerJump()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressJump(hold: true);
            sim.Run(0.05f);
            sim.ReleaseJump();
            float apex = sim.RunUntilApex();
            Assert.That(apex, Is.LessThan(_settings.jumpHeight * 0.7f));
            Assert.That(apex, Is.GreaterThan(0.1f));
        }

        [Test]
        public void DoubleJump_AtApex_ReachesCombinedHeight()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressJump(hold: true);
            sim.RunUntilApex();
            Assert.That(sim.Model.IsGrounded, Is.False);

            sim.PressJump(hold: true);
            sim.Step();
            Assert.That(sim.LastResult.WasAirJump || sim.Model.AirJumpsUsed == 1, Is.True);
            float apex = sim.RunUntilApex();

            float expected = _settings.jumpHeight + _settings.airJumpHeight;
            Assert.That(apex, Is.EqualTo(expected).Within(expected * 0.04f));
        }

        [Test]
        public void ThirdJumpInAir_IsIgnored()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressJump(hold: true);
            sim.Run(0.1f);
            sim.PressJump(hold: true);
            sim.Step();
            Assert.That(sim.Model.AirJumpsUsed, Is.EqualTo(1));

            sim.Run(0.3f);
            float vBefore = sim.Model.VerticalSpeed;
            sim.PressJump(hold: true);
            sim.Step();
            Assert.That(sim.LastResult.Jumped, Is.False);
            Assert.That(sim.Model.VerticalSpeed, Is.LessThanOrEqualTo(vBefore));
            Assert.That(sim.Model.AirJumpsUsed, Is.EqualTo(1));
        }

        [Test]
        public void AirJumps_ResetOnLanding()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressJump(hold: true);
            sim.Run(0.1f);
            sim.PressJump(hold: true);
            sim.Step();
            sim.RunUntilGrounded();
            sim.Step();
            Assert.That(sim.Model.AirJumpsUsed, Is.EqualTo(0));
        }

        [Test]
        public void CoyoteTime_AllowsGroundJumpJustAfterLeavingLedge()
        {
            var sim = new Sim(_settings, 60f) { LedgeZ = 0.5f };
            sim.Settle();
            sim.Move = Vector3.forward;
            sim.RunUntil(() => !sim.Model.IsGrounded, 3f);
            sim.Run(_settings.coyoteTime * 0.5f);
            sim.PressJump(hold: true);
            sim.Step();
            Assert.That(sim.LastResult.Jumped, Is.True);
            Assert.That(sim.LastResult.WasAirJump, Is.False, "should be a ground (coyote) jump");
            Assert.That(sim.Model.AirJumpsUsed, Is.EqualTo(0), "double jump should still be available");
        }

        [Test]
        public void AfterCoyoteTime_JumpBecomesAirJump()
        {
            var sim = new Sim(_settings, 60f) { LedgeZ = 0.5f };
            sim.Settle();
            sim.Move = Vector3.forward;
            sim.RunUntil(() => !sim.Model.IsGrounded, 3f);
            sim.Run(_settings.coyoteTime + 0.1f);
            sim.PressJump(hold: true);
            sim.Step();
            Assert.That(sim.LastResult.Jumped, Is.True);
            Assert.That(sim.LastResult.WasAirJump, Is.True);
        }

        [Test]
        public void JumpPressedJustBeforeLanding_IsBufferedAndFires()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            // Use up both jumps, then press again while falling, shortly before touching down.
            sim.PressJump(hold: true);
            sim.Run(0.1f);
            sim.PressJump(hold: true);
            sim.Step();
            sim.ReleaseJump();
            sim.RunUntil(() => sim.Model.VerticalSpeed < 0f && sim.Position.y < 0.15f, 5f);
            Assert.That(sim.Model.IsGrounded, Is.False);

            sim.PressJump(hold: true);
            bool jumpedAfterLanding = false;
            for (int i = 0; i < 30 && !jumpedAfterLanding; i++)
            {
                sim.Step();
                jumpedAfterLanding = sim.LastResult.Jumped && !sim.LastResult.WasAirJump;
            }
            Assert.That(jumpedAfterLanding, Is.True);
        }

        [Test]
        public void StaleJumpPress_IsNotExecutedOnLanding()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressJump(hold: true);
            sim.Run(0.1f);
            sim.PressJump(hold: true);
            sim.Step();
            sim.PressJump(hold: false); // pressed with no jumps left, long before landing
            sim.RunUntilGrounded();
            sim.Run(0.2f);
            Assert.That(sim.Model.IsGrounded, Is.True);
            Assert.That(sim.Position.y, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void HittingCeiling_StopsUpwardSpeed()
        {
            var sim = new Sim(_settings, 60f) { CeilingY = 2.4f };
            sim.Settle();
            sim.PressJump(hold: true);
            sim.RunUntil(() => sim.LastHitCeiling, 2f);
            Assert.That(sim.LastHitCeiling, Is.True);
            Assert.That(sim.Model.VerticalSpeed, Is.LessThanOrEqualTo(0f));
        }

        // ------------------------------------------------------------------ run

        [Test]
        public void Running_ReachesRunSpeedInInputDirection()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.Move = new Vector3(1f, 0f, 1f).normalized;
            sim.Run(1f);
            Vector3 v = sim.Model.HorizontalVelocity;
            Assert.That(v.magnitude, Is.EqualTo(_settings.runSpeed).Within(0.01f));
            Assert.That(Vector3.Dot(v.normalized, sim.Move), Is.GreaterThan(0.999f));
        }

        [Test]
        public void ReleasingInput_StopsOnGround()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.Move = Vector3.forward;
            sim.Run(1f);
            sim.Move = Vector3.zero;
            sim.Run(0.5f);
            Assert.That(sim.Model.HorizontalVelocity.magnitude, Is.LessThan(0.001f));
        }

        // ------------------------------------------------------------------ dash

        [TestCase(60f)]
        [TestCase(37f)]
        [TestCase(144f)]
        public void Dash_CoversConfiguredDistance(float fps)
        {
            var sim = new Sim(_settings, fps);
            sim.Settle();
            float startZ = sim.Position.z;
            sim.PressDash();
            sim.Step();
            Assert.That(sim.LastResult.Dashed, Is.True);
            sim.RunUntil(() => !sim.Model.IsDashing, 2f);
            float travelled = sim.Position.z - startZ;
            Assert.That(travelled, Is.EqualTo(_settings.dashDistance).Within(0.02f));
        }

        [Test]
        public void Dash_UsesInputDirection()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.Move = Vector3.right;
            sim.PressDash();
            sim.RunUntil(() => sim.LastResult.Dashed, 0.1f);
            sim.RunUntil(() => !sim.Model.IsDashing, 2f);
            Assert.That(sim.Position.x, Is.GreaterThan(_settings.dashDistance * 0.95f));
        }

        [Test]
        public void SecondDash_IsBlockedByCooldown()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressDash();
            sim.Step();
            sim.RunUntil(() => !sim.Model.IsDashing, 2f);
            Assert.That(sim.Model.DashCooldownRemaining, Is.GreaterThan(0f));

            sim.PressDash();
            sim.Step();
            Assert.That(sim.LastResult.Dashed, Is.False, "dash during cooldown must not start");

            sim.Run(_settings.dashCooldown);
            sim.PressDash();
            sim.Step();
            Assert.That(sim.LastResult.Dashed, Is.True, "dash after cooldown must start");
        }

        [Test]
        public void AirDash_KeepsHeightAndIsLimitedPerAirtime()
        {
            _settings.dashCooldown = 0.05f; // isolate the air-dash limit from the cooldown
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressJump(hold: true);
            sim.RunUntilApex();

            float y = sim.Position.y;
            sim.PressDash();
            sim.Step();
            Assert.That(sim.LastResult.Dashed, Is.True);
            sim.RunUntil(() => !sim.Model.IsDashing, 2f);
            Assert.That(sim.Position.y, Is.EqualTo(y).Within(0.01f), "air dash should not lose height");

            sim.Run(0.1f);
            sim.PressDash();
            sim.Step();
            Assert.That(sim.LastResult.Dashed, Is.False, "only one air dash per airtime");

            sim.RunUntilGrounded();
            sim.Run(0.1f);
            sim.PressDash();
            sim.Step();
            Assert.That(sim.LastResult.Dashed, Is.True, "landing restores dashes");
        }

        [Test]
        public void JumpDuringDash_CancelsDashAndJumps()
        {
            var sim = new Sim(_settings, 60f);
            sim.Settle();
            sim.PressDash();
            sim.Step();
            Assert.That(sim.Model.IsDashing, Is.True);
            sim.PressJump(hold: true);
            sim.Step();
            Assert.That(sim.LastResult.Jumped, Is.True);
            Assert.That(sim.Model.IsDashing, Is.False);
        }

        // ------------------------------------------------------------------ simulation harness

        /// <summary>
        /// Minimal stand-in for the CharacterController: a capsule on a flat floor at y = 0
        /// (optionally ending at <see cref="LedgeZ"/>) with an optional ceiling. Emulates the
        /// Input System buffer the same way PlayerInputReader does (timestamped presses).
        /// </summary>
        private sealed class Sim
        {
            private const float CapsuleHeight = 1.8f;

            public readonly PlayerMovementModel Model;
            public readonly PlayerMovementSettings Settings;
            public Vector3 Position;
            public Vector3 Move;
            public float? LedgeZ;
            public float? CeilingY;
            public MovementStepResult LastResult;
            public bool LastHitCeiling;

            private readonly float _dt;
            private float _time;
            private bool _jumpHeld;
            private float _jumpPressTime = float.NegativeInfinity;
            private float _dashPressTime = float.NegativeInfinity;

            public Sim(PlayerMovementSettings settings, float fps)
            {
                Settings = settings;
                Model = new PlayerMovementModel(settings);
                _dt = 1f / fps;
            }

            public void PressJump(bool hold)
            {
                _jumpPressTime = _time;
                _jumpHeld = hold;
            }

            public void ReleaseJump() => _jumpHeld = false;

            public void PressDash() => _dashPressTime = _time;

            /// <summary>Let the model register the floor before a test begins.</summary>
            public void Settle() => Run(0.1f);

            public void Step()
            {
                var input = new MovementInput
                {
                    Direction = Move.sqrMagnitude > 0f ? Move.normalized : Vector3.zero,
                    Amount = Move.sqrMagnitude > 0f ? 1f : 0f,
                    JumpHeld = _jumpHeld,
                    JumpRequested = _time - _jumpPressTime <= Settings.jumpBufferTime,
                    DashRequested = _time - _dashPressTime <= Settings.dashBufferTime,
                    Facing = Vector3.forward,
                };

                LastResult = Model.Step(input, _dt);
                if (LastResult.ConsumedJump) _jumpPressTime = float.NegativeInfinity;
                if (LastResult.ConsumedDash) _dashPressTime = float.NegativeInfinity;

                Vector3 next = Position + LastResult.Displacement;
                bool overFloor = !LedgeZ.HasValue || next.z < LedgeZ.Value;
                bool grounded = false;
                LastHitCeiling = false;

                if (overFloor && next.y <= 0f && Position.y >= -0.001f)
                {
                    next.y = 0f;
                    grounded = LastResult.Displacement.y <= 0f;
                }
                if (CeilingY.HasValue && next.y + CapsuleHeight > CeilingY.Value)
                {
                    next.y = CeilingY.Value - CapsuleHeight;
                    LastHitCeiling = true;
                }

                Position = next;
                Model.ApplyCollisions(grounded, LastHitCeiling, out _);
                _time += _dt;
            }

            public void Run(float seconds)
            {
                int steps = Mathf.CeilToInt(seconds / _dt - 0.0001f);
                for (int i = 0; i < steps; i++) Step();
            }

            public void RunUntil(System.Func<bool> condition, float maxSeconds)
            {
                int maxSteps = Mathf.CeilToInt(maxSeconds / _dt);
                for (int i = 0; i < maxSteps && !condition(); i++) Step();
            }

            public void RunUntilGrounded() => RunUntil(() => Model.IsGrounded, 10f);

            /// <summary>Steps until vertical speed turns negative; returns the highest Y reached.</summary>
            public float RunUntilApex()
            {
                float maxY = Position.y;
                for (int i = 0; i < 2000; i++)
                {
                    Step();
                    if (Position.y > maxY) maxY = Position.y;
                    if (Model.VerticalSpeed <= 0f) break;
                }
                return maxY;
            }
        }
    }
}
