using Sheru.Core;
using TMPro;
using UnityEngine;

namespace Sheru.Combat
{
    /// <summary>
    /// Anime impact FX (section 12): hit-stop, screen shake, comic text popups
    /// ("POW!", "BOOM!", "K.O.!"). Zero assets: popups are runtime TMP objects.
    /// </summary>
    public static class HitFx
    {
        private static TMP_FontAsset _font;
        private static Material _fontMaterial;

        /// <summary>Brief global slow (hit-stop). Uses unscaled restore so pause-safe.</summary>
        public static void HitStop(float seconds)
        {
            if (ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.reduceMotion) return;
            var driver = HitStopDriver.Instance;
            if (driver != null) driver.Play(seconds);
        }

        public static void Shake(float amount) =>
            EventBus.Publish(new CameraShakeEvent { Amount = amount });

        /// <summary>Spawns a rising, fading comic popup at a world position.</summary>
        public static void ComicPopup(Vector3 position, string text, float scale = 1f, Color? color = null)
        {
            if (ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.childSafeMode)
            {
                // Child-safe: keep popups but always cheerful yellow (section 19).
                color = new Color(1f, 0.9f, 0.3f);
            }

            var go = new GameObject("Popup");
            go.transform.position = position + Random.insideUnitSphere * 0.15f;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 6f * scale;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color ?? new Color(1f, 0.95f, 0.4f);
            tmp.sortingOrder = 50;

            var driver = go.AddComponent<PopupDriver>();
            driver.StartAnim(go.transform);
        }

        /// <summary>Staggered hit-stop player (one per scene).</summary>
        private sealed class HitStopDriver : MonoBehaviour
        {
            public static HitStopDriver Instance
            {
                get
                {
                    if (_i == null)
                    {
                        var go = new GameObject("[HitStop]");
                        DontDestroyOnLoad(go);
                        _i = go.AddComponent<HitStopDriver>();
                    }
                    return _i;
                }
            }
            private static HitStopDriver _i;

            private float _until;

            public void Play(float seconds)
            {
                Time.timeScale = 0.03f;
                _until = Time.unscaledTime + seconds;
            }

            private void Update()
            {
                if (Time.timeScale < 1f && Time.unscaledTime >= _until)
                    Time.timeScale = 1f;
            }
        }

        private sealed class PopupDriver : MonoBehaviour
        {
            private float _t;
            private Vector3 _start;
            private TextMeshPro _tmp;

            public void StartAnim(Transform t)
            {
                _start = t.position;
                _tmp = GetComponent<TextMeshPro>();
                transform.LookAt(Camera.main != null ? Camera.main.transform : transform);
                transform.Rotate(0f, 180f, 0f); // face camera correctly for TMP
            }

            private void Update()
            {
                _t += Time.deltaTime;
                transform.position = _start + Vector3.up * (_t * 1.2f);
                if (_tmp != null)
                {
                    var c = _tmp.color;
                    c.a = Mathf.Clamp01(1f - _t / 0.9f);
                    _tmp.color = c;
                    transform.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Min(_t * 8f, Mathf.PI)) * 0.25f);
                }
                transform.rotation = Camera.main != null
                    ? Quaternion.LookRotation(transform.position - Camera.main.transform.position)
                    : transform.rotation;
                if (_t > 0.95f) Destroy(gameObject);
            }
        }
    }
}
