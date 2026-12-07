using UnityEngine;
using UnityEngine.Serialization;

namespace EchoRun.Player
{
    /// <summary>
    /// Placeholder animation for the primitive stickman: swings arm and leg pivots while running,
    /// tucks the legs in the air, spins on a double jump and leans forward during a dash.
    /// It only rotates the visual pivots, never the root, so it cannot affect gameplay or collision.
    /// Replace with an Animator Controller once real clips exist; <see cref="IStickmanMotionSource"/> exposes
    /// the same state (speed, grounded, dashing, events) an Animator would need.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StickmanProceduralAnimator : MonoBehaviour
    {
        [Tooltip("Component that provides the movement state (PlayerMotor or EchoPlayback). If empty, searched in parents.")]
        [FormerlySerializedAs("motor")]
        [SerializeField] private MonoBehaviour motionSource;

        private IStickmanMotionSource _source;

        [Header("Pivots (rotate around local X; +X tips the top forward and swings a hanging limb backwards)")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        [Header("Run cycle")]
        [Tooltip("Strides per metre travelled.")]
        [Min(0f)] [SerializeField] private float stridesPerMetre = 0.65f;
        [Tooltip("Maximum swing of the legs in degrees at full run speed.")]
        [SerializeField] private float legSwing = 45f;
        [Tooltip("Maximum swing of the arms in degrees at full run speed.")]
        [SerializeField] private float armSwing = 40f;

        [Header("Air and dash poses")]
        [SerializeField] private float airLegTuck = 35f;
        [SerializeField] private float airArmRaise = 60f;
        [SerializeField] private float dashLean = 30f;
        [Tooltip("Duration of the flip played on a double jump (seconds).")]
        [Min(0.01f)] [SerializeField] private float airJumpFlipDuration = 0.35f;
        [Tooltip("How quickly poses blend (higher = snappier).")]
        [Min(0f)] [SerializeField] private float poseBlendSpeed = 14f;

        private float _phase;
        private float _flipTime = -1f;
        private Quaternion _bodyRest = Quaternion.identity;
        private Quaternion _leftArmRest = Quaternion.identity, _rightArmRest = Quaternion.identity;
        private Quaternion _leftLegRest = Quaternion.identity, _rightLegRest = Quaternion.identity;
        private float _leftArmAngle, _rightArmAngle, _leftLegAngle, _rightLegAngle, _bodyLean;

        private void Awake()
        {
            _source = motionSource as IStickmanMotionSource;
            if (_source == null)
            {
                _source = GetComponentInParent<IStickmanMotionSource>();
                if (motionSource != null)
                    Debug.LogWarning($"{name}: '{motionSource.GetType().Name}' does not implement {nameof(IStickmanMotionSource)}; using parent search instead.", this);
            }
            if (body != null) _bodyRest = body.localRotation;
            if (leftArm != null) _leftArmRest = leftArm.localRotation;
            if (rightArm != null) _rightArmRest = rightArm.localRotation;
            if (leftLeg != null) _leftLegRest = leftLeg.localRotation;
            if (rightLeg != null) _rightLegRest = rightLeg.localRotation;
        }

        private void OnEnable()
        {
            if (_source != null) _source.Jumped += OnJumped;
        }

        private void OnDisable()
        {
            if (_source != null) _source.Jumped -= OnJumped;
        }

        private void OnJumped(bool isAirJump)
        {
            if (isAirJump) _flipTime = 0f;
        }

        private void LateUpdate()
        {
            if (_source == null) return;

            float dt = Time.deltaTime;
            float speed = _source.HorizontalSpeed;
            float speed01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, _source.RunSpeed));

            float targetLeftLeg, targetRightLeg, targetLeftArm, targetRightArm, targetLean;

            if (_source.IsDashing)
            {
                targetLean = dashLean;
                targetLeftArm = targetRightArm = 70f;   // arms swept back (+X swings a hanging limb backwards)
                targetLeftLeg = 20f;
                targetRightLeg = -25f;
            }
            else if (!_source.IsGrounded)
            {
                targetLean = 0f;
                targetLeftArm = targetRightArm = -airArmRaise;
                targetLeftLeg = -airLegTuck;          // knee forward
                targetRightLeg = -airLegTuck * 0.4f;
            }
            else
            {
                // Advance the cycle by distance travelled so feet roughly match ground speed.
                _phase += speed * stridesPerMetre * dt * Mathf.PI * 2f;
                if (_phase > Mathf.PI * 2f) _phase -= Mathf.PI * 2f;
                float s = Mathf.Sin(_phase);
                targetLeftLeg = s * legSwing * speed01;
                targetRightLeg = -s * legSwing * speed01;
                targetLeftArm = -s * armSwing * speed01;
                targetRightArm = s * armSwing * speed01;
                targetLean = 8f * speed01;
            }

            float k = 1f - Mathf.Exp(-poseBlendSpeed * dt);
            _leftLegAngle = Mathf.Lerp(_leftLegAngle, targetLeftLeg, k);
            _rightLegAngle = Mathf.Lerp(_rightLegAngle, targetRightLeg, k);
            _leftArmAngle = Mathf.Lerp(_leftArmAngle, targetLeftArm, k);
            _rightArmAngle = Mathf.Lerp(_rightArmAngle, targetRightArm, k);
            _bodyLean = Mathf.Lerp(_bodyLean, targetLean, k);

            float flip = 0f;
            if (_flipTime >= 0f)
            {
                _flipTime += dt;
                float t = _flipTime / airJumpFlipDuration;
                if (t >= 1f || _source.IsGrounded) _flipTime = -1f;
                else flip = 360f * Mathf.SmoothStep(0f, 1f, t);
            }

            if (leftLeg != null) leftLeg.localRotation = _leftLegRest * Quaternion.Euler(_leftLegAngle, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = _rightLegRest * Quaternion.Euler(_rightLegAngle, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = _leftArmRest * Quaternion.Euler(_leftArmAngle, 0f, 0f);
            if (rightArm != null) rightArm.localRotation = _rightArmRest * Quaternion.Euler(_rightArmAngle, 0f, 0f);
            if (body != null) body.localRotation = _bodyRest * Quaternion.Euler(_bodyLean + flip, 0f, 0f);
        }
    }
}
