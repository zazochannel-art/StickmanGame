using UnityEngine;

namespace TimberHaven.Visuals
{
    /// <summary>
    /// Slowly drifts the water's light pattern. Works on a copy of the material (made once in Awake), so the
    /// material asset is never changed by Play Mode. No allocations per frame.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    [DisallowMultipleComponent]
    public sealed class WaterSurface : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        [Tooltip("Texture scroll speed, in texture repeats per second.")]
        [SerializeField] private Vector2 scrollSpeed = new Vector2(0.004f, 0.007f);

        private Material _material;
        private Vector2 _offset;

        private void Awake()
        {
            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer.sharedMaterial == null)
            {
                Debug.LogWarning($"{nameof(WaterSurface)} '{name}': no material on the MeshRenderer.", this);
                enabled = false;
                return;
            }
            _material = meshRenderer.material; // instance copy
            if (!_material.HasProperty(BaseMapId)) enabled = false;
        }

        private void Update()
        {
            _offset.x = Mathf.Repeat(_offset.x + scrollSpeed.x * Time.deltaTime, 1f);
            _offset.y = Mathf.Repeat(_offset.y + scrollSpeed.y * Time.deltaTime, 1f);
            _material.SetTextureOffset(BaseMapId, _offset);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
