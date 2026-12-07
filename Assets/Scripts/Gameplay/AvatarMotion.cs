using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Estimates horizontal speed of a remotely driven object from how far it moved, so the
    /// stickman animator can animate other players without sending animation data
    /// (animation is derived locally from replicated movement). Smoothed to hide network jitter.
    /// Pure logic, unit-tested.
    /// </summary>
    public struct AvatarMotion
    {
        private Vector3 _lastPosition;
        private bool _hasLast;
        public float Speed;

        public void Reset(Vector3 position)
        {
            _lastPosition = position;
            _hasLast = true;
            Speed = 0f;
        }

        public void Update(Vector3 position, float deltaTime, float smoothing = 12f)
        {
            if (!_hasLast || deltaTime <= 0f)
            {
                Reset(position);
                return;
            }
            Vector3 delta = position - _lastPosition;
            delta.y = 0f;
            _lastPosition = position;
            float instant = delta.magnitude / deltaTime;
            // Teleports (respawn) would show as a huge speed for one frame; ignore those.
            if (instant > 40f) instant = 0f;
            Speed = Mathf.Lerp(Speed, instant, 1f - Mathf.Exp(-smoothing * deltaTime));
        }
    }
}
