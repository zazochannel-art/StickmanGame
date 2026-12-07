using UnityEngine;
using UnityEngine.EventSystems;

namespace TimberHaven.Player
{
    /// <summary>
    /// Floating joystick: appears where the finger touches and follows the drag.
    /// Put it on a full-screen transparent Image under the HUD.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [Tooltip("How far the knob can move from the centre, in canvas units.")]
        [SerializeField, Min(1f)] private float radius = 110f;
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.08f;
        [SerializeField] private bool hideWhenIdle = true;

        private RectTransform _area;
        private int _pointerId = int.MinValue;

        /// <summary>Stick direction, length 0 to 1.</summary>
        public Vector2 Value { get; private set; }

        private void Awake()
        {
            _area = (RectTransform)transform;
            SetVisible(!hideWhenIdle);
        }

        private void OnDisable() => Release();

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = e.pointerId;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out var local))
            {
                // Background is anchored at the centre of the area.
                var pivotOffset = (_area.pivot - new Vector2(0.5f, 0.5f)) * _area.rect.size;
                background.anchoredPosition = local + pivotOffset;
            }
            handle.anchoredPosition = Vector2.zero;
            SetVisible(true);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, e.position, e.pressEventCamera, out var local))
                return;
            var clamped = Vector2.ClampMagnitude(local, radius);
            handle.anchoredPosition = clamped;
            var v = clamped / radius;
            Value = v.magnitude < deadZone ? Vector2.zero : v;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            Release();
        }

        private void Release()
        {
            _pointerId = int.MinValue;
            Value = Vector2.zero;
            if (handle) handle.anchoredPosition = Vector2.zero;
            SetVisible(!hideWhenIdle);
        }

        private void SetVisible(bool visible)
        {
            if (background) background.gameObject.SetActive(visible);
        }
    }
}
