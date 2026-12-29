using ProjectAether.Core.Events;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Event-driven stamina gauge that hides automatically when full (Genshin-style).
    /// Zero Update() polling; listens directly to the shared FloatVariable ScriptableObject.
    /// </summary>
    public class StaminaBarUI : MonoBehaviour
    {
        [SerializeField] private FloatVariable _staminaVariable;
        [SerializeField] private Image _fillImage;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Color _normalColor = new(0.98f, 0.84f, 0.24f, 1f);
        [SerializeField] private Color _lowColor = new(0.95f, 0.30f, 0.24f, 1f);

        private void OnEnable()
        {
            if (_staminaVariable == null) return;
            _staminaVariable.OnValueChanged += Refresh;
            Refresh(_staminaVariable.Value, _staminaVariable.MaxValue);
        }

        private void OnDisable()
        {
            if (_staminaVariable != null)
                _staminaVariable.OnValueChanged -= Refresh;
        }

        private void Refresh(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_fillImage != null)
            {
                _fillImage.fillAmount = ratio;
                _fillImage.color = ratio < 0.25f ? _lowColor : _normalColor;
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = ratio >= 0.995f ? 0f : 1f;
            }
        }
    }
}
