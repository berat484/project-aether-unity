using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectAether.World
{
    /// <summary>
    /// Drives Windhaven Island's smooth anime day/night cycle across Dawn, Day, Sunset, and Night,
    /// rotating the directional sun light and blending sun, ambient, and fog colors with zero per-frame allocations.
    /// Press [N] to step forward by a quarter day (0.25) for instant lighting inspection.
    /// </summary>
    public class DayNightAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Light _sunLight;
        [SerializeField] private float _dayLengthSeconds = 240f;
        [SerializeField] [Range(0f, 1f)] private float _timeOfDay = 0.32f;

        private static readonly Color NightSunColor = new(0.42f, 0.52f, 0.85f, 1f);
        private static readonly Color DawnSunColor = new(1.00f, 0.72f, 0.48f, 1f);
        private static readonly Color DaySunColor = new(1.00f, 0.97f, 0.90f, 1f);
        private static readonly Color SunsetSunColor = new(1.00f, 0.50f, 0.28f, 1f);

        private static readonly Color NightAmbientColor = new(0.14f, 0.18f, 0.32f, 1f);
        private static readonly Color DawnAmbientColor = new(0.48f, 0.40f, 0.46f, 1f);
        private static readonly Color DayAmbientColor = new(0.58f, 0.68f, 0.78f, 1f);
        private static readonly Color SunsetAmbientColor = new(0.52f, 0.32f, 0.34f, 1f);

        private static readonly Color NightFogColor = new(0.07f, 0.10f, 0.21f, 1f);
        private static readonly Color DawnFogColor = new(0.86f, 0.68f, 0.58f, 1f);
        private static readonly Color DayFogColor = new(0.68f, 0.84f, 0.96f, 1f);
        private static readonly Color SunsetFogColor = new(0.90f, 0.54f, 0.42f, 1f);

        private const float NightSunIntensity = 0.18f;
        private const float DawnSunIntensity = 0.85f;
        private const float DaySunIntensity = 1.25f;
        private const float SunsetSunIntensity = 0.90f;

        private const float SunYawDegrees = 35f;
        private const float SunDeclinationDegrees = 18f;

        private void Awake()
        {
            _timeOfDay = Mathf.Repeat(_timeOfDay, 1f);
            RenderSettings.ambientMode = AmbientMode.Flat;
        }

        private void Start()
        {
            ApplyAtmosphere();
        }

        private void Update()
        {
            bool stepPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.nKey.wasPressedThisFrame)
            {
                stepPressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.N))
            {
                stepPressed = true;
            }
#endif
            if (stepPressed)
            {
                _timeOfDay = Mathf.Repeat(_timeOfDay + 0.25f, 1f);
                Debug.Log($"[DayNight] Phase switched to {GetPhaseLabel()} ({_timeOfDay:F2}).");
            }
            else if (_dayLengthSeconds > 0f)
            {
                _timeOfDay = Mathf.Repeat(_timeOfDay + (Time.deltaTime / _dayLengthSeconds), 1f);
            }

            ApplyAtmosphere();
        }

        private void OnValidate()
        {
            _dayLengthSeconds = Mathf.Max(0f, _dayLengthSeconds);
            _timeOfDay = Mathf.Repeat(_timeOfDay, 1f);
        }

        /// <summary>
        /// Returns the current phase name: "Dawn", "Day", "Sunset", or "Night".
        /// Anchors: 0.25 = Dawn, 0.50 = Noon (Day), 0.75 = Sunset, 0.00 / 1.00 = Midnight (Night).
        /// </summary>
        public string GetPhaseLabel()
        {
            float t = Mathf.Repeat(_timeOfDay, 1f);
            if (t >= 0.125f && t < 0.375f) return "Dawn";
            if (t >= 0.375f && t < 0.625f) return "Day";
            if (t >= 0.625f && t < 0.875f) return "Sunset";
            return "Night";
        }

        private void ApplyAtmosphere()
        {
            float t = Mathf.Repeat(_timeOfDay, 1f);

            Color sunColor;
            Color ambientColor;
            Color fogColor;
            float sunIntensity;

            if (t < 0.25f)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t * 4f);
                sunColor = Color.Lerp(NightSunColor, DawnSunColor, blend);
                ambientColor = Color.Lerp(NightAmbientColor, DawnAmbientColor, blend);
                fogColor = Color.Lerp(NightFogColor, DawnFogColor, blend);
                sunIntensity = Mathf.Lerp(NightSunIntensity, DawnSunIntensity, blend);
            }
            else if (t < 0.50f)
            {
                float blend = Mathf.SmoothStep(0f, 1f, (t - 0.25f) * 4f);
                sunColor = Color.Lerp(DawnSunColor, DaySunColor, blend);
                ambientColor = Color.Lerp(DawnAmbientColor, DayAmbientColor, blend);
                fogColor = Color.Lerp(DawnFogColor, DayFogColor, blend);
                sunIntensity = Mathf.Lerp(DawnSunIntensity, DaySunIntensity, blend);
            }
            else if (t < 0.75f)
            {
                float blend = Mathf.SmoothStep(0f, 1f, (t - 0.50f) * 4f);
                sunColor = Color.Lerp(DaySunColor, SunsetSunColor, blend);
                ambientColor = Color.Lerp(DayAmbientColor, SunsetAmbientColor, blend);
                fogColor = Color.Lerp(DayFogColor, SunsetFogColor, blend);
                sunIntensity = Mathf.Lerp(DaySunIntensity, SunsetSunIntensity, blend);
            }
            else
            {
                float blend = Mathf.SmoothStep(0f, 1f, (t - 0.75f) * 4f);
                sunColor = Color.Lerp(SunsetSunColor, NightSunColor, blend);
                ambientColor = Color.Lerp(SunsetAmbientColor, NightAmbientColor, blend);
                fogColor = Color.Lerp(SunsetFogColor, NightFogColor, blend);
                sunIntensity = Mathf.Lerp(SunsetSunIntensity, NightSunIntensity, blend);
            }

            if (_sunLight != null)
            {
                float sunPitch = (t - 0.25f) * 360f;
                _sunLight.transform.rotation = Quaternion.Euler(sunPitch, SunYawDegrees, SunDeclinationDegrees);
                _sunLight.color = sunColor;
                _sunLight.intensity = sunIntensity;
            }

            RenderSettings.ambientLight = ambientColor;
            RenderSettings.fogColor = fogColor;
        }
    }
}
