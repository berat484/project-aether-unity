using UnityEngine;

namespace ProjectAether.UI.Mobile
{
    /// <summary>
    /// Automatically enables mobile touch controls on Android/iOS and hides them on Windows/Desktop,
    /// with an Inspector override so solo developers can test touch layout inside the Unity Editor.
    /// </summary>
    public class PlatformHudVisibility : MonoBehaviour
    {
        [SerializeField] private bool _forceShowInEditor = true;

        private void Awake()
        {
            bool shouldShow = Application.isMobilePlatform;
#if UNITY_EDITOR
            if (_forceShowInEditor) shouldShow = true;
#endif
            gameObject.SetActive(shouldShow);
        }
    }
}
