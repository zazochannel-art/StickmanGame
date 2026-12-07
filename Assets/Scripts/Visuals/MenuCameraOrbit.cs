using UnityEngine;

namespace EchoRun.Visuals
{
    /// <summary>Main menu background: the camera circles slowly around a point, always looking at it.</summary>
    [DisallowMultipleComponent]
    public sealed class MenuCameraOrbit : MonoBehaviour
    {
        [SerializeField] private Vector3 pivot = Vector3.zero;
        [Min(0f)] [SerializeField] private float radius = 26f;
        [SerializeField] private float height = 9f;
        [Tooltip("Degrees per second.")]
        [SerializeField] private float speed = 3f;
        [Tooltip("Height of the point the camera looks at, above the pivot.")]
        [SerializeField] private float lookHeight = 1f;

        private float _angle;

        private void OnEnable() => Apply();

        private void Update()
        {
            // Unscaled: the menu can be shown while the game is paused.
            _angle = Mathf.Repeat(_angle + speed * Time.unscaledDeltaTime, 360f);
            Apply();
        }

        private void Apply()
        {
            float rad = _angle * Mathf.Deg2Rad;
            var position = pivot + new Vector3(Mathf.Sin(rad) * radius, height, -Mathf.Cos(rad) * radius);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(pivot + Vector3.up * lookHeight - position));
        }
    }
}
