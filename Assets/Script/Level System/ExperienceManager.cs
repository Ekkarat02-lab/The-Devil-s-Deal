using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Script.World;

public class ExperienceManager : MonoBehaviour
{
    public static ExperienceManager Instance;

    public delegate void ExperienceChangeHandler(int amount);
    public event ExperienceChangeHandler OnExperienceChange;
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int ExperienceRequired { get; private set; } = 100;
    public bool GameWon { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    // This object outlives every scene, so it is the one place that sees each load.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // CountdownTimer sets timeScale to 0 on its win screen and nothing set it back: every later scene froze.
        Time.timeScale = 1f;

        // Back at the Main Menu (build index 0) = new game: drop the old run's level, EXP and Victory banner.
        if (scene.buildIndex == 0)
        {
            GameWon = false;
            ResetStats();
            savedLevelIndex = 0;
        }
        // Only on entering a level: reloads of the same one (checkpoint respawn, Restart) keep the save as
        // the stats the level was entered with, which Restart and Continue go back to. World_1 has its own save.
        // Nor the Boss Fight scene: it is not a level to continue or to unlock others with.
        else if (scene.buildIndex > 0 && scene.buildIndex != savedLevelIndex && scene.name != WorldSave.SceneName && scene.name != BossFight.SceneName)
        {
            SaveGame(scene.buildIndex);
            savedLevelIndex = scene.buildIndex;
        }
    }

    private int savedLevelIndex = -1;

    // Save = the level just entered plus the stats the player entered it with; Continue on the Main Menu restores it.
    // The prefix keeps these apart from World_1's own save of the same values (WorldSave).
    private const string LevelsPrefix = "save.";
    private const string SaveSceneKey = LevelsPrefix + "scene";

