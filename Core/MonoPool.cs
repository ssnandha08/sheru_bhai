using System.Collections.Generic;
using UnityEngine;

namespace Sheru.Core
{
    /// <summary>
    /// Generic MonoBehaviour pool (section 2: pool bullets, pedestrians, cars, particles, popups).
    /// No per-frame allocations; pre-warms on creation.
    /// </summary>
    public sealed class MonoPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _free = new Stack<T>(32);
        private readonly HashSet<T> _live = new HashSet<T>();

        public MonoPool(T prefab, int prewarm, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                var item = Object.Instantiate(_prefab, _parent);
                item.gameObject.SetActive(false);
                _free.Push(item);
            }
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T item = _free.Count > 0 ? _free.Pop() : Object.Instantiate(_prefab, _parent);
            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            _live.Add(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null || !_live.Remove(item)) return;
            item.gameObject.SetActive(false);
            _free.Push(item);
        }

        public void ReleaseAll()
        {
            foreach (var item in _live) { if (item != null) item.gameObject.SetActive(false); }
            foreach (var item in _live) if (item != null) _free.Push(item);
            _live.Clear();
        }

        public int LiveCount => _live.Count;
    }
}
