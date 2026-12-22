using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine.TextCore;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.ManagerGame
{
    // English or Thai. Every TextMeshPro text gets this as its preprocessor, so code keeps setting English and only what
    // is drawn changes: Resources/Lang/th.txt maps English to Thai ("English => Thai", {0} {1} match any text in between).
    // A string not found whole is tried line by line, then between rich-text tags; anything still unknown stays English.
    public class Lang : ITextPreprocessor
    {
        private const string Key = "lang";
        private static readonly Lang Instance = new Lang();
        private static Dictionary<string, string> exact;
        private static List<(Regex English, string Thai)> patterns;
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();
        public static readonly HashSet<string> Missing = new HashSet<string>(); // what Thai had no line for, to fill in

        public static bool Thai { get; private set; }

        public static void Set(bool thai)
        {
            Thai = thai;
            PlayerPrefs.SetString(Key, thai ? "th" : "en");
            PlayerPrefs.Save();
            Cache.Clear();
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                Attach(text);
                text.ForceMeshUpdate(true, true);
            }
        }

        // Thai vowels and tone marks stack (เริ่ม): TMP places them only with the mark features on.
        public static void Attach(TMP_Text text)
        {
            text.textPreprocessor = Instance;
            if (text.fontFeatures.Contains(OTL_FeatureTag.mkmk)) return;
            text.fontFeatures = new List<OTL_FeatureTag>(text.fontFeatures) { OTL_FeatureTag.mark, OTL_FeatureTag.mkmk };
        }

        // For code that needs the shown length (the cutscene types its lines out letter by letter).
        public static string T(string english) => Instance.PreprocessText(english);

        public string PreprocessText(string text)
        {
            if (!Thai || string.IsNullOrEmpty(text)) return text;
            if (Cache.TryGetValue(text, out string done)) return done;
            Load();
            string thai = Whole(text);
            if (thai == null && text.Contains('\n')) thai = string.Join("\n", text.Split('\n').Select(Line));
            if (thai == null) thai = Line(text);
            if (Cache.Count > 4000) Cache.Clear();
            return Cache[text] = thai;
        }

        private static string Line(string line) => Whole(line) ?? Runs(line);

        // Text between tags, each piece on its own, keeping the spaces around it.
        private static string Runs(string line)
        {
            var result = new StringBuilder();
            foreach (string part in Regex.Split(line, "(<[^>]*>)"))
            {
                string bare = part.Trim();
                if (part.StartsWith("<") || bare.Length == 0 || !bare.Any(char.IsLetter)) { result.Append(part); continue; }
                string thai = Whole(bare);
                if (thai == null) Missing.Add(bare);
                result.Append(part.Substring(0, part.IndexOf(bare[0]))).Append(thai ?? bare).Append(part.Substring(part.IndexOf(bare[0]) + bare.Length));
            }
            return result.ToString();
        }

        private static string Whole(string text)
        {
            if (exact.TryGetValue(text, out string thai)) return thai;
            foreach ((Regex english, string pattern) in patterns)
            {
                Match m = english.Match(text);
                if (!m.Success) continue;
                string result = pattern;
                for (int i = 1; i < m.Groups.Count; i++) result = result.Replace("{" + (i - 1) + "}", Line(m.Groups[i].Value));
                return result;
            }
            return null;
        }

        private static void Load()
        {
            if (exact != null) return;
            exact = new Dictionary<string, string>();
            patterns = new List<(Regex, string)>();
            TextAsset file = Resources.Load<TextAsset>("Lang/th");
            if (file == null) return;
            foreach (string raw in file.text.Split('\n'))
            {
                string row = raw.TrimEnd('\r');
                int arrow = row.IndexOf(" => ");
                if (row.StartsWith("#") || arrow < 0) continue;
                string english = row.Substring(0, arrow).Replace("\\n", "\n"), thai = row.Substring(arrow + 4).Replace("\\n", "\n");
                if (!english.Contains("{0}")) { exact[english] = thai; continue; }
                string regex = "^" + Regex.Replace(Regex.Escape(english), @"\\\{\d\}|\{\d\}", "([^<>]+?)") + "$";
                patterns.Add((new Regex(regex), thai));
            }
            patterns = patterns.OrderByDescending(p => p.Item1.ToString().Replace("([^<>]+?)", "").Length).ToList(); // most fixed words first
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            Thai = PlayerPrefs.GetString(Key, "en") == "th";
            AddThaiFont();
            SceneManager.sceneLoaded += (_, _) => AttachAll();
            GameObject watcher = new GameObject("Lang");
            Object.DontDestroyOnLoad(watcher);
            watcher.hideFlags = HideFlags.HideInHierarchy;
            watcher.AddComponent<Watcher>();
        }

        private static void AttachAll()
        {
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
                if (text.textPreprocessor == null) { Attach(text); if (Thai) text.ForceMeshUpdate(true, true); }
        }

        // The game's font has no Thai letters: borrow the computer's own Thai font as a fallback (nothing is shipped).
        private static void AddThaiFont()
        {
            string[] installed = Font.GetOSInstalledFontNames();
            foreach (string family in new[] { "Leelawadee UI", "Leelawadee", "Tahoma", "Thonburi", "Noto Sans Thai", "Sarabun", "Garuda", "Loma" })
            {
                if (!installed.Any(n => n.StartsWith(family))) continue;
                TMP_FontAsset thai = TMP_FontAsset.CreateFontAsset(family, "Regular");
                if (thai == null) continue;
                TMP_Settings.fallbackFontAssets ??= new List<TMP_FontAsset>();
                TMP_Settings.fallbackFontAssets.Add(thai);
                return;
            }
            Debug.LogWarning("No Thai font found on this computer: Thai text will show as boxes");
        }

        // Texts made after a scene loads (prefabs, pop-ups) get the preprocessor too.
        private class Watcher : MonoBehaviour
        {
            private float next;

            private void LateUpdate()
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.2f;
                AttachAll();
            }
        }
    }
}
