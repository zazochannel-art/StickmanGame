using System;

namespace EchoRun.Player
{
    /// <summary>
    /// Movement state a stickman's animation needs. Implemented by the live player
    /// (<see cref="PlayerMotor"/>) and by the Echo clone's playback, so both share one animator.
    /// </summary>
    public interface IStickmanMotionSource
    {
        float HorizontalSpeed { get; }
        bool IsGrounded { get; }
        bool IsDashing { get; }
        /// <summary>Speed at which the run cycle reaches full swing.</summary>
        float RunSpeed { get; }
        /// <summary>Raised when a jump starts; true for an air jump (double jump).</summary>
        event Action<bool> Jumped;
    }
}
