using System.Collections.Generic;
using Sheru.Core;
using UnityEngine;

namespace Sheru.World
{
    /// <summary>
    /// Ambient pedestrians (section 3): pooled wanderers with simple routines
    /// (walk → idle → talk), flee from combat/abilities, day/night density,
    /// DeviceTier-scaled counts (section 2).
    /// </summary>
    public sealed class PedestrianSystem : MonoBehaviour
    {
        public static PedestrianSystem Instance { get; private set; }

        private readonly List<Pedestrian> _peds = new List<Pedestrian>(40);

        private int TargetCount =>
            DeviceTierDetector.LastDetected switch
            {
                DeviceTier.Low => 6,
                DeviceTier.Medium => 12,
                DeviceTier.High => 18,
                _ => 24
            };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[PedestrianSystem]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PedestrianSystem>();
        }

        private void Awake()
        {
            EventBus.Subscribe<AreaAbilityEvent>(ScareArea);
            EventBus.Subscribe<MeleeHitEvent>(ScareHit);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<AreaAbilityEvent>(ScareArea);
            EventBus.Unsubscribe<MeleeHitEvent>(ScareHit);
        }

        private void ScareArea(AreaAbilityEvent e)
        {
            for (int i = 0; i < _peds.Count; i++)
                if (_peds[i] != null && (_peds[i].transform.position - e.Position).magnitude < e.Radius)
                    _peds[i].Panic(e.Position);
        }

        private void ScareHit(MeleeHitEvent e)
        {
            if (e.TargetIsPlayer) return;
            for (int i = 0; i < _peds.Count; i++)
                if (_peds[i] != null && (_peds[i].transform.position - e.Position).magnitude < 10f)
                    _peds[i].Panic(e.Position);
        }

        private void Update()
        {
            if (ServiceLocator.TryGet<GameManager>(out var gm) && gm.State != GameState.Playing) return;
            var focus = FocusTarget.Current;
            if (focus == null) return;

            _peds.RemoveAll(p => p == null);
            if (_peds.Count < TargetCount) SpawnPed(focus.position);

            for (int i = _peds.Count - 1; i >= 0; i--)
            {
                if ((_peds[i].transform.position - focus.position).sqrMagnitude > 130f * 130f)
                {
                    Destroy(_peds[i].gameObject);
                    _peds.RemoveAt(i);
                }
            }
        }

        private void SpawnPed(Vector3 near)
        {
            // Sidewalk = just off a road line.
            Vector3 pos;
            if (Random.value < 0.5f)
            {
                float rx = Mathf.Round((near.x + Random.Range(-60f, 60f)) / 50f) * 50f;
                pos = new Vector3(rx + (Random.value < 0.5f ? 6.5f : -6.5f), 0f, near.z + Random.Range(-60f, 60f));
            }
            else
            {
                float rz = Mathf.Round((near.z + Random.Range(-60f, 60f)) / 50f) * 50f;
                pos = new Vector3(near.x + Random.Range(-60f, 60f), 0f, rz + (Random.value < 0.5f ? 6.5f : -6.5f));
            }
            if ((pos - near).magnitude < 18f) return;

            var go = new GameObject("Ped");
            go.transform.position = pos;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.5f, 0.85f, 0.35f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = Color.HSVToRGB(Random.value, 0.4f, 0.9f);
            body.GetComponent<Renderer>().sharedMaterial = mat;

            var ped = go.AddComponent<Pedestrian>();
            ped.Init();
            _peds.Add(ped);
    }
    }

    /// <summary>One pedestrian: wander/idle/talk routines + panic flee.</summary>
    public sealed class Pedestrian : MonoBehaviour
    {
        private enum Mode { Walk, Idle, Talk, Panic }

        private Mode _mode = Mode.Walk;
        private Vector3 _target;
        private float _modeEndsAt;
        private float _speed = 1.4f;

        public void Init()
        {
            PickTarget();
            // Random look (variety).
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        public void Panic(Vector3 threat)
        {
            _mode = Mode.Panic;
            _modeEndsAt = Time.time + 7f;
            Vector3 away = (transform.position - threat).normalized;
            _target = transform.position + away * 25f;
        }

        private void PickTarget()
        {
            _target = transform.position + new Vector3(Random.Range(-18f, 18f), 0f, Random.Range(-18f, 18f));
        }

        private void Update()
        {
            if (Time.time > _modeEndsAt)
            {
                // Routine transitions (section 3 daily routines).
                _mode = Random.value < 0.25f ? Mode.Idle : Random.value < 0.35f ? Mode.Talk : Mode.Walk;
                _modeEndsAt = Time.time + Random.Range(3f, 9f);
                if (_mode == Mode.Walk) PickTarget();
            }

            if (_mode == Mode.Walk || _mode == Mode.Panic)
            {
                float speed = _mode == Mode.Panic ? 5.5f : _speed;
                Vector3 to = _target - transform.position;
                to.y = 0f;
                if (to.magnitude < 0.6f && _mode == Mode.Walk) { _modeEndsAt = 0f; return; }

                transform.position += to.normalized * speed * Time.deltaTime;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(to), 6f * Time.deltaTime);

                // Bob while walking (anime-lite).
                transform.position += Vector3.up * (Mathf.Sin(Time.time * 9f) * 0.03f);
            }
        }
    }
}
