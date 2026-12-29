using ProjectAether.Character;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectAether.UI.Mobile
{
    /// <summary>
    /// Right-screen transparent touch pad for rotating ThirdPersonOrbitCamera on mobile.
    /// Accumulates per-frame drag deltas for its tracked pointerId and clears every Update
    /// so the camera stops immediately when the player holds their thumb still.
    /// </summary>
    public class MobileTouchLookPanel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private float _touchSensitivity = 0.08f;
        [SerializeField] private bool _invertY = false;

        private int _activePointerId = -1;
        private Vector2 _accumulatedDelta;

        private void OnDisable()
        {
            _activePointerId = -1;
            _accumulatedDelta = Vector2.zero;
            _input?.SetLookInput(Vector2.zero);
        }

        private void Update()
        {
            if (_input == null) return;

            if (_activePointerId != -1)
            {
                Vector2 scaled = _accumulatedDelta * _touchSensitivity;
                if (_invertY) scaled.y = -scaled.y;
                _input.SetLookInput(scaled);
            }
            else if (_accumulatedDelta.sqrMagnitude > 0f)
            {
                _input.SetLookInput(Vector2.zero);
            }

            _accumulatedDelta = Vector2.zero;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;
            _activePointerId = eventData.pointerId;
            _accumulatedDelta = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _accumulatedDelta += eventData.delta;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = -1;
            _accumulatedDelta = Vector2.zero;
            _input?.SetLookInput(Vector2.zero);
        }
    }
}
