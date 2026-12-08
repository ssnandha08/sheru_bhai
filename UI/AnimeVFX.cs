using Sheru.Core;
using Sheru.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Sheru.UI
{
    /// <summary>
    /// Anime screen FX (section 12): speed lines when driving fast, sakura petal
    /// ambience inside Sakura Heights, impact-frame flash on big hits.
    /// All procedural — no VFX assets required (real materials can replace later).
    /// </summary>
    public sealed class AnimeVFX : MonoBehaviour
    {
        public static AnimeVFX Instance { get; private set; }

        private Image[] _speedLines;
        private float _lineAlpha;
        private ParticleSystem _petals;
        private Image _flash;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[AnimeVFX]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AnimeVFX>();
        }

        private void Awake()
        {
            BuildSpeedLines();
            BuildImpactFlash();
            BuildPetals();
            EventBus.Subscribe<AreaAbilityEvent>(OnBigHit);
        }

        private void OnDestroy() => EventBus.Unsubscribe<AreaAbilityEvent>(OnBigHit);

        private void BuildSpeedLines()
        {
            var canvas = GameObject.Find("HUD_Canvas");
            Transform root = canvas != null ? canvas.transform.Find("SafeArea") : null;
            if (root == null) { _speedLines = new Image[0]; return; }

            _speedLines = new Image[10];
            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject($"SpeedLine_{i}", typeof(RectTransform));
                go.transform.SetParent(root, false);
                var rt = (RectTransform)go.transform;
                // Radial placement around screen edges.
                float ang = i * 36f * Mathf.Deg2Rad;
                rt.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 700f;
                rt.sizeDelta = new Vector2(Random.Range(120f, 260f), Random.Range(3f, 7f));
                rt.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
                var img = go.AddComponent<Image>();
                img.color = new Color(1f, 1f, 1f, 0f);
                img.raycastTarget = false;
                go.SetActive(false);
                _speedLines[i] = img;
            }
            // Put lines behind interactive buttons.
            foreach (var l in _speedLines) l.transform.SetSiblingIndex(2);
        }

        private void BuildImpactFlash()
        {
            var canvas = GameObject.Find("HUD_Canvas");
            Transform root = canvas != null ? canvas.transform.Find("SafeArea") : null;
            if (root == null) return;
            var go = new GameObject("ImpactFlash", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _flash = go.AddComponent<Image>();
            _flash.color = new Color(1f, 1f, 1f, 0f);
            _flash.raycastTarget = false;
            go.transform.SetSiblingIndex(0);
        }

        private void BuildPetals()
        {
            var go = new GameObject("SakuraPetals");
            go.transform.SetParent(transform, false);
            _petals = go.AddComponent<ParticleSystem>();

            var main = _petals.main;
            main.startLifetime = 6f;
            main.startSpeed = 1.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(1f, 0.72f, 0.85f, 0.9f);
            main.maxParticles = 90;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _petals.emission;
            emission.rateOverTime = 0f;

            var shape = _petals.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 20f, 50f);

            var gravity = _petals.gravity;
            gravity.gravityModifier = 0.15f;

            var renderer = _petals.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                            ?? Shader.Find("Sprites/Default"));
        }

        private void OnBigHit(AreaAbilityEvent e)
        {
            // Impact frame (section 12): white blink on big abilities, skipped for reduce-motion.
            if (ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.reduceMotion) return;
            if (_flash != null) StartCoroutine(FlashRoutine());
        }

        private System.Collections.IEnumerator FlashRoutine()
        {
            _flash.color = new Color(1f, 1f, 1f, 0.35f);
            yield return null;
            yield return null;
            _flash.color = new Color(1f, 1f, 1f, 0f);
        }

        private void Update()
        {
            UpdateSpeedLines();
            UpdatePetals();
        }

        private void UpdateSpeedLines()
        {
            if (_speedLines == null || _speedLines.Length == 0) return;

            // Speed from whatever the camera follows (vehicle mostly).
            float speed = 0f;
            var focus = FocusTarget.Current;
            if (focus != null)
            {
                var rb = focus.GetComponentInParent<Rigidbody>();
                if (rb != null) speed = rb.velocity.magnitude;
            }

            float target = speed > 18f ? Mathf.Clamp01((speed - 18f) / 25f) * 0.5f : 0f;
            _lineAlpha = Mathf.MoveTowards(_lineAlpha, target, 1.5f * Time.deltaTime);

            bool reduce = ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.reduceMotion;
            float a = reduce ? 0f : _lineAlpha;

            for (int i = 0; i < _speedLines.Length; i++)
            {
                var l = _speedLines[i];
                if (l == null) continue;
                bool on = a > 0.01f;
                if (l.gameObject.activeSelf != on) l.gameObject.SetActive(on);
                if (!on) continue;
                // Flicker per line for anime energy.
                float flicker = Mathf.PerlinNoise(i * 3.7f, Time.time * 6f);
                l.color = new Color(1f, 1f, 1f, a * flicker);
            }
        }

        private void UpdatePetals()
        {
            if (_petals == null || FocusTarget.Current == null) return;

            var district = DistrictMap.GetDistrict(FocusTarget.Current.position);
            bool sakura = district == DistrictId.SakuraHeights;

            var emission = _petals.emission;
            emission.rateOverTime = sakura ? 14f : 0f;

            if (sakura)
            {
                _petals.transform.position = FocusTarget.Current.position + Vector3.up * 8f;
                if (!_petals.isPlaying) _petals.Play();
            }
        }
    }
}
