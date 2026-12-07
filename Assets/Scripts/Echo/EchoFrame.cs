using System;
using UnityEngine;

namespace EchoRun.Echo
{
    /// <summary>State flags stored with each recorded sample.</summary>
    [Flags]
    public enum EchoFrameFlags : byte
    {
        None = 0,
        Grounded = 1 << 0,
        Dashing = 1 << 1,
        /// <summary>A ground jump started since the previous sample.</summary>
        Jumped = 1 << 2,
        /// <summary>An air jump (double jump) started since the previous sample.</summary>
        AirJumped = 1 << 3,
    }

    /// <summary>One recorded sample of the player's movement. Plain struct: stored in a preallocated array.</summary>
    [Serializable]
    public struct EchoFrame
    {
        /// <summary>Seconds since the recording started.</summary>
        public float Time;
        public Vector3 Position;
        public Quaternion Rotation;
        /// <summary>Horizontal speed, used to drive the Echo's run animation.</summary>
        public float HorizontalSpeed;
        public EchoFrameFlags Flags;

        public bool Has(EchoFrameFlags flag) => (Flags & flag) != 0;
    }
}
