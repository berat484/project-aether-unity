using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProjectAether.UI
{
    /// <summary>
    /// Lightweight diagnostic overlay for Playtest & real Android/Windows performance profiling.
    /// Toggle with F3 (desktop) or 3-finger tap (mobile). Zero allocations during idle update.
    /// </summary>
    public class PerformanceOverlayHUD : MonoBehaviour
    {
        [SerializeField] private bool _visibleOnStart = false;
        [SerializeField] private float _refreshSeconds = 0.35f;

        private bool _visible;
        private int _frames;
        private float _elapsed;
        private float _fps;
        private float _frameMs;
        private float _monoMb;
        private float _allocMb;
        private string _sceneName = "";
        private string _cachedLine = "";
        private GUIStyle _style;
        private GUIStyle _bgStyle;

        private void Awake()
        {
            _visible = _visibleOnStart;
            _sceneName = SceneManager.GetActiveScene().name;
        }

        private void Update()
        {
            bool toggle = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) toggle = true;
            if (Touchscreen.current != null && Touchscreen.current.touches.Count >= 3 &&
                Touchscreen.current.touches[2].press.wasPressedThisFrame) toggle = true;
#endif
            if (toggle) _visible = !_visible;
            if (!_visible) return;

            _frames++;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _refreshSeconds)
            {
                _fps = _frames / _elapsed;
                _frameMs = (_elapsed / Mathf.Max(1, _frames)) * 1000f;
                _monoMb = Profiler.GetMonoUsedSizeLong() / (1024f * 1024f);
                _allocMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                _frames = 0;
                _elapsed = 0f;

                string tier = _fps >= 55f ? "OK" : (_fps >= 30f ? "MID" : "LOW");
                _cachedLine = $"[{_sceneName}] {tier}  FPS: {_fps:0.0} ({_frameMs:0.0} ms)  |  Mem: {_allocMb:0} MB (Mono: {_monoMb:0} MB)  |  F3/3-Tap";
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Max(14, Screen.height / 48),
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };
                _bgStyle = new GUIStyle(GUI.skin.box);
            }

            _style.normal.textColor = _fps >= 55f
                ? new Color(0.45f, 1f, 0.55f)
                : (_fps >= 30f ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.35f, 0.35f));

            float w = Mathf.Min(Screen.width - 20f, 760f);
            float h = _style.fontSize + 14f;
            var rect = new Rect(10f, Screen.height - h - 10f, w, h);
            GUI.Box(rect, GUIContent.none, _bgStyle);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 5f, rect.width - 16f, rect.height - 8f), _cachedLine, _style);
        }
    }
}
