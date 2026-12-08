using TMPro;
using UnityEngine;

namespace Sheru.UI
{
    /// <summary>Toggleable FPS counter (section 2). Updates twice per second — no per-frame work.</summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        private TextMeshProUGUI _label;
        private float _timer;
        private int _frames;
        private float _fps;

        public void Bind(TextMeshProUGUI label) => _label = label;

        private void Update()
        {
            bool show = Core.ServiceLocator.TryGet<Core.ISettingsService>(out var s) && s.Data.showFpsCounter;
            if (_label != null) _label.enabled = show;
            if (!show) return;

            _frames++;
            _timer += Time.unscaledDeltaTime;
            if (_timer < 0.5f) return;

            _fps = _frames / _timer;
            _frames = 0;
            _timer = 0f;
            _label.text = $"{_fps:0} FPS";
            // Colour: green ≥55, yellow ≥28, red below.
            _label.color = _fps >= 55f ? new Color(0.4f, 1f, 0.5f)
                : _fps >= 28f ? new Color(1f, 0.85f, 0.3f)
                : new Color(1f, 0.35f, 0.3f);
        }
    }
}
