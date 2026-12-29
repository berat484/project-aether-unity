using UnityEngine;

namespace ProjectAether.UI
{
    /// <summary>
    /// Keeps world-space canvases (enemy health bars, floating damage) facing the active camera.
    /// </summary>
    public class BillboardToCamera : MonoBehaviour
    {
        private Camera _mainCamera;

        private void LateUpdate()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;
            transform.forward = _mainCamera.transform.forward;
        }
    }
}
