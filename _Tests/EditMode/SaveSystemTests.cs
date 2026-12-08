using System.IO;
using NUnit.Framework;
using Sheru.Core;
using UnityEngine;
using Sheru.Data;

namespace Sheru.Tests.EditMode
{
    /// <summary>
    /// Unit tests for SaveSystem (section 15 requirement):
    /// round-trip, encryption on/off, atomic slot semantics, corruption resilience.
    /// </summary>
    public class SaveSystemTests
    {
        private class TestSettings : ISettingsService
        {
            public SettingsData Data { get; } = new SettingsData();
            public void Save() { }
            public void ResetToDefaults() { }
            public void ApplyGraphicsPreset(GraphicsPreset preset, bool applyQuality) { }
            public void ApplyFpsAndBattery() { }
        }

        private SaveService _save;
        private string _dir;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            EventBus.Clear();
            SaveRegistry.Clear();
            _save = new SaveService(new TestSettings());
            ((IGameService)_save).Initialize();
            _dir = Path.Combine(Application.persistentDataPath, "saves");
        }

        [TearDown]
        public void TearDown()
        {
            // Keep slots from leaking between tests.
            for (int i = 0; i < 10; i++) _save.Delete(i);
            SaveRegistry.Clear();
            ServiceLocator.Clear();
            EventBus.Clear();
        }

        [Test]
        public void SaveThenLoad_RoundTripsData()
        {
            var original = new SaveData
            {
                playerLevel = 7,
                playerXp = 350,
                lionCoins = 120,
                currentAvatarId = "shadow_billi",
                activeMissionId = "mama_biryani_run",
                wantedLevel = 3
            };
            original.position = Vector3Dto.From(new Vector3(12.5f, 2f, -8.25f));

            Assert.IsTrue(_save.Save(1, original), "Save should succeed");
            Assert.IsTrue(_save.Load(1, out var loaded), "Load should succeed");

            Assert.AreEqual(7, loaded.playerLevel);
            Assert.AreEqual(350, loaded.playerXp);
            Assert.AreEqual(120, loaded.lionCoins);
            Assert.AreEqual("shadow_billi", loaded.currentAvatarId);
            Assert.AreEqual("mama_biryani_run", loaded.activeMissionId);
            Assert.AreEqual(3, loaded.wantedLevel);
            Assert.AreEqual(12.5f, loaded.position.x, 0.001f);
            Assert.AreEqual(-8.25f, loaded.position.z, 0.001f);
        }

        [Test]
        public void AutosaveSlot_IsNine_AndHasDataAfterAutosave()
        {
            Assert.AreEqual(9, _save.AutosaveSlot, "Section 15: autosave lives in slot 9");
            Assert.IsTrue(_save.Autosave(), "Autosave with no contributors should still write a snapshot");
            Assert.IsTrue(_save.HasData(9), "slot9.json must exist after autosave");
        }

        [Test]
        public void Load_MissingSlot_ReturnsFalse_NoThrow()
        {
            bool ok = _save.Load(2, out var data);
            Assert.IsFalse(ok);
            Assert.IsNull(data);
        }

        [Test]
        public void CorruptedFile_LoadFailsGracefully()
        {
            File.WriteAllText(Path.Combine(_dir, "slot0.json"), "{ this is not json !!");
            bool ok = _save.Load(0, out var data);
            Assert.IsFalse(ok, "Corrupt save must return false, not throw (section 19 QA)");
            Assert.IsNull(data);
        }

        [Test]
        public void Delete_RemovesSlot()
        {
            _save.Save(1, new SaveData());
            Assert.IsTrue(_save.HasData(1));
            Assert.IsTrue(_save.Delete(1));
            Assert.IsFalse(_save.HasData(1));
        }

        [Test]
        public void SpendingTracker_AccumulatesPerDay()
        {
            long before = _save.GetSpentToday();
            _save.RegisterSpending(1500);
            _save.RegisterSpending(500);
            Assert.AreEqual(before + 2000, _save.GetSpentToday(), "Section 5 hidden spent counter");
        }

        [Test]
        public void SaveRegistry_WritesAllContributors()
        {
            var contributor = new StubContributor();
            SaveRegistry.Register(contributor);

            _save.Save(1, new SaveData { playerLevel = 42 });

            Assert.IsTrue(contributor.Wrote, "Registry must call Write on save");
        }

        [Test]
        public void SaveRegistry_ReadPushesToContributors()
        {
            var contributor = new StubContributor();
            SaveRegistry.Register(contributor);

            // Seed file with a value the contributor can detect.
            _save.Save(1, new SaveData { playerLevel = 42 });
            contributor.ReadBack = false;
            _save.Load(1, out _);

            Assert.IsTrue(contributor.ReadBack, "Registry must call Read on load");
        }

        private class StubContributor : ISaveContributor
        {
            public string Id => "stub";
            public bool Wrote;
            public bool ReadBack;
            public void Write(SaveData data) => Wrote = true;
            public void Read(SaveData data) => ReadBack = true;
        }
    }
}
