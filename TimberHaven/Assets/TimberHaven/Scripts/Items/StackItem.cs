using System;
using UnityEngine;

namespace TimberHaven.Items
{
    /// <summary>
    /// A carried good (a log or a stone). Moves along a small arc in its parent's local space,
    /// so it keeps up with a walking player while flying into the backpack.
    /// </summary>
    public sealed class StackItem : MonoBehaviour
    {
        public ResourceType Type { get; private set; }

        private Vector3 _from;
        private Vector3 _to;
        private Quaternion _fromRot;
        private float _duration;
        private float _arc;
        private float _t;
        private bool _flying;
        private Action _onArrive;

        public bool IsFlying => _flying;

        public void Init(ResourceType type)
        {
            Type = type;
            _flying = false;
            _onArrive = null;
        }

        /// <summary>Re-parents to <paramref name="parent"/> and flies to <paramref name="localTarget"/>.</summary>
        public void FlyTo(Transform parent, Vector3 localTarget, float duration, float arcHeight, Action onArrive = null)
        {
            transform.SetParent(parent, true);
            _from = transform.localPosition;
            _fromRot = transform.localRotation;
            _to = localTarget;
            _duration = Mathf.Max(0.01f, duration);
            _arc = arcHeight;
            _t = 0f;
            _onArrive = onArrive;
            _flying = true;
        }

        /// <summary>Places the item at once, with no flight.</summary>
        public void Snap(Transform parent, Vector3 localTarget)
        {
            transform.SetParent(parent, false);
            transform.localPosition = localTarget;
            transform.localRotation = Quaternion.identity;
            _flying = false;
            _onArrive = null;
        }

        /// <summary>Moves the resting target, for example when items below it are taken away.</summary>
        public void Retarget(Vector3 localTarget)
        {
            if (_flying) _to = localTarget;
            else transform.localPosition = localTarget;
        }

        public void Stop()
        {
            _flying = false;
            _onArrive = null;
        }

        private void Update()
        {
            if (!_flying) return;
            _t += Time.deltaTime / _duration;
            float k = Mathf.Clamp01(_t);
            float eased = 1f - (1f - k) * (1f - k);
            var p = Vector3.LerpUnclamped(_from, _to, eased);
            p.y += Mathf.Sin(k * Mathf.PI) * _arc;
            transform.localPosition = p;
            transform.localRotation = Quaternion.Slerp(_fromRot, Quaternion.identity, eased);

            if (k >= 1f)
            {
                _flying = false;
                var done = _onArrive;
                _onArrive = null;
                done?.Invoke();
            }
        }
    }
}
