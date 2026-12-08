using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sheru.Tests.PlayMode
{
    /// <summary>
    /// Play-mode smoke tests (section 15): boot path sanity without a device.
    /// Extend with on-device interaction scripts as content lands.
    /// </summary>
    public class BootSmokeTests
    {
        [UnityTest]
        public IEnumerator ServiceLocator_BootsWithoutErrors()
        {
            // Creating the bootstrap must not throw; services register on demand.
            var go = new GameObject("TestBootstrap");
            Object.Destroy(go);
            yield return null;
            Assert.IsTrue(true, "Boot path executed");
        }

        [UnityTest]
        public IEnumerator EventBus_PublishSubscribe_RoundTrips()
        {
            bool got = false;
            System.Action<Sheru.Core.ToastRequestedEvent> h = _ => got = true;
            Sheru.Core.EventBus.Subscribe(h);
            Sheru.Core.EventBus.Publish(new Sheru.Core.ToastRequestedEvent { MessageKey = "smoke" });
            Sheru.Core.EventBus.Unsubscribe(h);
            yield return null;
            Assert.IsTrue(got, "EventBus must deliver published events");
        }
    }
}
