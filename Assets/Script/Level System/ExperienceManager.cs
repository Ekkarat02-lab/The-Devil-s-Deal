using UnityEngine;
using UnityEngine.SceneManagement;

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
            Level = 1;
            Experience = 0;
            ExperienceRequired = 100;
            GameWon = false;
            Script.ManagerGame.Inventory.Reset();
            savedLevelIndex = 0;
        }
        // Only on entering a level: reloads of the same one (checkpoint respawn, Restart) keep the save as
        // the stats the level was entered with, which Restart and Continue go back to.
        else if (scene.buildIndex > 0 && scene.buildIndex != savedLevelIndex)
        {
            SaveGame(scene.buildIndex);
            savedLevelIndex = scene.buildIndex;
        }
    }

    private int savedLevelIndex = -1;

    // Save = the level just entered plus the stats the player entered it with; Continue on the Main Menu restores it.
    private const string SaveSceneKey = "save.scene";
    private const string SaveLevelKey = "save.level";
    private const string SaveExperienceKey = "save.experience";
    private const string SaveRequiredKey = "save.required";

    public static bool HasSavedGame => PlayerPrefs.HasKey(SaveSceneKey);

    private void SaveGame(int sceneIndex)
    {
        PlayerPrefs.SetInt(SaveSceneKey, sceneIndex);
        PlayerPrefs.SetInt(SaveLevelKey, Level);
        PlayerPrefs.SetInt(SaveExperienceKey, Experience);
        PlayerPrefs.SetInt(SaveRequiredKey, ExperienceRequired);
        Script.ManagerGame.Inventory.Save();
        PlayerPrefs.Save(); // write now: a crash or Alt+F4 would otherwise lose it
    }

    public static void ContinueSavedGame()
    {
        if (!HasSavedGame)
        {
            return;
        }

        // At a fresh start the menu has no ExperienceManager yet (levels bring their own), so make the one that persists.
        if (Instance == null)
        {
            new GameObject("ExperienceManager").AddComponent<ExperienceManager>();
        }

        LoadSavedStats();

        int sceneIndex = PlayerPrefs.GetInt(SaveSceneKey, 1);
        if (sceneIndex <= 0 || sceneIndex >= SceneManager.sceneCountInBuildSettings)
        {
            sceneIndex = 1; // build order changed since the save
        }
        SceneManager.LoadScene(sceneIndex);
    }

    private static void LoadSavedStats()
    {
        Instance.Level = PlayerPrefs.GetInt(SaveLevelKey, 1);
        Instance.Experience = PlayerPrefs.GetInt(SaveExperienceKey, 0);
        Instance.ExperienceRequired = PlayerPrefs.GetInt(SaveRequiredKey, 100);
        Script.ManagerGame.Inventory.Load();
    }

    // Restart brings every enemy back; keeping the coins and EXP they gave would let a run farm them forever.
    // Call before reloading the level: back to the stats it was entered with.
    public static void RestoreLevelStart()
    {
        if (Instance != null) Instance.GameWon = false; // the boss is back, so the Victory banner must go
        if (Instance != null && PlayerPrefs.GetInt(SaveSceneKey, -1) == SceneManager.GetActiveScene().buildIndex)
        {
            LoadSavedStats();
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

    public void DefeatBoss()
    {
        // The last level is the one without an exit; its place in Build Settings no longer says so (World_1 comes after it).
        if (FindAnyObjectByType<Script.ManagerGame.NextScenes>() == null)
            GameWon = true;
    }
}
