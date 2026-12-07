using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// A bridge that extends from its start edge while activated and retracts when deactivated.
    ///
    /// Setup: <see cref="deck"/> is a pivot at the start edge whose local Z axis points across the gap;
    /// its full-length local scale is captured at Awake and its Z scale is animated 0..1 of that.
    /// Put the visible mesh and a BoxCollider on a child of the pivot (offset so it starts at the pivot).
    /// A kinematic Rigidbody on the pivot keeps the moving collider cheap for physics.
    /// <see cref="inactivePreview"/> (optional) is a faint outline shown while the bridge is not fully out,
    /// so players can see where the bridge will appear.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActivatableBridge : MonoBehaviour, IActivatable
    {
        [SerializeField] private Transform deck;
        [SerializeField] private GameObject inactivePreview;
        [Min(0f)] [SerializeField] private float extendTime = 0.6f;
        [Min(0f)] [SerializeField] private float retractTime = 0.35f;
        [SerializeField] private bool startActivated;

        public bool IsActivated { get; private set; }
        /// <summary>0 = retracted, 1 = fully extended.</summary>
        public float Extension => _progress.Value;

        private ActivationProgress _progress;
        private Vector3 _fullScale = Vector3.one;
        private bool _hasDeck;

        private void Awake()
        {
            _hasDeck = deck != null;
            if (!_hasDeck)
            {
                Debug.LogError($"{nameof(ActivatableBridge)} '{name}' has no deck assigned.", this);
                enabled = false;
                return;
            }
            _fullScale = deck.localScale;
            IsActivated = startActivated;
            _progress.Value = startActivated ? 1f : 0f;
            Apply();
        }

        public void SetActivated(bool activated) => IsActivated = activated;

        private void Update()
        {
            if (_progress.Tick(IsActivated, Time.deltaTime, extendTime, retractTime)) Apply();
        }

        private void Apply()
        {
            if (!_hasDeck) return;
            float p = _progress.Value;
            bool visible = p > 0f;
            if (deck.gameObject.activeSelf != visible) deck.gameObject.SetActive(visible);
            // Never scale to exactly 0: a zero-size BoxCollider logs errors.
            if (visible) deck.localScale = new Vector3(_fullScale.x, _fullScale.y, _fullScale.z * Mathf.Max(p, 0.001f));
            if (inactivePreview != null)
            {
                bool showPreview = p < 1f;
                if (inactivePreview.activeSelf != showPreview) inactivePreview.SetActive(showPreview);
            }
        }
    }
}
