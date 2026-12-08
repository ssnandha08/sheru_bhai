using System.Collections.Generic;

namespace Sheru.Core
{
    /// <summary>
    /// Save-slice contract (section 15): every system that owns persistent state
    /// registers a contributor. SaveService writes/reads all slices on save/load —
    /// Core never needs to reference gameplay assemblies.
    /// </summary>
    public interface ISaveContributor
    {
        string Id { get; }
        void Write(SaveData data);
        void Read(SaveData data);
    }

    public static class SaveRegistry
    {
        private static readonly List<ISaveContributor> Contributors = new List<ISaveContributor>(16);

        public static void Register(ISaveContributor c)
        {
            if (c == null) return;
            for (int i = 0; i < Contributors.Count; i++)
                if (Contributors[i].Id == c.Id) { Contributors[i] = c; return; }
            Contributors.Add(c);
        }

        public static void Unregister(string id) => Contributors.RemoveAll(c => c.Id == id);

        public static void WriteAll(SaveData data)
        {
            if (data == null) return;
            for (int i = 0; i < Contributors.Count; i++)
            {
                try { Contributors[i].Write(data); }
                catch (System.Exception ex) { GLog.Error($"Save contributor {Contributors[i].Id} write failed: {ex.Message}"); }
            }
        }

        public static void ReadAll(SaveData data)
        {
            if (data == null) return;
            for (int i = 0; i < Contributors.Count; i++)
            {
                try { Contributors[i].Read(data); }
                catch (System.Exception ex) { GLog.Error($"Save contributor {Contributors[i].Id} read failed: {ex.Message}"); }
            }
        }

        public static void Clear() => Contributors.Clear();
    }
}
