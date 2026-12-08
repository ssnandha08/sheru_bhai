using Sheru.Data;
using UnityEngine;

namespace Sheru.Combat
{
    /// <summary>
    /// Runtime enemy factory: builds anime placeholder enemies (capsule + head)
    /// with Health + EnemyAI + NavMeshAgent. Real models drop in later.
    /// Used by missions, gang wars, spawners and the dev tools.
    /// </summary>
    public static class EnemyFactory
    {
        public static GameObject Spawn(string archetypeId, Vector3 position, Quaternion rotation)
        {
            var data = EnemyData.Get(archetypeId);

            var root = new GameObject($"Enemy_{data.id}");
            root.transform.SetPositionAndRotation(position, rotation);

            // Body
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = data.isBoss ? new Vector3(0.9f, 1.3f, 0.7f) : new Vector3(0.6f, 0.9f, 0.45f);

            // Head
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            Object.Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            head.transform.localScale = Vector3.one * 0.42f;

            // Health + AI
            var health = root.AddComponent<Health>();
            health.Configure(data.id, data.maxHealth, player: false, data);

            var ai = root.AddComponent<EnemyAI>();
            ai.Configure(data);

            // Boss health bar hook (world-space bar added by UI in later pass).
            return root;
        }
    }
}
