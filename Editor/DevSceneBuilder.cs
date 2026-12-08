using Sheru.Core;
using Sheru.Player;
using UnityEditor;
using UnityEngine;

namespace Sheru.EditorTools
{
    /// <summary>
    /// One-click dev scene for testing any step: ground, light, player rig, camera,
    /// GameBootstrap — everything wired. Menu: Sheru → Dev → Build Dev Scene.
    /// </summary>
    public static class DevSceneBuilder
    {
        [MenuItem("Sheru/Dev/Build Dev Scene")]
        public static void Build()
        {
            // Clean slate (only root objects we own).
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name.StartsWith("[Sheru") || root.name == "GameBootstrap" ||
                    root.name == "Player" || root.name == "Ground" || root.name == "DevSun")
                    Object.DestroyImmediate(root);

            // --- Sun ---
            var sunGo = new GameObject("DevSun");
            var light = sunGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.96f, 0.9f);
            sunGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            // --- Ground (200 × 200 with a few obstacles to vault) ---
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(20f, 1f, 20f); // 200 m²
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = new Color(0.25f, 0.35f, 0.2f);
            ground.GetComponent<Renderer>().sharedMaterial = mat;

            for (int i = 0; i < 6; i++)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = $"VaultBox_{i}";
                box.transform.position = new Vector3(4f + i * 3f, 0.5f, 4f + (i % 3) * 2f);
                box.transform.localScale = new Vector3(2f, 1f, 2f); // 1 m tall → vaultable
            }

            // Ramp for stunts
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "Ramp";
            ramp.transform.position = new Vector3(-6f, 0.6f, 6f);
            ramp.transform.rotation = Quaternion.Euler(-18f, 30f, 0f);
            ramp.transform.localScale = new Vector3(4f, 0.3f, 6f);

            // --- GameBootstrap ---
            var bootGo = new GameObject("GameBootstrap");
            bootGo.AddComponent<GameBootstrap>();

            // --- Player rig ---
            var player = new GameObject("Player");
            player.tag = "Player";
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            player.transform.position = new Vector3(0f, 0.2f, 0f);

            player.AddComponent<AvatarSwitcher>();
            player.AddComponent<PlayerController>();
            player.AddComponent<AbilitySystem>();

            // --- Camera ---
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PlayerCamera>();

            Selection.activeGameObject = player;
            if (!Application.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log("[SHERU] Dev scene built. Press Play: HUD + player + camera auto-start in Playing state.");
        }

        [MenuItem("Sheru/Dev/Spawn Training Enemies")]
        public static void SpawnTrainingEnemies()
        {
            var player = GameObject.FindWithTag("Player");
            Vector3 center = player != null ? player.transform.position : Vector3.zero;
            string[] wave = { "grunt", "grunt", "grunt", "brawler", "sniper" };
            for (int i = 0; i < wave.Length; i++)
            {
                Vector3 pos = center + new Vector3(Mathf.Sin(i * 1.26f) * 9f, 1f, Mathf.Cos(i * 1.26f) * 9f);
                Combat.EnemyFactory.Spawn(wave[i], pos, Quaternion.identity);
            }
            Debug.Log("[SHERU] Spawned 5 training enemies.");
        }

        [MenuItem("Sheru/Dev/Spawn Test Vehicles")]
        public static void SpawnTestVehicles()
        {
            var player = GameObject.FindWithTag("Player");
            Vector3 center = player != null ? player.transform.position : Vector3.zero;
            string[] ids = { "car_18", "bike_16", "heli_0", "plane_1", "boat_0", "car_48" };
            for (int i = 0; i < ids.Length; i++)
            {
                Vector3 pos = center + new Vector3(8f + i * 7f, 1.2f, -6f);
                Vehicles.VehicleFactory.Create(ids[i], pos, Quaternion.Euler(0f, 180f, 0f));
            }
            Debug.Log("[SHERU] Spawned 6 test vehicles.");
        }

        [MenuItem("Sheru/Dev/Spawn Mission Givers")]
        public static void SpawnMissionGivers()
        {
            var player = GameObject.FindWithTag("Player");
            Vector3 center = player != null ? player.transform.position : Vector3.zero;
            // Ring of givers around spawn so every mission type is testable immediately.
            string[] ids =
            {
                "mama_rani", "don_kapoor", "chief_rao", "hacker_pinky", "gudda",
                "captain_sky", "sensei_ryu", "madam_mirchi", "dr_khopdi", "babu"
            };
            for (int i = 0; i < ids.Length; i++)
            {
                float ang = i * Mathf.PI * 2f / ids.Length;
                Vector3 pos = center + new Vector3(Mathf.Cos(ang) * 12f, 0f, Mathf.Sin(ang) * 12f);
                Missions.NPCGiver.Spawn(ids[i], pos);
            }
            Debug.Log("[SHERU] Spawned 10 mission givers in a ring.");
        }

        [MenuItem("Sheru/Dev/Switch Avatar")]
        public static void CycleAvatar()
        {
            var player = GameObject.FindWithTag("Player");
            if (player == null) { Debug.LogWarning("[SHERU] No player in scene."); return; }
            var sw = player.GetComponent<Player.AvatarSwitcher>();
            if (sw == null) return;
            var all = Data.AvatarRegistry.All;
            int idx = 0;
            for (int i = 0; i < all.Length; i++) if (all[i].id == sw.CurrentId) idx = (i + 1) % all.Length;
            sw.SwitchTo(all[idx].id);
        }
    }
}
