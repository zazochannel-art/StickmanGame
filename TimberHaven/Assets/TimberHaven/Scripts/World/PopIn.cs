using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>Grows an object from nothing to its size with a small overshoot. Used when an area is bought.</summary>
    public sealed class PopIn : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.45f;

        private Vector3 _target;
        private float _t = -1f;

        public void Play(float delay = 0f)
        {
            if (_t < 0f) _target = transform.localScale;
            _t = -delay / duration;
            transform.localScale = Vector3.zero;
        }

        private void Update()
        {
            if (_t < 0f && transform.localScale != Vector3.zero) return;
            _t += Time.deltaTime / duration;
            if (_t < 0f) return;
            float k = Mathf.Clamp01(_t);
            // Ease-out-back: passes 1 then settles.
            const float s = 1.7f;
            float e = 1f + (s + 1f) * Mathf.Pow(k - 1f, 3f) + s * Mathf.Pow(k - 1f, 2f);
            transform.localScale = _target * e;
            if (k >= 1f)
            {
                transform.localScale = _target;
                _t = -1f;
                enabled = false;
            }
        }
    }
}
