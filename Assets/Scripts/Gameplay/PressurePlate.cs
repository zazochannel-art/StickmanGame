using System;
using EchoRun.Echo;
using EchoRun.Player;
using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// A trigger volume that is "pressed" while the player and/or the Echo clone stands in it, and
    /// switches its targets (bridges, doors: any <see cref="IActivatable"/>) on and off.
    ///
    /// Unity does not send OnTriggerExit when an object inside a trigger is disabled or destroyed
    /// (e.g. the Echo being deleted), so occupants are re-validated every physics step.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [DisallowMultipleComponent]
    public sealed class PressurePlate : MonoBehaviour
    {
        [Header("Who can press it")]
        [SerializeField] private bool acceptPlayer = true;
        [SerializeField] private bool acceptEcho = true;

        [Header("Behaviour")]
        [Tooltip("If on, the plate stays pressed forever after the first press.")]
        [SerializeField] private bool latch;
        [Tooltip("Seconds the plate must be empty before it releases. Hides one-frame gaps while stepping around on it.")]
        [Min(0f)] [SerializeField] private float releaseDelay = 0.1f;

        [Header("Targets (components implementing IActivatable, e.g. ActivatableBridge, ActivatableDoor)")]
        [SerializeField] private MonoBehaviour[] targets = new MonoBehaviour[0];

        [Header("Visuals (optional)")]
        [Tooltip("Moves down by Pressed Depth while pressed.")]
        [SerializeField] private Transform plateTop;
        [Min(0f)] [SerializeField] private float pressedDepth = 0.06f;
        [SerializeField] private Renderer indicator;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material pressedMaterial;

        /// <summary>Raised when the plate becomes pressed (true) or released (false).</summary>
        public event Action<bool> StateChanged;

        public bool IsPressed { get; private set; }

        /// <summary>
        /// When true the plate ignores what stands on it and only changes through
        /// <see cref="SetPressedExternally"/>. Co-op clients use this: the host decides plate state.
        /// </summary>
        public bool ExternalControl { get; set; }
        public int OccupantCount => _occupants.Count;

        private const int MaxOccupants = 8;
        private readonly PlateOccupancy<Collider> _occupants = new PlateOccupancy<Collider>(MaxOccupants);
        private IActivatable[] _targets = Array.Empty<IActivatable>();
        private float _emptyTime;
        private bool _latchSuspended;
        private Vector3 _plateTopRest;

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            if (!trigger.isTrigger)
            {
                Debug.LogWarning($"{nameof(PressurePlate)} '{name}': the collider on this object must be a trigger. Setting Is Trigger.", this);
                trigger.isTrigger = true;
            }

            int valid = 0;
            var list = new IActivatable[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] is IActivatable a) list[valid++] = a;
                else if (targets[i] != null)
                    Debug.LogWarning($"{nameof(PressurePlate)} '{name}': target '{targets[i].name}' ({targets[i].GetType().Name}) does not implement {nameof(IActivatable)}.", this);
            }
            Array.Resize(ref list, valid);
            _targets = list;
            if (_targets.Length == 0) Debug.LogWarning($"{nameof(PressurePlate)} '{name}' has no targets.", this);

            if (plateTop != null) _plateTopRest = plateTop.localPosition;
            ApplyVisuals();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!Accepts(other)) return;
            if (!_occupants.Add(other) && !_occupants.Contains(other))
                Debug.LogWarning($"{nameof(PressurePlate)} '{name}': more than {MaxOccupants} occupants, ignoring '{other.name}'.", this);
        }

        private void OnTriggerExit(Collider other) => _occupants.Remove(other);

        private void FixedUpdate()
        {
            // Drop occupants that were disabled, deactivated or destroyed while inside (no OnTriggerExit for those).
            for (int i = _occupants.Count - 1; i >= 0; i--)
            {
                Collider c = _occupants.ItemAt(i);
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy || !Accepts(c)) _occupants.RemoveAt(i);
            }
        }

        /// <summary>Sets the state decided elsewhere (the co-op host). Only works with <see cref="ExternalControl"/> on.</summary>
        public void SetPressedExternally(bool pressed)
        {
            if (!ExternalControl || pressed == IsPressed) return;
            SetPressed(pressed);
        }

        /// <summary>
        /// Un-latches the plate (used when a co-op run restarts without a scene reload): it releases as soon as
        /// nothing stands on it, then latches normally again on the next press. Does nothing under
        /// <see cref="ExternalControl"/>.
        /// </summary>
        public void ResetLatch()
        {
            if (ExternalControl || !IsPressed) return;
            _latchSuspended = true;
            _emptyTime = releaseDelay;
            if (!_occupants.IsOccupied) SetPressed(false);
        }

        private void Update()
        {
            if (ExternalControl) return;
            bool occupied = _occupants.IsOccupied;
            if (occupied) _emptyTime = 0f;
            else _emptyTime += Time.deltaTime;

            bool holds = latch && !_latchSuspended;
            bool shouldBePressed = occupied || (IsPressed && (holds || _emptyTime < releaseDelay));
            if (shouldBePressed != IsPressed) SetPressed(shouldBePressed);
            if (!IsPressed) _latchSuspended = false;
        }

        private bool Accepts(Collider other)
        {
            if (acceptEcho && other.GetComponentInParent<EchoPlayback>() != null) return true;
            if (acceptPlayer && other.GetComponentInParent<PlayerMotor>() != null) return true;
            IPlateOccupant occupant = other.GetComponentInParent<IPlateOccupant>();
            if (occupant != null && occupant.CanPressPlates)
                return occupant.IsEchoOccupant ? acceptEcho : acceptPlayer;
            return false;
        }

        private void SetPressed(bool pressed)
        {
            IsPressed = pressed;
            for (int i = 0; i < _targets.Length; i++) _targets[i].SetActivated(pressed);
            ApplyVisuals();
            StateChanged?.Invoke(pressed);
        }

        private void ApplyVisuals()
        {
            if (plateTop != null)
                plateTop.localPosition = _plateTopRest + (IsPressed ? Vector3.down * pressedDepth : Vector3.zero);
            if (indicator != null)
            {
                Material m = IsPressed ? pressedMaterial : idleMaterial;
                if (m != null) indicator.sharedMaterial = m;
            }
        }
    }
}
