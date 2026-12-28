using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Script.ManagerGame
{
    // The game's progress: one file per save slot in Application.persistentDataPath, under PlayerPrefs' own method names
    // so the scripts that save read as before. Settings (volume, keys, language) stay in PlayerPrefs: they belong to
    // the machine, not to a save. Online keeps a copy of a slot's file in the database for a signed-in player.
    public static class SaveData
    {
        public const int Slots = 3;
        private const string SlotKey = "save.slot";
        public const string SavedAtKey = "saved.at"; // Unix seconds of the last write: which copy is newer, here or online

        public static event Action<int> Saved; // a slot's file was written

        [Serializable]
        private class Content
        {
            public bool noOld; // slot 1: stop reading the save made before slots existed
            public List<string> keys = new List<string>();
            public List<string> values = new List<string>();
        }

        // One slot's values. Peek gives another slot's for the list of saves.
        public class Store
        {
            private readonly Dictionary<string, string> values = new Dictionary<string, string>();
            private readonly int slot;
            // Saves from before slots existed are in PlayerPrefs and belong to slot 1: read there for what the file lacks,
            // and keep it. shortcut: only what is read gets into the file; a value never read again stays behind.
            private bool old;
            public bool Dirty { get; private set; }

            public Store(int slot)
            {
                this.slot = slot;
                old = slot == 1;
                string path = PathOf(slot);
                if (!File.Exists(path)) return;
                try
                {
                    Fill(File.ReadAllText(path));
                }
                catch (Exception problem)
                {
                    Debug.LogWarning("Save " + slot + " could not be read, kept as " + path + ".bad: " + problem.Message);
                    File.Copy(path, path + ".bad", true);
                }
            }

            private void Fill(string json)
            {
                Content content = JsonUtility.FromJson<Content>(json);
                if (content == null || content.keys.Count != content.values.Count) throw new InvalidDataException("not a save");
                values.Clear();
                for (int i = 0; i < content.keys.Count; i++) values[content.keys[i]] = content.values[i];
                if (content.noOld) old = false;
            }

            private bool InOld(string key) => old && PlayerPrefs.HasKey(key);

            public bool HasKey(string key) => values.ContainsKey(key) || InOld(key);

            public int GetInt(string key, int fallback = 0)
            {
                if (values.TryGetValue(key, out string text)) return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : fallback;
                if (!InOld(key)) return fallback;
                SetInt(key, PlayerPrefs.GetInt(key));
                return PlayerPrefs.GetInt(key);
            }

            public float GetFloat(string key, float fallback = 0f)
            {
                if (values.TryGetValue(key, out string text)) return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) ? number : fallback;
                if (!InOld(key)) return fallback;
                SetFloat(key, PlayerPrefs.GetFloat(key));
                return PlayerPrefs.GetFloat(key);
            }

            public string GetString(string key, string fallback = "")
            {
                if (values.TryGetValue(key, out string text)) return text;
                if (!InOld(key)) return fallback;
                SetString(key, PlayerPrefs.GetString(key));
                return PlayerPrefs.GetString(key);
            }

            public void SetInt(string key, int value) => SetString(key, value.ToString(CultureInfo.InvariantCulture));
            public void SetFloat(string key, float value) => SetString(key, value.ToString("R", CultureInfo.InvariantCulture));

            public void SetString(string key, string value)
            {
                if (values.TryGetValue(key, out string had) && had == value) return;
                values[key] = value;
                Dirty = true;
            }

            public void DeleteKey(string key)
            {
                Dirty |= values.Remove(key);
                if (InOld(key)) PlayerPrefs.DeleteKey(key);
            }

            public void Clear()
            {
                values.Clear();
                old = false;
                Dirty = true;
            }

            public string ToJson()
            {
                Content content = new Content { noOld = !old };
                foreach (KeyValuePair<string, string> pair in values)
                {
                    content.keys.Add(pair.Key);
                    content.values.Add(pair.Value);
                }
                return JsonUtility.ToJson(content);
            }

            // Replaces everything with a copy from the database. Throws on text that is not a save.
            public void FromJson(string json)
            {
                Fill(json);
                old = false; // the copy is the whole save
                Dirty = true;
            }

            // stamp: a save made here, now. Not for a copy from the database, which keeps its own time and is not sent back.
            public void Write(bool stamp = true)
            {
                if (!Dirty) return;
                if (stamp) SetString(SavedAtKey, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
                // Through a second file: a crash in the middle of writing must not leave half a save.
                string path = PathOf(slot), fresh = path + ".new";
                try
                {
                    File.WriteAllText(fresh, ToJson());
                    if (File.Exists(path)) File.Replace(fresh, path, null);
                    else File.Move(fresh, path);
                }
                catch (IOException problem)
                {
                    // Another program holds the file for a moment (a virus scanner, a backup). The game goes on:
                    // everything stays in memory, still Dirty, and is written at the next save.
                    Debug.LogWarning("Save: " + problem.Message);
                    return;
                }
                Dirty = false;
                if (stamp) Saved?.Invoke(slot);
            }
        }

        private static string PathOf(int slot) => Path.Combine(Application.persistentDataPath, "save" + slot + ".json");

        private static Store current;
        private static Store Current => current ??= new Store(Slot);

        public static int Slot => Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 1), 1, Slots);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            current = null;
            Application.quitting -= Save; // as PlayerPrefs does: what was set without a Save is written on the way out
            Application.quitting += Save;
        }

        public static void Use(int slot)
        {
            Save();
            PlayerPrefs.SetInt(SlotKey, Mathf.Clamp(slot, 1, Slots));
            PlayerPrefs.Save();
            current = null;
        }

        public static Store Peek(int slot) => slot == Slot ? Current : new Store(slot);

        public static void Erase(int slot)
        {
            Store store = Peek(slot);
            store.Clear();
            store.Write();
        }

        // A copy from the database takes the slot's place. Throws on text that is not a save.
        // What was here stays beside the file as .bak.
        public static void Import(int slot, string json, long savedAt)
        {
            Store store = Peek(slot);
            store.FromJson(json);
            store.SetString(SavedAtKey, savedAt.ToString(CultureInfo.InvariantCulture)); // the same on both sides from here on
            if (File.Exists(PathOf(slot))) File.Copy(PathOf(slot), PathOf(slot) + ".bak", true);
            store.Write(false);
        }

        public static bool HasKey(string key) => Current.HasKey(key);
        public static int GetInt(string key, int fallback = 0) => Current.GetInt(key, fallback);
        public static float GetFloat(string key, float fallback = 0f) => Current.GetFloat(key, fallback);
        public static string GetString(string key, string fallback = "") => Current.GetString(key, fallback);
        public static void SetInt(string key, int value) => Current.SetInt(key, value);
        public static void SetFloat(string key, float value) => Current.SetFloat(key, value);
        public static void SetString(string key, string value) => Current.SetString(key, value);
        public static void DeleteKey(string key) => Current.DeleteKey(key);
        public static void Save() => current?.Write();
    }
}
