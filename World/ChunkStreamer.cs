using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.World
{
    /// <summary>
    /// Streams the world in 250 m × 250 m chunks around the player (sections 2, 3):
    /// never loads the whole city. Chunks are generated on demand (procedural filler)
    /// and can be swapped for Addressables-authored chunks later without API changes.
    /// Unloads aggressively beyond radius to hold the 1.5 GB RAM ceiling (section 2).
    /// </summary>
    public sealed class ChunkStreamer : MonoBehaviour
    {
        public static ChunkStreamer Instance { get; private set; }

        private readonly Dictionary<Vector2Int, GameObject> _loaded = new Dictionary<Vector2Int, GameObject>(64);
        private Vector2Int _lastCenter = new Vector2Int(int.MinValue, int.MinValue);

        private float ChunkSize => GameConfig.Instance.chunkSizeMeters;
        private int Radius => GameConfig.Instance.chunkLoadRadius;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[ChunkStreamer]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ChunkStreamer>();
        }

        private void Update()
        {
            // Only stream during gameplay.
            if (ServiceLocator.TryGet<GameManager>(out var gm) && gm.State != GameState.Playing) return;

            var focus = FocusTarget.Current;
            if (focus == null) return;

            Vector2Int center = WorldToChunk(focus.position);
            if (center == _lastCenter) return;
            _lastCenter = center;

            // Load missing chunks in radius.
            for (int x = -Radius; x <= Radius; x++)
            for (int z = -Radius; z <= Radius; z++)
            {
                var id = new Vector2Int(center.x + x, center.y + z);
                if (_loaded.ContainsKey(id)) continue;
                // Diamond/circle cull: skip far corners (saves ~30 % chunks).
                if (x * x + z * z > Radius * Radius + 1) continue;
                LoadChunk(id);
            }

            // Unload far chunks.
            var toUnload = ListPool<Vector2Int>.Get();
            foreach (var kv in _loaded)
            {
                int dx = kv.Key.x - center.x, dz = kv.Key.y - center.y;
                if (dx * dx + dz * dz > (Radius + 1) * (Radius + 1)) toUnload.Add(kv.Key);
            }
            foreach (var id in toUnload) UnloadChunk(id);
            ListPool<Vector2Int>.Release(toUnload);
        }

        public Vector2Int WorldToChunk(Vector3 pos) => new Vector2Int(
            Mathf.FloorToInt(pos.x / ChunkSize),
            Mathf.FloorToInt(pos.z / ChunkSize));

        public Vector3 ChunkCenter(Vector2Int id) => new Vector3(
            (id.x + 0.5f) * ChunkSize, 0f, (id.y + 0.5f) * ChunkSize);

        private void LoadChunk(Vector2Int id)
        {
            var chunk = ProceduralChunkBuilder.Build(id, ChunkSize);
            chunk.name = $"Chunk_{id.x}_{id.y}";
            chunk.transform.SetParent(transform, false);
            _loaded[id] = chunk;
            EventBus.Publish(new ChunkLoadStateChangedEvent { ChunkId = id.ToString(), Loaded = true });
        }

        private void UnloadChunk(Vector2Int id)
        {
            if (_loaded.TryGetValue(id, out var go))
            {
                if (go != null) Destroy(go);
                _loaded.Remove(id);
                EventBus.Publish(new ChunkLoadStateChangedEvent { ChunkId = id.ToString(), Loaded = false });
            }
        }

        public int LoadedCount => _loaded.Count;
    }

    /// <summary>Tiny non-allocating list pool for streaming loops (section 15).</summary>
    public static class ListPool<T>
    {
        private static readonly Stack<List<T>> Pool = new Stack<List<T>>(4);
        public static List<T> Get() => Pool.Count > 0 ? Pool.Pop() : new List<T>(64);
        public static void Release(List<T> list) { list.Clear(); Pool.Push(list); }
    }
}
