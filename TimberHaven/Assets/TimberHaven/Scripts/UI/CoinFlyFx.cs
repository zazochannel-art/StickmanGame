using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TimberHaven.UI
{
    /// <summary>Little coin icons that fly from a point in the world to the coin counter.</summary>
    public sealed class CoinFlyFx : MonoBehaviour
    {
        [SerializeField] private RectTransform target;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Color coinColor = new Color(1f, 0.82f, 0.2f);
        [SerializeField] private float size = 48f;
        [SerializeField, Min(0.05f)] private float duration = 0.5f;
        [Tooltip("At most one coin per this many seconds, so selling 40 logs doesn't fill the screen.")]
        [SerializeField, Min(0f)] private float minInterval = 0.06f;

        private struct Flight
        {
            public RectTransform rt;
            public Vector2 from;
            public float t;
        }

        private readonly List<Flight> _flights = new List<Flight>();
        private readonly Stack<RectTransform> _free = new Stack<RectTransform>();
        private RectTransform _rect;
        private Camera _cam;
        private float _last;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _cam = Camera.main;
        }

        public void FlyFromWorld(Vector3 world)
        {
            if (!target || !_cam || Time.unscaledTime - _last < minInterval) return;
            _last = Time.unscaledTime;
            Vector3 screen = _cam.WorldToScreenPoint(world);
            if (screen.z < 0f) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, null, out var local)) return;

            var rt = _free.Count > 0 ? _free.Pop() : CreateCoin();
            rt.gameObject.SetActive(true);
            rt.anchoredPosition = local;
            _flights.Add(new Flight { rt = rt, from = local, t = 0f });
        }

        private RectTransform CreateCoin()
        {
            var go = new GameObject("Coin", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.sprite = coinSprite;
            img.color = coinColor;
            img.raycastTarget = false;
            return rt;
        }

        private void Update()
        {
            if (_flights.Count == 0) return;
            Vector2 to = TargetLocal();
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var f = _flights[i];
                f.t += Time.unscaledDeltaTime / duration;
                float k = Mathf.Clamp01(f.t);
                float e = k * k; // speed up toward the counter
                var p = Vector2.Lerp(f.from, to, e);
                p.x += Mathf.Sin(k * Mathf.PI) * 60f;
                f.rt.anchoredPosition = p;
                f.rt.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.7f, k);
                if (k >= 1f)
                {
                    f.rt.gameObject.SetActive(false);
                    _free.Push(f.rt);
                    _flights.RemoveAt(i);
                }
                else _flights[i] = f;
            }
        }

        private Vector2 TargetLocal()
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, target.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, null, out var local);
            return local;
        }
    }
}
