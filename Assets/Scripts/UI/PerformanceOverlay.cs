using TMPro;
using UnityEngine;

namespace EchoRun.UI
{
    /// <summary>
    /// Small FPS / frame-time readout for testing on phones. Shown only in Development builds
    /// (and in the Editor if enabled), so release builds never show it. Updates twice a second
    /// with TMP SetText (no string allocations).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PerformanceOverlay : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private bool showInEditor = true;
        [SerializeField, Min(0.1f)] private float sampleWindow = 0.5f;

        private int _frames;
        private float _elapsed;
        private float _worst;

        private void Awake()
        {
            bool show = Application.isEditor ? showInEditor : Debug.isDebugBuild;
            if (label == null || !show)
            {
                if (label != null) label.gameObject.SetActive(false);
                enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _frames++;
            _elapsed += dt;
            if (dt > _worst) _worst = dt;
            if (_elapsed < sampleWindow) return;

            float fps = _frames / _elapsed;
            // Average and worst frame in the window: the worst frame shows stutters the average hides.
            label.SetText("{0:0} FPS  avg {1:1} ms  max {2:1} ms", fps, 1000f * _elapsed / _frames, 1000f * _worst);
            _frames = 0;
            _elapsed = 0f;
            _worst = 0f;
        }
    }
}
