using NUnit.Framework;
using Sheru.Core;
using Sheru.Wanted;
using UnityEngine;

namespace Sheru.Tests.EditMode
{
    /// <summary>
    /// Unit tests for WantedSystem (section 15 requirement):
    /// heat→stars mapping, crime gains, peaceful-mode suppression, save round-trip.
    /// </summary>
    public class WantedSystemTests
    {
        private GameObject _go;
        private WantedSystem _ws;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            EventBus.Clear();
            SaveRegistry.Clear();
            _go = new GameObject("TestWanted");
            _ws = _go.AddComponent<WantedSystem>(); // Awake registers save slice + crime hooks
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            ServiceLocator.Clear();
            EventBus.Clear();
            SaveRegistry.Clear();
        }

        [Test]
        public void Stars_MapFromHeat()
        {
            // 0..20 → 0/1 star bands: ceil(heat/20).
            _ws.AddHeat(10f);
            Assert.AreEqual(1, _ws.Stars, "10 heat → 1 star");

            _ws.AddHeat(15f); // 25 total
            Assert.AreEqual(2, _ws.Stars, "25 heat → 2 stars");

            _ws.AddHeat(35f); // 60 total
            Assert.AreEqual(3, _ws.Stars, "60 heat → 3 stars");

            _ws.AddHeat(80f); // clamped at 100
            Assert.AreEqual(5, _ws.Stars, "100 heat → 5 stars (section 9 cap)");
        }

        [Test]
        public void PeacefulMode_SuppressesHeat()
        {
            var settings = new TestSettings();
            settings.Data.peacefulMode = true;
            ServiceLocator.Register<ISettingsService>(settings);

            _ws.AddHeat(50f);
            Assert.AreEqual(0, _ws.Stars, "Peaceful Mode must block all heat (section 9)");
        }

        [Test]
        public void ChaosMode_BoostsHeatGain()
        {
            var settings = new TestSettings();
            settings.Data.chaosMode = true;
            ServiceLocator.Register<ISettingsService>(settings);

            _ws.AddHeat(20f); // 20 × 1.5 = 30 → 2 stars
            Assert.AreEqual(2, _ws.Stars, "Chaos Mode multiplies heat by 1.5 (section 9)");
        }

        [Test]
        public void EnemyKillByPlayer_AddsHeat()
        {
            int before = _ws.Stars;
            EventBus.Publish(new EnemyDiedEvent
            { EnemyId = "x", Archetype = "grunt", Position = Vector3.zero, ByPlayer = true });
            Assert.Greater(_ws.Stars, before, "A player kill must raise the wanted level");
        }

        [Test]
        public void EnemyDeathByOther_AddsNoHeat()
        {
            EventBus.Publish(new EnemyDiedEvent
            { EnemyId = "x", Archetype = "grunt", Position = Vector3.zero, ByPlayer = false });
            Assert.AreEqual(0, _ws.Stars, "Non-player kills must not raise heat");
        }

        [Test]
        public void PoliceKill_AddsMoreHeatThanCivilian()
        {
            EventBus.Publish(new EnemyDiedEvent
            { EnemyId = "c", Archetype = "police_officer", Position = Vector3.zero, ByPlayer = true });
            int policeStars = _ws.Stars;

            var fresh = new GameObject("Fresh");
            var ws2 = fresh.AddComponent<WantedSystem>();
            EventBus.Publish(new EnemyDiedEvent
            { EnemyId = "g", Archetype = "grunt", Position = Vector3.zero, ByPlayer = true });
            int gruntStars = ws2.Stars;
            Object.DestroyImmediate(fresh);

            Assert.Greater(policeStars, gruntStars,
                "Section 9: attacking police must be hotter than regular grunts (50 vs 35)");
        }

        [Test]
        public void SaveRoundTrip_WantedLevelPersists()
        {
            _ws.AddHeat(45f); // 3 stars
            int stars = _ws.Stars;
            Assert.Greater(stars, 0);

            var data = new SaveData();
            ((ISaveContributor)_ws).Write(data);
            Assert.AreEqual(stars, data.wantedLevel);

            // Simulate cold boot: fresh heat, then read.
            var fresh = new GameObject("Fresh2");
            var ws2 = fresh.AddComponent<WantedSystem>();
            ((ISaveContributor)ws2).Read(data);
            Assert.AreEqual(stars, ws2.Stars, "Stars must restore from save (section 15)");
            Object.DestroyImmediate(fresh);
        }

        [Test]
        public void Bribe_ReducesHeat()
        {
            _ws.AddHeat(90f); // 5 stars
            Assert.AreEqual(5, _ws.Stars);
            _ws.Bribe(); // −40 → 50 heat → 3 stars
            Assert.AreEqual(3, _ws.Stars, "Bribe must cut heat by ~2 stars (section 9)");
        }

        private class TestSettings : ISettingsService
        {
            public SettingsData Data { get; } = new SettingsData();
            public void Save() { }
            public void ResetToDefaults() { }
            public void ApplyGraphicsPreset(GraphicsPreset preset, bool applyQuality) { }
            public void ApplyFpsAndBattery() { }
        }
    }
}
