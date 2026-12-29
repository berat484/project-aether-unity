using ProjectAether.Character;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectAether.UI.Mobile
{
    /// <summary>
    /// Multi-touch safe virtual thumbstick feeding directly into CrossPlatformInputReader.
    /// Tracks only its own pointerId so camera dragging and skill taps never interfere.
    /// </summary>
    public class MobileVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Dependencies")]
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private RectTransform _background;
        [SerializeField] private RectTransform _handle;

        [Header("Feel Settings [PLACEHOLDER]")]
        [SerializeField] private float _maxRadius = 90f;
        [SerializeField] private float _deadZone = 0.12f;
        [SerializeField] private bool _floatingOrigin = true;

        private RectTransform _touchZone;
        private Vector2 _defaultBackgroundPos;
        private int _activePointerId = -1;

        private void Awake()
        {
            _touchZone = GetComponent<RectTransform>();
            if (_background != null) _defaultBackgroundPos = _background.anchoredPosition;
        }

        private void OnDisable() => ResetJoystick();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;
            _activePointerId = eventData.pointerId;

            if (_floatingOrigin && _background != null && _touchZone != null)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
                {
                    _background.anchoredPosition = localPoint;
                }
            }

            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            ResetJoystick();
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (_background == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _background, eventData.position, eventData.pressEventCamera, out Vector2 localOffset))
                return;

            Vector2 clamped = Vector2.ClampMagnitude(localOffset, _maxRadius);
            if (_handle != null) _handle.anchoredPosition = clamped;

            Vector2 normalized = _maxRadius > 0f ? clamped / _maxRadius : Vector2.zero;
            if (normalized.magnitude < _deadZone) normalized = Vector2.zero;

            _input?.SetMoveInput(normalized);
        }

        private void ResetJoystick()
        {
            _activePointerId = -1;
            if (_handle != null) _handle.anchoredPosition = Vector2.zero;
            if (_floatingOrigin && _background != null) _background.anchoredPosition = _defaultBackgroundPos;
            _input?.SetMoveInput(Vector2.zero);
        }
    }
}
