using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Sheru.Core
{
    /// <summary>Save/load contract (section 15).</summary>
    public interface ISaveService
    {
        int AutosaveSlot { get; }
        bool Save(int slot, SaveData data);
        bool Load(int slot, out SaveData data);
        bool Autosave();
        bool HasData(int slot);
        bool Delete(int slot);
        string GetSlotInfo(int slot); // "12.03.2026 18:44 · Level 7" or ""
        long GetSpentToday();         // section 5 fun stat
    }

    /// <summary>
    /// JSON save system with AES encryption and 3 manual slots + 1 autosave slot (section 15).
    /// Files live in Application.persistentDataPath/saves/slotN.json.
    /// Autosave = slot 9. Migration hook included for future versions.
    /// </summary>
    public sealed class SaveService : ISaveService, IGameService
    {
        public const int FirstSlot = 0;
        public const int SlotCount = 3;      // 3 manual slots
        public const int AutosaveSlotIndex = 9;

        public int AutosaveSlot => AutosaveSlotIndex;

        private readonly ISettingsService _settings;
        private readonly string _saveDir;
        private SaveData _autosaveCache;

        private long _spentToday;
        private long _spentDayStamp;         // yyyyMMdd of last spend

        public SaveService(ISettingsService settings)
        {
            _settings = settings;
            _saveDir = Path.Combine(Application.persistentDataPath, "saves");
        }

        public void Initialize()
        {
            if (!Directory.Exists(_saveDir)) Directory.CreateDirectory(_saveDir);
            _spentDayStamp = long.Parse(DateTime.UtcNow.ToString("yyyyMMdd"));
        }

        // ---------------------------------------------------------- public API

        public bool Save(int slot, SaveData data)
        {
            if (data == null) return false;
            try
            {
                SaveRegistry.WriteAll(data); // gather fresh state from all contributors
                data.savedAtUtcTicks = DateTime.UtcNow.Ticks;
                var envelope = new SaveEnvelope
                {
                    slot = slot,
                    savedAtUtcTicks = data.savedAtUtcTicks,
                    saveVersion = data.saveVersion,
                    encrypted = _settings?.Data?.saveEncryption ?? true
                };

                string json = JsonUtility.ToJson(data, false);
                if (envelope.encrypted) json = Encrypt(json);
                envelope.payloadJson = json;

                string path = PathFor(slot);
                // Atomic write: write temp then move (protects against crash mid-save).
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(envelope, false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);

                GLog.Info($"Saved slot {slot} ({new FileInfo(path).Length} bytes)");
                return true;
            }
            catch (Exception ex)
            {
                GLog.Error($"Save failed slot {slot}: {ex.Message}");
                return false;
            }
        }

        public bool Load(int slot, out SaveData data)
        {
            data = null;
            string path = PathFor(slot);
            if (!File.Exists(path)) return false;
            try
            {
                var envelope = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path));
                if (envelope == null) return false;

                string json = envelope.payloadJson;
                if (envelope.encrypted) json = Decrypt(json);
                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return false;

                data = Migrate(data);
                SaveRegistry.ReadAll(data);  // push state back into all systems
                return true;
            }
            catch (Exception ex)
            {
                GLog.Error($"Load failed slot {slot}: {ex.Message}");
                return false; // corrupted save → caller offers "start new"
            }
        }

        public bool Autosave()
        {
            var data = _autosaveCache ?? new SaveData();
            SaveRegistry.WriteAll(data);   // every system contributes its slice (section 15)
            _autosaveCache = data;
            return Save(AutosaveSlotIndex, data);
        }

        public bool HasData(int slot) => File.Exists(PathFor(slot));

        public bool Delete(int slot)
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }

        public string GetSlotInfo(int slot)
        {
            if (!HasData(slot)) return "";
            try
            {
                var env = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(PathFor(slot)));
                var dt = new DateTime(env.savedAtUtcTicks, DateTimeKind.Utc).ToLocalTime();
                return dt.ToString("dd.MM.yyyy HH:mm");
            }
            catch { return ""; }
        }

        /// <summary>Tracks hidden "spent" counter (section 5). Call from any shop purchase.</summary>
        public void RegisterSpending(long amount)
        {
            if (amount <= 0) return;
            long today = long.Parse(DateTime.UtcNow.ToString("yyyyMMdd"));
            if (_spentDayStamp != today) { _spentDayStamp = today; _spentToday = 0; }
            _spentToday += amount;
            EventBus.Publish(new MoneySpentEvent { Amount = amount, TotalSpent = _spentToday });
        }

        public long GetSpentToday() => _spentToday;

        // ---------------------------------------------------------- internals

        private string PathFor(int slot) => Path.Combine(_saveDir, $"slot{slot}.json");

        /// <summary>Forward-only migration. Add cases when saveVersion increases.</summary>
        private SaveData Migrate(SaveData data)
        {
            if (data.saveVersion < 1)
            {
                // future: data = MigrationV0ToV1(data);
                data.saveVersion = 1;
            }
            // Ensure required collections are non-null after old reads.
            data.missions ??= new List<MissionSaveState>();
            data.ownedVehicleIds ??= new List<string>();
            data.unlockedAvatarIds ??= new List<string> { "sheru" };
            return data;
        }

        // --- AES encryption (device-bound key) ---
        // Key derived from device id + app salt: saves are unreadable if copied
        // off-device (section 15 "JSON plus encryption").
        private byte[] _keyCache;

        private byte[] GetKey()
        {
            if (_keyCache != null) return _keyCache;
            using var sha = SHA256.Create();
            string seed = SystemInfo.deviceUniqueIdentifier + "|sheru-bhai-city-of-chaos|v1";
            _keyCache = sha.ComputeHash(Encoding.UTF8.GetBytes(seed));
            return _keyCache;
        }

        private string Encrypt(string plain)
        {
            using var aes = Aes.Create();
            aes.Key = GetKey();
            aes.GenerateIV();
            using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using var ms = new MemoryStream();
            ms.Write(aes.IV, 0, aes.IV.Length);
            using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
            using (var sw = new StreamWriter(cs, Encoding.UTF8))
            {
                sw.Write(plain);
            }
            return Convert.ToBase64String(ms.ToArray());
        }

        private string Decrypt(string cipherBase64)
        {
            byte[] full = Convert.FromBase64String(cipherBase64);
            using var aes = Aes.Create();
            aes.Key = GetKey();
            byte[] iv = new byte[16];
            Array.Copy(full, 0, iv, 0, 16);
            aes.IV = iv;
            using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using var ms = new MemoryStream(full, 16, full.Length - 16);
            using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using var sr = new StreamReader(cs, Encoding.UTF8);
            return sr.ReadToEnd();
        }
    }

    /// <summary>
    /// Implemented by the system that owns live gameplay state (GameManager/World systems).
    /// Keeps SaveService decoupled from gameplay assemblies (Core must not reference them).
    /// </summary>
    public interface ISaveSystemProvider
    {
        SaveData CollectSaveData();
        void ApplySaveData(SaveData data);
    }
}
