using UnityEngine;

namespace EchoRun.Player
{
    /// <summary>
    /// What the movement code needs from an input source. The keyboard/gamepad reader implements
    /// it now; the on-screen touch controls (Milestone 4) feed the same Input System actions, and a
    /// network-driven source (Milestone 5) can implement it without changing <see cref="PlayerMotor"/>.
    /// </summary>
    public interface IPlayerInput
    {
        /// <summary>Raw movement input, x = right, y = forward, magnitude 0..1.</summary>
        Vector2 Move { get; }

        /// <summary>True while the jump button is held (used for variable jump height).</summary>
        bool JumpHeld { get; }

        /// <summary>
        /// Returns true if jump was pressed within the last <paramref name="bufferTime"/> seconds and
        /// has not been consumed yet. Does not consume it.
        /// </summary>
        bool HasBufferedJump(float bufferTime);

        /// <summary>Marks the pending jump press as used.</summary>
        void ConsumeJump();

        /// <summary>Same as <see cref="HasBufferedJump"/> for the dash button.</summary>
        bool HasBufferedDash(float bufferTime);

        /// <summary>Marks the pending dash press as used.</summary>
        void ConsumeDash();
    }
}
