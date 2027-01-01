using ProjectAether.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProjectAether.World
{
    /// <summary>
    /// World-space campfire cooking interactable.
    /// When the player stands within <see cref="_interactRadius"/> and presses [F], [C],
    /// or Gamepad North (Y / Triangle), opens the Cooking tab on <see cref="_modal"/>.
    /// </summary>
    public class CampfireCookingStation : MonoBehaviour
    {
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private ArtifactAndCookingModalUI _modal;
        [SerializeField] private float _interactRadius = 3.8f;

        private void Update()
        {
            if (_playerTransform == null || _modal == null) return;
            if (Vector3.Distance(transform.position, _playerTransform.position) > _interactRadius) return;

            bool interactPressed = false;
#if ENABLE_INPUT_SYSTEM
            if ((Keyboard.current != null && (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame)) ||
                (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame))
            {
                interactPressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.C))
            {
                interactPressed = true;
            }
#endif
            if (interactPressed)
            {
                _modal.OpenCookingTab();
            }
        }
    }
}
