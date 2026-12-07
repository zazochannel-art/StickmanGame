using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// A door leaf that slides by <see cref="openOffset"/> (local space of the door root) while activated
    /// and slides back when deactivated. Give the leaf a kinematic Rigidbody so its moving collider is cheap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActivatableDoor : MonoBehaviour, IActivatable
    {
        [SerializeField] private Transform leaf;
        [Tooltip("Leaf offset when fully open, relative to its closed local position.")]
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 3f, 0f);
        [Min(0f)] [SerializeField] private float openTime = 0.8f;
        [Min(0f)] [SerializeField] private float closeTime = 0.5f;
        [SerializeField] private bool startOpen;

        public bool IsActivated { get; private set; }
        /// <summary>0 = closed, 1 = open.</summary>
        public float Openness => _progress.Value;

        private ActivationProgress _progress;
        private Vector3 _closedPosition;

        private void Awake()
        {
            if (leaf == null)
            {
                Debug.LogError($"{nameof(ActivatableDoor)} '{name}' has no leaf assigned.", this);
                enabled = false;
                return;
            }
            _closedPosition = leaf.localPosition;
            IsActivated = startOpen;
            _progress.Value = startOpen ? 1f : 0f;
            Apply();
        }

        public void SetActivated(bool activated) => IsActivated = activated;

        private void Update()
        {
            if (_progress.Tick(IsActivated, Time.deltaTime, openTime, closeTime)) Apply();
        }

        private void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, _progress.Value);
            leaf.localPosition = _closedPosition + openOffset * eased;
        }
    }
}
