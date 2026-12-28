using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Script.World;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace Script.ManagerGame
{
    // The online database: a Firebase project, spoken to over plain HTTPS (no SDK to install). It holds
    //   saves/<player>/slot<n>     a copy of a save slot, for playing on from another machine
    //   scores/<board>/<player>    best times: the world, and each boss of Boss Fight
    //   balance                    prices and enemy numbers, changed there without a new build
    // Which project is in Resources/Online.txt; FIREBASE_SETUP.md says how to make one. All of it is optional:
    // with nothing set up, no network or no account the game plays as before.
    public class Online : MonoBehaviour
    {
        private const string RefreshKey = "online.refresh", UidKey = "online.uid", NameKey = "online.name";
        private const string BalanceKey = "online.balance", SyncKey = "online.sync.";
        // Firebase signs in by email; players pick a name, and this turns it into an address no mail is ever sent to.
        private const string Mail = "@devilsdeal.example.com";

        [Serializable] private class SignRequest { public string email, password; public bool returnSecureToken = true; }
        // The sign-in answer (camelCase) and the token refresh answer (snake_case) in one.
        [Serializable] private class SignReply { public string idToken, refreshToken, localId, expiresIn, id_token, refresh_token, expires_in; }
        [Serializable] private class CloudSave { public long at; public string data; }
        [Serializable] public class Score { public string name; public float time; public int deaths; }

        private static Online runner;
        private static string database, apiKey, authUrl, tokenUrl;
        private static string idToken;
        private static float idTokenUntil;
        private static Dictionary<string, float> numbers;
        private int waitingSlot;
        private float nextUpload;

        private static Online Runner
        {
            get
            {
                if (runner == null)
                {
                    runner = new GameObject("Online").AddComponent<Online>();
                    DontDestroyOnLoad(runner.gameObject);
                }
                return runner;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            database = idToken = null;
            numbers = null;
            PlayOffline = false;
            SaveData.Saved -= UploadLater;
            SaveData.Saved += UploadLater;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            ApplyBalance(); // what the last session fetched, so prices don't change a moment after the shop opens
            if (SetUp) Runner.StartCoroutine(FetchBalance());
        }

        private static void Config()
        {
            if (database != null) return;
            database = apiKey = "";
            authUrl = "https://identitytoolkit.googleapis.com/v1/";
            tokenUrl = "https://securetoken.googleapis.com/v1/token";
            TextAsset file = Resources.Load<TextAsset>("Online");
            if (file == null) return;
            foreach (string line in file.text.Split('\n'))
            {
                int at = line.IndexOf('=');
                if (at < 0 || line.TrimStart().StartsWith("#")) continue;
                string value = line.Substring(at + 1).Trim();
                switch (line.Substring(0, at).Trim())
                {
                    case "database": database = value.TrimEnd('/'); break;
                    case "apiKey": apiKey = value; break;
                    case "auth": authUrl = value; break;   // these two only for a local stand-in of Firebase
                    case "token": tokenUrl = value; break;
                }
            }
        }

        public static bool SetUp
        {
            get
            {
                Config();
                return database != "" && apiKey != "";
            }
        }

        public static bool SignedIn => SetUp && PlayerPrefs.HasKey(RefreshKey);
        public static bool PlayOffline; // chosen on the sign-in screen (OnlineMenu.AskToSignIn), until the game is closed
        public static string PlayerName => PlayerPrefs.GetString(NameKey, "");
        private static string Uid => PlayerPrefs.GetString(UidKey, "");

        // ---- requests

        // done(reached the server and it said yes, its answer). No answer at all leaves the text empty.
        private static IEnumerator Send(string method, string url, string body, string contentType, Action<bool, string> done)
        {
            using UnityWebRequest request = new UnityWebRequest(url, method);
            request.downloadHandler = new DownloadHandlerBuffer();
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", contentType);
            }
            request.timeout = 15;
            yield return request.SendWebRequest();
            bool ok = request.result == UnityWebRequest.Result.Success;
            string text = request.result == UnityWebRequest.Result.ConnectionError ? "" : request.downloadHandler.text ?? "";
            // Never the address: it carries the player's token.
            if (!ok) Debug.LogWarning("Online: " + method + " failed, " + request.responseCode + " " + request.error + " " + text);
            done(ok, text);
        }

        private static IEnumerator Database(string method, string path, string body, bool signed, Action<bool, string> done, string query = "")
        {
            if (signed)
            {
                if (idToken == null || Time.realtimeSinceStartup > idTokenUntil) yield return Refresh();
                if (idToken == null)
                {
                    done(false, "");
                    yield break;
                }
                query = "auth=" + idToken + (query == "" ? "" : "&" + query);
            }
            yield return Send(method, database + "/" + path + ".json" + (query == "" ? "" : "?" + query), body, "application/json", done);
        }

        private static string Problem(string reply)
        {
            if (string.IsNullOrEmpty(reply)) return "No connection";
            switch (Regex.Match(reply, "\"message\"\\s*:\\s*\"([A-Z_]+)").Groups[1].Value)
            {
                case "EMAIL_EXISTS": return "That name is taken";
                case "INVALID_LOGIN_CREDENTIALS":
                case "EMAIL_NOT_FOUND":
                case "INVALID_PASSWORD": return "Wrong name or password";
                case "WEAK_PASSWORD": return "Password: at least 6 characters";
                case "TOO_MANY_ATTEMPTS_TRY_LATER": return "Too many tries. Wait a while";
                default: return "The online database said no"; // the Console has the whole answer
            }
        }

        // ---- account

        private static void Keep(string token, string refresh, string seconds)
        {
            idToken = token;
            idTokenUntil = Time.realtimeSinceStartup + (float.TryParse(seconds, NumberStyles.Float, CultureInfo.InvariantCulture, out float life) ? life : 3600f) - 60f;
            PlayerPrefs.SetString(RefreshKey, refresh);
            PlayerPrefs.Save();
        }

        private static IEnumerator Refresh()
        {
            idToken = null;
            string body = "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(PlayerPrefs.GetString(RefreshKey, ""));
            yield return Send("POST", tokenUrl + "?key=" + apiKey, body, "application/x-www-form-urlencoded", (ok, text) =>
            {
                if (ok)
                {
                    SignReply reply = JsonUtility.FromJson<SignReply>(text);
                    Keep(reply.id_token, reply.refresh_token, reply.expires_in);
                }
                else if (text != "") SignOut(); // the account is gone or the sign-in too old; with no network it stays
            });
        }

        // done(what went wrong, or null).
        public static void Sign(string name, string password, bool register, Action<string> done)
        {
            name = name.Trim();
            if (!Regex.IsMatch(name, "^[A-Za-z0-9_]{3,16}$")) done("Name: 3 to 16 letters or numbers");
            else if (password.Length < 6) done("Password: at least 6 characters");
            else Runner.StartCoroutine(SignRoutine(name, password, register, done));
        }

        private static IEnumerator SignRoutine(string name, string password, bool register, Action<string> done)
        {
            string body = JsonUtility.ToJson(new SignRequest { email = name.ToLowerInvariant() + Mail, password = password });
            yield return Send("POST", authUrl + (register ? "accounts:signUp" : "accounts:signInWithPassword") + "?key=" + apiKey, body, "application/json", (ok, text) =>
            {
                if (!ok)
                {
                    done(Problem(text));
                    return;
                }
                SignReply reply = JsonUtility.FromJson<SignReply>(text);
                PlayerPrefs.SetString(UidKey, reply.localId);
                PlayerPrefs.SetString(NameKey, name);
                Keep(reply.idToken, reply.refreshToken, reply.expiresIn);
                done(null);
            });
        }

        public static void SignOut()
        {
            idToken = null;
            PlayerPrefs.DeleteKey(RefreshKey);
            PlayerPrefs.DeleteKey(UidKey);
            PlayerPrefs.DeleteKey(NameKey);
            PlayerPrefs.Save();
        }

        // ---- saves

        private static string SavePath(int slot) => "saves/" + Uid + "/slot" + slot;
        public static long SavedAt(int slot) => long.TryParse(SaveData.Peek(slot).GetString(SaveData.SavedAtKey, "0"), out long at) ? at : 0;

        // A slot is sent after each save only once Sync has set it against its copy in the database on this machine
        // with this account: until then a save here could take the place of a longer one there.
        private static bool Linked(int slot) => SignedIn && PlayerPrefs.GetString(SyncKey + slot, "") == Uid;

        private static void UploadLater(int slot)
        {
            if (runner != null && Linked(slot)) runner.waitingSlot = slot; // never a new object while quitting
        }

        private void Update()
        {
            if (waitingSlot == 0 || Time.unscaledTime < nextUpload) return;
            nextUpload = Time.unscaledTime + 5f; // checkpoints, pickups and gates save one after another
            Upload(waitingSlot);
            waitingSlot = 0;
        }

        private static void Upload(int slot)
        {
            string body = JsonUtility.ToJson(new CloudSave { at = SavedAt(slot), data = SaveData.Peek(slot).ToJson() });
            Runner.StartCoroutine(Database("PUT", SavePath(slot), body, true, (ok, text) =>
            {
                if (ok) PlayerPrefs.SetString(SyncKey + slot, Uid);
            }));
        }

        // done(when the copy in the database was saved in Unix seconds, 0 for none, -1 when it can't be asked).
        public static void OnlineSavedAt(int slot, Action<long> done) =>
            Runner.StartCoroutine(Database("GET", SavePath(slot) + "/at", null, true, (ok, text) => done(!ok ? -1 : long.TryParse(text, out long at) ? at : 0)));

        [Serializable] private class CloudSaves { public CloudSave slot1, slot2, slot3; } // one per SaveData.Slots

        // Every slot and its copy in the database brought in step, with nothing for the player to press: the one saved
        // later wins. The first time an account meets a slot on this machine the copy in the database wins outright;
        // what was here stays beside the save file as .bak. done(a save here was replaced).
        // Only while the Main Menu is up: a save must never change under a game being played.
        public static void Sync(Action<bool> done)
        {
            if (!SignedIn)
            {
                done(false);
                return;
            }
            Runner.StartCoroutine(Database("GET", "saves/" + Uid, null, true, (ok, text) =>
            {
                bool replaced = false;
                if (ok && SceneManager.GetActiveScene().buildIndex == 0)
                {
                    CloudSaves all = text.StartsWith("{") ? JsonUtility.FromJson<CloudSaves>(text) : new CloudSaves();
                    CloudSave[] copies = { all.slot1, all.slot2, all.slot3 };
                    for (int slot = 1; slot <= SaveData.Slots; slot++)
                    {
                        CloudSave copy = copies[slot - 1];
                        long there = copy != null && !string.IsNullOrEmpty(copy.data) ? copy.at : 0, here = SavedAt(slot);
                        if (there > 0 && there != here && (!Linked(slot) || there > here))
                        {
                            try
                            {
                                SaveData.Import(slot, copy.data, there);
                                replaced = true;
                            }
                            catch (Exception)
                            {
                                continue; // not a save: both left as they are
                            }
                        }
                        else if (here > there)
                        {
                            Upload(slot); // in step, and sent after each save, once it has arrived
                            continue;
                        }
                        else if (there == 0) continue; // nothing on either side
                        PlayerPrefs.SetString(SyncKey + slot, Uid);
                    }
                }
                done(replaced);
            }));
        }

        // ---- best times

        public const string WorldBoard = "world";
        public static string BossBoard(int boss) => "boss" + boss;

        // The database keeps a player's time only when it beats their last, and takes no time from one not signed in.
        // done(the database answered, yes or no).
        public static void Submit(string board, float time, int deaths, Action<bool> done = null)
        {
            if (!SignedIn || time <= 0f) return;
            string body = JsonUtility.ToJson(new Score { name = PlayerName, time = Mathf.Round(time * 100f) / 100f, deaths = deaths });
            Runner.StartCoroutine(Database("PUT", "scores/" + board + "/" + Uid, body, true, (ok, text) => done?.Invoke(ok || text != "")));
        }

        // A world finished while offline or signed out is sent the next time the board is opened.
        public static void SubmitWorld()
        {
            string sentKey = "online.sent." + Uid;
            float time = WorldSave.EndTime;
            if (PlayerPrefs.GetFloat(sentKey, 0f) == time) return; // answered already: not again each time the board opens
            Submit(WorldBoard, time, WorldSave.EndDeaths, answered =>
            {
                if (answered) PlayerPrefs.SetFloat(sentKey, time);
            });
        }

        // done(the ten best, fastest first; null when the database can't be reached).
        public static void Best(string board, Action<List<Score>> done) =>
            Runner.StartCoroutine(Database("GET", "scores/" + board, null, false, (ok, text) =>
            {
                if (!ok)
                {
                    done(null);
                    return;
                }
                List<Score> scores = new List<Score>();
                foreach (Match entry in Regex.Matches(text, @"\{[^{}]*\}")) // one object per player, under keys of their own
                {
                    try
                    {
                        Score score = JsonUtility.FromJson<Score>(entry.Value);
                        if (score != null && !string.IsNullOrEmpty(score.name) && score.time > 0f) scores.Add(score);
                    }
                    catch (ArgumentException)
                    {
                    }
                }
                scores.Sort((a, b) => a.time.CompareTo(b.time)); // the database filters by time but answers in any order
                done(scores);
            }, "orderBy=%22time%22&limitToFirst=10"));

        // ---- balance

        // A number of the balance table, or the game's own when the table has none (or nonsense).
        public static float Number(string key, float fallback)
        {
            numbers ??= Parse(PlayerPrefs.GetString(BalanceKey, ""));
            return numbers.TryGetValue(key, out float number) && number > 0f ? number : fallback;
        }

        private static Dictionary<string, float> Parse(string json)
        {
            Dictionary<string, float> table = new Dictionary<string, float>();
            foreach (Match pair in Regex.Matches(json, "\"([^\"]+)\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)"))
                table[pair.Groups[1].Value] = float.Parse(pair.Groups[2].Value, CultureInfo.InvariantCulture);
            return table;
        }

        private static IEnumerator FetchBalance()
        {
            yield return Database("GET", "balance", null, false, (ok, text) =>
            {
                if (!ok) return;
                PlayerPrefs.SetString(BalanceKey, text);
                numbers = null;
                ApplyBalance();
            });
        }

        // Shop prices live in tables; enemies ask Number themselves as they wake (EnemyRecieveDamage).
        private static void ApplyBalance()
        {
            for (int i = 0; i < Inventory.Items.Length; i++)
                Inventory.Items[i].Price = (int)Number("item_" + (ItemType)i + "_price", Inventory.Items[i].Price);
            for (int i = 0; i < Inventory.Upgrades.Length; i++)
                Inventory.Upgrades[i].BasePrice = (int)Number("upgrade_" + (UpgradeType)i + "_price", Inventory.Upgrades[i].BasePrice);
        }
    }
}
