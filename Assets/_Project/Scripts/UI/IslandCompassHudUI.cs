using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    [Serializable]
    public struct IslandPoiMarker
    {
        public string DisplayName;
        public Vector3 WorldPosition;
        public float DiscoveryRadius;
    }

    /// <summary>
    /// Top-center open-world compass & POI indicator for Windhaven Island.
    /// Shows current region, distance to nearest landmark, and supports [T] Fast-Travel
    /// back to the Central Statue of Aether.
    /// </summary>
    public class IslandCompassHudUI : MonoBehaviour
    {
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private Transform _statueTeleportTarget;
        [SerializeField] private Text _compassText;
        [SerializeField] private IslandPoiMarker[] _pointsOfInterest;

        private CharacterController _playerController;

        private void Start()
        {
            if (_playerTransform != null)
                _playerController = _playerTransform.GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (_playerTransform == null) return;

            bool fastTravelPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.tKey.wasPressedThisFrame)
                fastTravelPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.T)) fastTravelPressed = true;
#endif
            if (fastTravelPressed && _statueTeleportTarget != null)
            {
                TeleportToStatue();
            }

            UpdateCompassLabel();
        }

        public void TeleportToStatue()
        {
            if (_playerTransform == null || _statueTeleportTarget == null) return;
            if (_playerController != null) _playerController.enabled = false;
            _playerTransform.position = _statueTeleportTarget.position + new Vector3(0f, 1.2f, -4f);
            if (_playerController != null) _playerController.enabled = true;
            Debug.Log("[Windhaven] Fast-traveled to Central Statue of Aether.");
        }

        private void UpdateCompassLabel()
        {
            if (_compassText == null || _pointsOfInterest == null || _pointsOfInterest.Length == 0) return;

            Vector3 pos = _playerTransform.position;
            string currentRegion = "Windhaven Wilds";
            string nearestName = string.Empty;
            float nearestDist = float.MaxValue;

            for (int i = 0; i < _pointsOfInterest.Length; i++)
            {
                var poi = _pointsOfInterest[i];
                float dist = Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(poi.WorldPosition.x, 0f, poi.WorldPosition.z));
                if (dist <= poi.DiscoveryRadius)
                {
                    currentRegion = poi.DisplayName;
                }
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestName = poi.DisplayName;
                }
            }

            _compassText.text = $"{currentRegion}  |  Nearest: {nearestName} ({nearestDist:F0}m)  |  [T] Statue Fast-Travel";
        }
    }
}
