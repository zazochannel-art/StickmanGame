using EchoRun.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EchoRun.UI
{
    /// <summary>
    /// Invisible screen region (usually the right half) that turns finger drags into camera
    /// rotation. Follows only the first finger that touched it, so a second finger pressing Jump
    /// does not move the camera. Needs a Graphic with Raycast Target on (a transparent Image).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private TouchCameraLook cameraLook;

        private const int NoPointer = int.MinValue;
        private int _pointerId = NoPointer;

        private void Awake()
        {
            if (cameraLook == null) cameraLook = FindFirstObjectByType<TouchCameraLook>();
            if (cameraLook == null) Debug.LogWarning($"{nameof(TouchLookArea)} '{name}': no {nameof(TouchCameraLook)} in the scene.", this);
        }

        private void OnDisable() => _pointerId = NoPointer;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId == NoPointer) _pointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId || cameraLook == null) return;
            cameraLook.AddDragDelta(eventData.delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) _pointerId = NoPointer;
        }
    }
}
