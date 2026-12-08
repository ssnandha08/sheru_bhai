using System;
using System.Collections.Generic;

namespace Sheru.Core
{
    /// <summary>
    /// Minimal service locator (dependency-injection-lite, section 15).
    /// Register services once at boot (see GameBootstrap); resolve elsewhere.
    /// Rule: gameplay code may Locate services but must never Register after boot
    /// (except tests, which call Clear() between runs).
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>(32);

        /// <summary>Registers a service instance under its type T.</summary>
        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            Services[typeof(T)] = service;
        }

        /// <summary>Resolves a service. Throws with a clear message if missing.</summary>
        public static T Get<T>() where T : class
        {
            if (Services.TryGetValue(typeof(T), out var s)) return (T)s;
            throw new InvalidOperationException(
                $"[ServiceLocator] Service {typeof(T).Name} is not registered. " +
                "Ensure GameBootstrap ran and registered it.");
        }

        /// <summary>Safe resolve; returns false when the service is absent.</summary>
        public static bool TryGet<T>(out T service) where T : class
        {
            if (Services.TryGetValue(typeof(T), out var s))
            {
                service = (T)s;
                return true;
            }
            service = null;
            return false;
        }

        /// <summary>True when T is registered (used by optional systems like Analytics).</summary>
        public static bool IsRegistered<T>() where T : class => Services.ContainsKey(typeof(T));

        public static void Unregister<T>() where T : class => Services.Remove(typeof(T));

        /// <summary>Clears all registrations. Used on shutdown and between unit tests.</summary>
        public static void Clear() => Services.Clear();
    }
}
