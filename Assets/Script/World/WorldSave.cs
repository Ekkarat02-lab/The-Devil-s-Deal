using System;
using Script.ManagerGame;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.World
{
    // Progress in World_1, kept after the game is closed: abilities, doors, walls, bosses, checkpoints, coins and level.
    // Its own slot, so starting Level_1 again never overwrites it (the levels' save is in ExperienceManager).
    // Saved at checkpoints, pickups, gates, broken walls, dead bosses and deaths (LostCoins), always everything at once: what was killed
    // and earned after that is forgotten together, so quitting can't be used to collect the same coins twice.
    // Objects are remembered by name and position: moving one in the scene makes old saves forget it.
    public static class WorldSave
    {
        public const string SceneName = "World_1";
        public const string SecondScene = "World_2"; // through the Sealed Gate (SceneGate), once every boss of World_1 is dead
        public static bool IsWorld(string scene) => scene == SceneName || scene == SecondScene;
        private const string StatsPrefix = "world.";
        private const string ProgressKey = "world.progress"; // World_1's; each other world adds its name
        private const string LastSceneKey = "world.scene";   // where Continue goes
        private static string ProgressKeyOf(string scene) => scene == SceneName ? ProgressKey : ProgressKey + "." + scene;
        private const string TimeKey = "world.time";
        private const string DeathsKey = "world.deaths";
        private const string EndedKey = "world.ended";
        private const string EndTimeKey = "world.endtime";     // the run as it stood at the last boss, for the best times (Online)
        private const string EndDeathsKey = "world.enddeaths";
        public static float EndTime => SaveData.GetFloat(EndTimeKey, 0f);
        public static int EndDeaths => SaveData.GetInt(EndDeathsKey, 0);

        // One line for the list of saves on the Main Menu; null for a slot with no world in it.
        public static string Describe(SaveData.Store save)
        {
            if (!save.HasKey(ProgressKey)) return null;
            TimeSpan time = TimeSpan.FromSeconds(save.GetFloat(TimeKey));
            return $"{(save.HasKey(EndedKey) ? "World cleared" : "World")}   {(int)time.TotalHours}:{time:mm\\:ss}   Deaths {save.GetInt(DeathsKey)}   Coins {save.GetInt(StatsPrefix + "coins")}";
        }

        // Only a game started from the Main Menu is saved: pressing Play in World_1 in the Editor is a fresh test run
        // that leaves the real save alone.
        private static bool active;
        public static bool Active => active;

        // Coins in the save, for LostCoins: they are dropped on death and safe again once picked up.
        public static int SavedCoins => SaveData.GetInt(StatsPrefix + "coins", 0);
        public static void SetSavedCoins(int coins) => SaveData.SetInt(StatsPrefix + "coins", coins);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            active = false;
            ended = false;
            StartCounting(0f, 0);
        }

        // For the end screen. Going back to an earlier save doesn't turn these back: the time was played, the deaths happened.
        public static int Deaths { get; private set; }
        public static float PlayTime => earlierTime + Time.time - startedAt; // Time.time stands still while paused
        private static float earlierTime;
        private static float startedAt;

        private static void StartCounting(float time, int deaths)
        {
            earlierTime = time;
            startedAt = Time.time;
            Deaths = deaths;
        }

        public static void CountDeath()
        {
            if (!IsWorld(SceneManager.GetActiveScene().name)) return; // World_2's deaths were not counted
            Deaths++;
            if (active) SaveCounters();
        }

        private static void SaveCounters()
        {
            SaveData.SetFloat(TimeKey, PlayTime);
            SaveData.SetInt(DeathsKey, Deaths);
            SaveData.Save();
        }

        public static bool Exists => SaveData.HasKey(ProgressKey);

        // World_2 has no ability pickups of its own: what World_1's save says was picked up there.
        // shortcut: reads the pickup's name out of the saved ids; give abilities their own saved flags if a third world comes.
        public static bool FoundInFirstWorld(string pickupName) => SaveData.GetString(ProgressKey, "").Contains(SceneName + "/" + pickupName + "/");

        // The end screen was shown. Until then it is shown whenever the last boss is found dead: quitting or dying
        // in the seconds between the win and the screen must not lose it.
        private static bool ended;
        public static bool Ended => ended;

        public static void MarkEnded()
        {
            ended = true;
            if (!active) return;
            if (!SaveData.HasKey(EndedKey))
            {
                SaveData.SetFloat(EndTimeKey, PlayTime);
                SaveData.SetInt(EndDeathsKey, Deaths);
            }
            SaveData.SetInt(EndedKey, 1);
            SaveData.Save();
        }

        public static void StartNew()
        {
            SaveData.DeleteKey(ProgressKey);
            SaveData.DeleteKey(ProgressKeyOf(SecondScene));
            SaveData.DeleteKey(LastSceneKey);
            SaveData.DeleteKey(EndedKey);
            LostCoins.Forget();
            ended = false;
            active = true;
            StartCounting(0f, 0);
            RestoreLast();
            Cutscene.IntroNext = true;
            SceneManager.LoadScene(SceneName);
        }

        public static void Continue()
        {
            active = true;
            ended = SaveData.HasKey(EndedKey);
            LostCoins.Load();
            StartCounting(SaveData.GetFloat(TimeKey, 0f), SaveData.GetInt(DeathsKey, 0));
            string scene = SaveData.GetString(LastSceneKey, SceneName);
            RestoreLast(scene);
            SceneManager.LoadScene(scene);
        }

        // Saves this world, then loads the other with its own progress; the player arrives at the gate named arriveAt.
        public static void Travel(string scene, string arriveAt)
        {
            Save();
            if (active) RestoreLast(scene);
            else Checkpoint.Load(scene, null); // a test run from the Editor: nothing saved, but the scene must not forget it was entered
            SceneGate.ArriveAt = arriveAt;
            SceneManager.LoadScene(scene);
        }

        // Call before loading the scene: back to the last save of this world (or of the given one), or to the very beginning without one.
        public static void RestoreLast(string scene = null)
        {
            scene ??= IsWorld(SceneManager.GetActiveScene().name) ? SceneManager.GetActiveScene().name : SceneName;
            if (active && Exists)
            {
                ExperienceManager.LoadStats(StatsPrefix);
                Checkpoint.Load(scene, SaveData.GetString(ProgressKeyOf(scene), null));
            }
            else
            {
                ExperienceManager.ResetStats();
                Checkpoint.Clear();
            }
        }

        // Returns whether it was saved, so the caller can tell the player.
        public static bool Save()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (!active || !IsWorld(scene))
            {
                return false;
            }

            ExperienceManager.SaveStats(StatsPrefix);
            SaveData.SetString(ProgressKeyOf(scene), Checkpoint.ToJson());
            SaveData.SetString(LastSceneKey, scene);
            SaveCounters();
            return true;
        }
    }
}
