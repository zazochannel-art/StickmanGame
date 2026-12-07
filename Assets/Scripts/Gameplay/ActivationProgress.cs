namespace EchoRun.Gameplay
{
    /// <summary>
    /// 0..1 value that moves towards 1 while a target is activated and back to 0 when it is not,
    /// at separate speeds. Used by bridges and doors to animate extending / opening. Pure C#.
    /// </summary>
    public struct ActivationProgress
    {
        public float Value;

        /// <summary>
        /// Advances the value. <paramref name="activateTime"/> and <paramref name="deactivateTime"/> are
        /// the seconds a full 0→1 or 1→0 transition takes (0 = instant).
        /// Returns true if the value changed.
        /// </summary>
        public bool Tick(bool activated, float deltaTime, float activateTime, float deactivateTime)
        {
            float before = Value;
            if (activated)
                Value = activateTime <= 0f ? 1f : Value + deltaTime / activateTime;
            else
                Value = deactivateTime <= 0f ? 0f : Value - deltaTime / deactivateTime;

            // Snap tiny float leftovers so a transition ends on the frame it should.
            const float epsilon = 1e-4f;
            if (Value < epsilon) Value = 0f;
            else if (Value > 1f - epsilon) Value = 1f;
            return Value != before;
        }

        public bool IsFullyOn => Value >= 1f;
        public bool IsFullyOff => Value <= 0f;
    }
}
