using System.Collections;
using Script.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Esc in any level: pause with Resume / Restart / Main Menu and the volume slider.
    // Creates itself once at startup and lives across scenes, so no level needs to be edited.
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        private GameObject panel;
        private ShopMenu shop;
        private CharmMenu charms;
        private ControlsMenu controls;
        private JournalMenu journal;
        private WorldMap map;
        private EndScreen end;
        private static PauseMenu instance;
        private Button mapButton, shopButton;
        private TMPro.TMP_Text charmsLabel, journalLabel;
        private Slider volumeSlider;
        private TMPro.TextMeshProUGUI skillLabel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            GameObject pauseObject = new GameObject("PauseMenu");
            DontDestroyOnLoad(pauseObject);
            pauseObject.AddComponent<PauseMenu>();
        }

        private void Awake()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // above the HUD and the Game Over screen
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f; // the 1640-wide shop must fit both ultrawide and 4:3 screens
            gameObject.AddComponent<GraphicRaycaster>();

            // Full-screen dark backdrop that also blocks clicks to the game UI behind it.
            RectTransform backdrop = RuntimeUI.CreateRect("Panel", transform, Vector2.zero, Vector2.zero);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            panel = backdrop.gameObject;

            Vector2 buttonSize = new Vector2(400f, 68f);
            RuntimeUI.CreatePanel(panel.transform, new Vector2(0f, -15f), new Vector2(520f, 900f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Paused", new Vector2(0f, 360f), new Vector2(600f, 100f), 64f)
                .fontStyle = TMPro.FontStyles.Bold;
            RuntimeUI.CreateButton(panel.transform, "Resume", new Vector2(0f, 270f), buttonSize, Resume);
            RuntimeUI.CreateButton(panel.transform, "Restart", new Vector2(0f, 194f), buttonSize, Restart);
            shopButton = RuntimeUI.CreateButton(panel.transform, "Shop", new Vector2(0f, 118f), buttonSize, OpenShop);
            charmsLabel = RuntimeUI.CreateButton(panel.transform, "Charms", new Vector2(0f, 42f), buttonSize, OpenCharms).GetComponentInChildren<TMPro.TMP_Text>();
            mapButton = RuntimeUI.CreateButton(panel.transform, "Map", new Vector2(0f, -34f), buttonSize, OpenMap);
            journalLabel = RuntimeUI.CreateButton(panel.transform, "Journal", new Vector2(0f, -110f), buttonSize, OpenJournal).GetComponentInChildren<TMPro.TMP_Text>();
            RuntimeUI.CreateButton(panel.transform, "Settings", new Vector2(0f, -186f), buttonSize, OpenControls);
            RuntimeUI.CreateButton(panel.transform, "Main Menu", new Vector2(0f, -262f), buttonSize, MainMenu);
            volumeSlider = RuntimeUI.CreateVolumeSlider(panel.transform, new Vector2(0f, -390f), new Vector2(400f, 30f));
            skillLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, -432f), new Vector2(480f, 34f), 24f);

            panel.SetActive(false);
            shop = gameObject.AddComponent<ShopMenu>();
            shop.Build(transform, BackFromShop);
            charms = gameObject.AddComponent<CharmMenu>();
            charms.Build(transform, BackFromCharms);
            controls = gameObject.AddComponent<ControlsMenu>();
            controls.Build(transform, BackFromControls);
            journal = gameObject.AddComponent<JournalMenu>();
            journal.Build(transform, BackFromJournal);
            map = gameObject.AddComponent<WorldMap>();
            map.Build(transform);
            end = gameObject.AddComponent<EndScreen>();
            end.Build(transform, Resume, MainMenu);
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Never carry a pause into the next scene.
            panel.SetActive(false);
            shop.Close();
            charms.Close();
            controls.Close();
            journal.Close();
            map.Close();
            end.Close();
            IsPaused = false;
        }

        private void Update()
        {
            // Levels only: the Main Menu (build index 0) has nothing to pause.
            if (Keys.Listening) return; // the Controls menu takes this key
            if (Input.GetKeyDown(KeyCode.Escape) && SceneManager.GetActiveScene().buildIndex > 0)
            {
                if (IsPaused) Resume();
                // timeScale already 0 = another screen froze the game (CountdownTimer's win screen):
                // pausing there and pressing Resume would set it back to 1 and unfreeze that screen.
                else if (Time.timeScale > 0f) Pause();
            }

            // B: straight to the shop (and B again closes it and resumes). Only in a safe zone (SafeZone).
            if (Keys.Down(Keys.Act.Shop) && SceneManager.GetActiveScene().buildIndex > 0)
            {
                if (shop.IsOpen) Resume();
                else if (!IsPaused && Time.timeScale > 0f)
                {
                    if (SafeZone.PlayerInside)
                    {
                        Pause();
                        OpenShop();
                    }
                    else if (Script.Player.PlayerHealth.instance != null && Script.Player.PlayerHealth.instance.TryGetComponent(out Script.Player.PlayerHUD hud))
                        hud.ShowMessage("<size=60%>The shop opens only in a safe zone, at a checkpoint flag</size>", 2.5f);
                }
            }

            if (Keys.Down(Keys.Act.Charms) && SceneManager.GetActiveScene().buildIndex > 0) ToggleCharms();
            if (Keys.Down(Keys.Act.Map)) ToggleMap();
            if (Keys.Down(Keys.Act.Journal) && SceneManager.GetActiveScene().buildIndex > 0)
            {
                if (journal.IsOpen) Resume();
                else if (!IsPaused && Time.timeScale > 0f)
                {
                    Pause();
                    OpenJournal();
                }
            }
        }

        private void OpenJournal()
        {
            panel.SetActive(false);
            journal.Open();
        }

        private void BackFromJournal()
        {
            journal.Close();
            panel.SetActive(true);
        }

        private void ToggleCharms()
        {
            if (charms.IsOpen) Resume();
            else if (!IsPaused && Time.timeScale > 0f)
            {
                Pause();
                OpenCharms();
            }
        }

        private void OpenCharms()
        {
            panel.SetActive(false);
            charms.Open();
        }

        private void OpenControls()
        {
            panel.SetActive(false);
            controls.Open();
        }

        private void BackFromControls()
        {
            controls.Close();
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume); // may have changed in Settings
            panel.SetActive(true);
        }

        private void BackFromCharms()
        {
            charms.Close();
            panel.SetActive(true);
        }

        // Same as B for the shop. Only levels made of CameraRooms have a map.
        private void ToggleMap()
        {
            if (map.IsOpen) Resume();
            else if (!IsPaused && Time.timeScale > 0f && CameraRoom.All.Count > 0)
            {
                Pause();
                OpenMap();
            }
        }

        // The last level's boss is dead (ExperienceManager): on to World_1 or the menu.
        public static void ShowLevelsEnd()
        {
            if (instance == null) return;
            instance.Pause();
            instance.panel.SetActive(false);
            instance.end.OpenLevels();
        }

        // World_1's last boss is dead.
        public static void ShowEnd()
        {
            instance.Pause();
            instance.panel.SetActive(false);
            instance.end.Open();
        }

        private void OpenMap()
        {
            panel.SetActive(false);
            map.Open();
        }

        private void OpenShop()
        {
            panel.SetActive(false);
            shop.Open();
        }

        private void BackFromShop()
        {
            shop.Close();
            panel.SetActive(true);
        }

        private void Pause()
        {
            RuntimeUI.EnsureEventSystem();
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume); // may have changed on the Main Menu's slider
            mapButton.interactable = CameraRoom.All.Count > 0;
            shopButton.interactable = SafeZone.PlayerInside;
            shopButton.GetComponentInChildren<TMPro.TMP_Text>().text = SafeZone.PlayerInside ? "Shop" : "Shop: at a checkpoint flag";
            charmsLabel.text = "Charms (" + Keys.Name(Keys.Act.Charms) + ")"; // the keys may have changed in Controls
            mapButton.GetComponentInChildren<TMPro.TMP_Text>().text = "Map (" + Keys.Name(Keys.Act.Map) + ")";
            journalLabel.text = "Journal (" + Keys.Name(Keys.Act.Journal) + ")";
            skillLabel.text = Difficulty.Name + "   Enemy strength x" + Script.Enemy.EnemyBrain.Skill.ToString("0.00") + "  (adapts to you)";
            panel.SetActive(true);
            IsPaused = true;
            Time.timeScale = 0f;
        }

        private void Resume()
        {
            panel.SetActive(false);
            shop.Close();
            charms.Close();
            controls.Close();
            journal.Close();
            map.Close();
            end.Close();
            StartCoroutine(UnpauseAtEndOfFrame());
        }

        // The click on Resume is also a left click the Attack script would read this frame; unpausing at the
        // end of the frame keeps IsPaused true until every Update has run, so that click never swings the sword.
        private IEnumerator UnpauseAtEndOfFrame()
        {
            yield return new WaitForEndOfFrame();
            IsPaused = false;
            Time.timeScale = 1f;
        }

        // The game stays paused while the screen darkens.
        private void Restart() => SceneFade.Then(() =>
        {
            Time.timeScale = 1f;
            Checkpoint.Clear();
            ExperienceManager.RestoreLevelStart();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });

        private void MainMenu() => SceneFade.Then(() =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Main Menu");
        });
    }
}
