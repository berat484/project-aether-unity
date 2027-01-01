using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProjectAether.UI
{
    /// <summary>
    /// Top-left interactive minimap and expandable world map with POI fast-travel.
    /// Tracks player world position and yaw every frame; toggles expanded map with [M].
    /// </summary>
    public class InteractiveMinimapUI : MonoBehaviour
    {
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private RectTransform _playerArrow;
        [SerializeField] private GameObject _expandedMapPanel;
        [SerializeField] private Text _coordsText;
        [SerializeField] private Vector2 _worldHalfExtents = new(220f, 220f);
        [SerializeField] private Vector2 _minimapHalfSize = new(82f, 82f);
        [SerializeField] private Vector3[] _fastTravelPositions = new Vector3[5];
        [SerializeField] private string[] _fastTravelNames = new string[5];

        private int _lastCoordX = int.MinValue;
        private int _lastCoordZ = int.MinValue;

        private void Update()
        {
            bool togglePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
                togglePressed = true;
#else
            if (Input.GetKeyDown(KeyCode.M))
                togglePressed = true;
#endif
            if (togglePressed)
                ToggleExpandedMap();

            if (_playerTransform == null) return;
            UpdatePlayerMarker();
        }

        public void ToggleExpandedMap()
        {
            if (_expandedMapPanel == null) return;
            _expandedMapPanel.SetActive(!_expandedMapPanel.activeSelf);
        }

        public void TeleportToPoi(int index)
        {
            if (_playerTransform == null || _fastTravelPositions == null) return;
            if (index < 0 || index >= _fastTravelPositions.Length) return;

            var controller = _playerTransform.GetComponent<CharacterController>();
            bool reenableController = controller != null && controller.enabled;
            if (reenableController) controller.enabled = false;

            _playerTransform.position = _fastTravelPositions[index];

            if (reenableController) controller.enabled = true;

            if (_expandedMapPanel != null)
                _expandedMapPanel.SetActive(false);

            UpdatePlayerMarker();

            string poiName = (_fastTravelNames != null && index < _fastTravelNames.Length && !string.IsNullOrEmpty(_fastTravelNames[index]))
                ? _fastTravelNames[index]
                : $"POI {index}";
            Debug.Log($"[Windhaven] Fast-traveled to {poiName}.");
        }

        private void UpdatePlayerMarker()
        {
            Vector3 pos = _playerTransform.position;

            if (_playerArrow != null)
            {
                float normX = _worldHalfExtents.x > 0.001f ? pos.x / _worldHalfExtents.x : 0f;
                float normZ = _worldHalfExtents.y > 0.001f ? pos.z / _worldHalfExtents.y : 0f;

                float mapX = Mathf.Clamp(normX * _minimapHalfSize.x, -_minimapHalfSize.x, _minimapHalfSize.x);
                float mapY = Mathf.Clamp(normZ * _minimapHalfSize.y, -_minimapHalfSize.y, _minimapHalfSize.y);

                _playerArrow.anchoredPosition = new Vector2(mapX, mapY);
                _playerArrow.localEulerAngles = new Vector3(0f, 0f, -_playerTransform.eulerAngles.y);
            }

            if (_coordsText != null)
            {
                int roundedX = Mathf.RoundToInt(pos.x);
                int roundedZ = Mathf.RoundToInt(pos.z);
                if (roundedX != _lastCoordX || roundedZ != _lastCoordZ)
                {
                    _lastCoordX = roundedX;
                    _lastCoordZ = roundedZ;
                    _coordsText.text = $"({roundedX}, {roundedZ})";
                }
            }
        }
    }
}
