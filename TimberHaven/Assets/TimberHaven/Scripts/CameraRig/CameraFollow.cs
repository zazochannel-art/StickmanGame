using UnityEngine;

namespace TimberHaven.CameraRig
{
    /// <summary>Keeps a fixed top-down angle and smoothly follows the player.</summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 22f, -13f);
        [SerializeField, Min(0f)] private float smoothTime = 0.15f;
        [Tooltip("Field of view across the screen width, so a tall phone shows as much of the camp sideways as a wide one. 0 = keep the camera's own FOV.")]
        [SerializeField, Range(0f, 90f)] private float horizontalFov = 36f;
        [SerializeField, Range(10f, 90f)] private float maxVerticalFov = 60f;

        private Vector3 _velocity;
        private Camera _camera;
        private float _lastAspect = -1f;

        public void SetTarget(Transform t) => target = t;

        private void Start()
        {
            _camera = GetComponent<Camera>();
            FitFov();
            if (!target) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
        }

        private void FitFov()
        {
            if (_camera == null || horizontalFov <= 0f || Mathf.Approximately(_camera.aspect, _lastAspect)) return;
            _lastAspect = _camera.aspect;
            _camera.fieldOfView = Mathf.Min(maxVerticalFov, Camera.HorizontalToVerticalFieldOfView(horizontalFov, _camera.aspect));
        }

        private void LateUpdate()
        {
            FitFov();
            if (!target) return;
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref _velocity, smoothTime);
        }
    }
}
