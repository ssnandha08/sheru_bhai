using System;
using System.Collections.Generic;

namespace Sheru.Core
{
    /// <summary>
    /// Global typed event bus (section 15). All cross-system runtime communication
    /// goes through here so assemblies never reference each other just to raise events.
    /// Publish reuses a per-type buffer: zero GC allocations after warm-up.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> Handlers =
            new Dictionary<Type, List<Delegate>>(64);

        private static readonly Dictionary<Type, List<Delegate>> PublishBuffer =
            new Dictionary<Type, List<Delegate>>(64);

        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            var type = typeof(T);
            if (!Handlers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>(8);
                Handlers[type] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            if (Handlers.TryGetValue(typeof(T), out var list)) list.Remove(handler);
        }

        /// <summary>
        /// Raises event T to all subscribers. Safe to call while a handler
        /// subscribes/unsubscribes (iteration runs over a reused buffer).
        /// </summary>
        public static void Publish<T>(T e)
        {
            var type = typeof(T);
            if (!Handlers.TryGetValue(type, out var list) || list.Count == 0) return;

            if (!PublishBuffer.TryGetValue(type, out var buffer))
            {
                buffer = new List<Delegate>(16);
                PublishBuffer[type] = buffer;
            }

            buffer.Clear();
            for (int i = 0; i < list.Count; i++) buffer.Add(list[i]);

            for (int i = 0; i < buffer.Count; i++)
            {
                if (buffer[i] is Action<T> action) action.Invoke(e);
            }
        }

        /// <summary>Unregisters everything. Call on hard reset / between tests.</summary>
        public static void Clear()
        {
            Handlers.Clear();
            PublishBuffer.Clear();
        }

        /// <summary>Diagnostics: number of live subscriptions for a type.</summary>
        public static int HandlerCount<T>() =>
            Handlers.TryGetValue(typeof(T), out var list) ? list.Count : 0;
    }
}