    // Saves made before World_1 had its own could point at it: not a level to continue.
    public static bool HasSavedGame => PlayerPrefs.HasKey(SaveSceneKey) &&
        PlayerPrefs.GetInt(SaveSceneKey) != SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + WorldSave.SceneName + ".unity");

    private void SaveGame(int sceneIndex)
    {
        PlayerPrefs.SetInt(SaveSceneKey, sceneIndex);
        SaveStats(LevelsPrefix);
        SaveStats(PrefixOf(sceneIndex));
        PlayerPrefs.SetInt(ReachedKey, Mathf.Max(LevelReached, sceneIndex));
        PlayerPrefs.Save(); // write now: a crash or Alt+F4 would otherwise lose it
    }

    // Level select. Levels are numbered by their place in Build Settings: after the Main Menu, before World_1.
    private const string ReachedKey = "levels.reached";
    private static string PrefixOf(int level) => "level." + level + ".";

    public static int LevelCount
    {
        get
        {
            int world = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + WorldSave.SceneName + ".unity");
            return (world > 0 ? world : SceneManager.sceneCountInBuildSettings) - 1;
        }
    }

    // The furthest level entered, or LevelCount + 1 once the last one is won.
    public static int LevelReached => PlayerPrefs.GetInt(ReachedKey, 1);

    public static int StartLevelOf(int level) => level == 1 ? 1 : PlayerPrefs.GetInt(PrefixOf(level) + "level", 1);

    // A Continue save made before the level select: unlock the levels it had passed, with its stats, before a new game
    // overwrites it. Call on the Main Menu.
    public static void UpgradeOldSave()
    {
        if (!HasSavedGame || PlayerPrefs.HasKey(ReachedKey)) return;

        int reached = Mathf.Clamp(PlayerPrefs.GetInt(SaveSceneKey), 1, LevelCount);
        LoadStats(LevelsPrefix);
        for (int level = 2; level <= reached; level++) SaveStats(PrefixOf(level));
        ResetStats();
        PlayerPrefs.SetInt(ReachedKey, reached);
        PlayerPrefs.Save();
    }

    public static void PlayLevel(int level)
    {
        if (level == 1) ResetStats(); // the same as PLAY
        else LoadStats(PrefixOf(level)); // what it was last entered with
        SceneManager.LoadScene(level);
    }

    public static void SaveStats(string prefix)
    {
        PlayerPrefs.SetInt(prefix + "level", Instance.Level);
        PlayerPrefs.SetInt(prefix + "experience", Instance.Experience);
        PlayerPrefs.SetInt(prefix + "required", Instance.ExperienceRequired);
        Script.ManagerGame.Inventory.Save(prefix);
    }

    public static void ContinueSavedGame()
    {
        if (!HasSavedGame)
        {
            return;
        }

        LoadStats(LevelsPrefix);

        int sceneIndex = PlayerPrefs.GetInt(SaveSceneKey, 1);
        if (sceneIndex <= 0 || sceneIndex >= SceneManager.sceneCountInBuildSettings)
        {
            sceneIndex = 1; // build order changed since the save
        }
        SceneManager.LoadScene(sceneIndex);
    }

    public static void LoadStats(string prefix)
    {
        // At a fresh start the menu has no ExperienceManager yet (levels bring their own), so make the one that persists.
        if (Instance == null)
        {
            new GameObject("ExperienceManager").AddComponent<ExperienceManager>();
        }

        Instance.Level = PlayerPrefs.GetInt(prefix + "level", 1);
        Instance.Experience = PlayerPrefs.GetInt(prefix + "experience", 0);
        Instance.ExperienceRequired = PlayerPrefs.GetInt(prefix + "required", 100);
        Script.ManagerGame.Inventory.Load(prefix);
    }

    // Boss Fight: start at the chosen level with no EXP towards the next.
    public static void SetLevel(int level)
    {
        if (Instance == null) new GameObject("ExperienceManager").AddComponent<ExperienceManager>();
        Instance.Level = level;
        Instance.Experience = 0;
        Instance.ExperienceRequired = 100 * level;
    }

    public static void ResetStats()
    {
        if (Instance != null)
        {
            Instance.Level = 1;
            Instance.Experience = 0;
            Instance.ExperienceRequired = 100;
        }
        Script.ManagerGame.Inventory.Reset();
    }

    // Restart brings every enemy back; keeping the coins and EXP they gave would let a run farm them forever.
    // Call before reloading the level: back to the stats it was entered with.
    public static void RestoreLevelStart()
    {
        if (Instance != null) Instance.GameWon = false; // the boss is back, so the Victory banner must go
        if (SceneManager.GetActiveScene().name == WorldSave.SceneName)
        {
            WorldSave.RestoreLast(); // a whole map is too much to lose to one click: back to the last save instead
        }
        else if (Instance != null && PlayerPrefs.GetInt(SaveSceneKey, -1) == SceneManager.GetActiveScene().buildIndex)
        {
            LoadStats(LevelsPrefix);
        }
    }

    public void AddExperience(int amount)
    {
        if (amount <= 0) return;
        Experience += amount;
        while (Experience >= ExperienceRequired)
        {
            Experience -= ExperienceRequired;
            Level++;
            ExperienceRequired += 100;
        }
        OnExperienceChange?.Invoke(amount);
    }

    // Like World_1's end: the banner first, then the way on, unless the player died meanwhile or left.
    private static IEnumerator LevelsEnd(int scene)
    {
        yield return new WaitForSeconds(4f);
        Script.Player.PlayerHealth player = Script.Player.PlayerHealth.instance;
        if (SceneManager.GetActiveScene().buildIndex != scene || player == null || player.IsDead) yield break;
        Script.ManagerGame.PauseMenu.ShowLevelsEnd();
    }

    public void DefeatBoss()
    {
        // The last level is the one without an exit; its place in Build Settings no longer says so (World_1 comes after it).
        if (FindAnyObjectByType<Script.ManagerGame.NextScenes>() == null && SceneManager.GetActiveScene().name != WorldSave.SceneName)
        {
            if (!GameWon) StartCoroutine(LevelsEnd(SceneManager.GetActiveScene().buildIndex));
            GameWon = true;
        }

        if (SceneManager.GetActiveScene().buildIndex == LevelCount)
        {
            PlayerPrefs.SetInt(ReachedKey, LevelCount + 1);
            PlayerPrefs.Save();
        }
    }
}
