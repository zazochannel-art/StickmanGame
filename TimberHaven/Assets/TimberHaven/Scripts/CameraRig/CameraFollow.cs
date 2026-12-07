using UnityEngine;

namespace TimberHaven.CameraRig
{
    /// <summary>Keeps a fixed top-down angle and smoothly follows the player.</summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 14f, -10f);
        [SerializeField, Min(0f)] private float smoothTime = 0.15f;

        private Vector3 _velocity;

        public void SetTarget(Transform t) => target = t;

        private void Start()
        {
            if (!target) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
        }

        private void LateUpdate()
        {
            if (!target) return;
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref _velocity, smoothTime);
        }
    }
}
