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
        private const string StatsPrefix = "world.";
        private const string ProgressKey = "world.progress";
        private const string TimeKey = "world.time";
        private const string DeathsKey = "world.deaths";
        private const string EndedKey = "world.ended";

        // Only a game started from the Main Menu is saved: pressing Play in World_1 in the Editor is a fresh test run
        // that leaves the real save alone.
        private static bool active;
        public static bool Active => active;

        // Coins in the save, for LostCoins: they are dropped on death and safe again once picked up.
        public static int SavedCoins => PlayerPrefs.GetInt(StatsPrefix + "coins", 0);
        public static void SetSavedCoins(int coins) => PlayerPrefs.SetInt(StatsPrefix + "coins", coins);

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
            if (SceneManager.GetActiveScene().name != SceneName) return;
            Deaths++;
            if (active) SaveCounters();
        }

        private static void SaveCounters()
        {
            PlayerPrefs.SetFloat(TimeKey, PlayTime);
            PlayerPrefs.SetInt(DeathsKey, Deaths);
            PlayerPrefs.Save();
        }

        public static bool Exists => PlayerPrefs.HasKey(ProgressKey);

        // The end screen was shown. Until then it is shown whenever the last boss is found dead: quitting or dying
        // in the seconds between the win and the screen must not lose it.
        private static bool ended;
        public static bool Ended => ended;

        public static void MarkEnded()
        {
            ended = true;
            if (!active) return;
            PlayerPrefs.SetInt(EndedKey, 1);
            PlayerPrefs.Save();
        }

        public static void StartNew()
        {
            PlayerPrefs.DeleteKey(ProgressKey);
            PlayerPrefs.DeleteKey(EndedKey);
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
            ended = PlayerPrefs.HasKey(EndedKey);
            LostCoins.Load();
            StartCounting(PlayerPrefs.GetFloat(TimeKey, 0f), PlayerPrefs.GetInt(DeathsKey, 0));
            RestoreLast();
            SceneManager.LoadScene(SceneName);
        }

        // Call before loading the scene: back to the last save, or to the very beginning without one.
        public static void RestoreLast()
        {
            if (active && Exists)
            {
                ExperienceManager.LoadStats(StatsPrefix);
                Checkpoint.Load(SceneName, PlayerPrefs.GetString(ProgressKey));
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
            if (!active || SceneManager.GetActiveScene().name != SceneName)
            {
                return false;
            }

            ExperienceManager.SaveStats(StatsPrefix);
            PlayerPrefs.SetString(ProgressKey, Checkpoint.ToJson());
            SaveCounters();
            return true;
        }
    }
}
