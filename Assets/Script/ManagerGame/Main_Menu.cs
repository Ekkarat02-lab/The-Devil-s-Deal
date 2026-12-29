using Script.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameObject mainmenu;

        [SerializeField] private GameObject option;

        [Header("Built at runtime under the main menu panel")]
        [SerializeField] private Vector2 volumeSliderPosition = new Vector2(114f, -110f);
        [SerializeField] private Vector2 volumeSliderSize = new Vector2(400f, 30f);
        [SerializeField] private Vector2 continueButtonPosition = new Vector2(114f, 220f);
        [SerializeField] private Vector2 continueButtonSize = new Vector2(400f, 80f);

        private bool askedToErase;
        private GameSetup setup;

        private void Awake()
        {
            // The scene has no Options panel, so the slider sits on the main menu between Play and Quit.
            // Only the MainMenu that has its panel assigned builds it (the scene holds several of these components).
            if (mainmenu == null)
            {
                return;
            }

            // The canvas was saved with a fixed pixel size: in a window lower than 900 the top and bottom buttons were cut off.
            CanvasScaler scaler = mainmenu.GetComponentInParent<Canvas>().rootCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RuntimeUI.StyleDefaultButtons();
            if (Camera.main != null) Camera.main.backgroundColor = new Color(0.1f, 0.06f, 0.12f); // the caves, not the default blue

            // Every way into the game on one screen: World_1 on the left, the levels on the right, the rest below.
            // The scene's own PLAY and QUIT buttons are replaced so that all buttons look and line up alike.
            foreach (Button old in mainmenu.GetComponentsInChildren<Button>(true)) old.gameObject.SetActive(false);
            float x = continueButtonPosition.x, side = continueButtonSize.x / 2f + 30f, row = continueButtonSize.y + 15f, top = 60f;
            RuntimeUI.CreateLabel(mainmenu.transform, "The Devil\u2019s Deal", new Vector2(x, 240f), new Vector2(1200f, 130f), 96f)
                .fontStyle = FontStyles.Bold;
            RuntimeUI.CreateLabel(mainmenu.transform, "World", new Vector2(x - side, 140f), new Vector2(400f, 60f), 44f);
            RuntimeUI.CreateLabel(mainmenu.transform, "Levels", new Vector2(x + side, 140f), new Vector2(400f, 60f), 44f);

            setup = gameObject.AddComponent<GameSetup>();
            BuildWorldButtons(new Vector2(x - side, top), row);

            // Continue is shown only once a level has been reached before (saved by ExperienceManager on every level load).
            ExperienceManager.UpgradeOldSave();
            Vector2 levelsAt = new Vector2(x + side, top);
            if (ExperienceManager.HasSavedGame)
            {
                RuntimeUI.CreateButton(mainmenu.transform, "Continue", levelsAt, continueButtonSize, () => SceneFade.Then(ExperienceManager.ContinueSavedGame));
                levelsAt.y -= row;
            }
            RuntimeUI.CreateButton(mainmenu.transform, "New Game", levelsAt, continueButtonSize, () => setup.Open("New Game", PlayGame));
            LevelSelect levels = gameObject.AddComponent<LevelSelect>();
            RuntimeUI.CreateButton(mainmenu.transform, "Level Select", levelsAt - new Vector2(0f, row), continueButtonSize, levels.Open);
            BossSetup bossSetup = gameObject.AddComponent<BossSetup>();
            RuntimeUI.CreateButton(mainmenu.transform, "Boss Fight", new Vector2(x - side, top - (WorldSave.Exists ? 2f : 1f) * row), continueButtonSize, bossSetup.Open);

            ControlsMenu controls = gameObject.AddComponent<ControlsMenu>();
            RuntimeUI.CreateButton(mainmenu.transform, "Settings", new Vector2(x - side, -230f), continueButtonSize, controls.Open); // volume, language and keys
            JournalMenu journal = gameObject.AddComponent<JournalMenu>();
            RuntimeUI.CreateButton(mainmenu.transform, "Enemy Journal", new Vector2(x + side, -230f), continueButtonSize, journal.Open);
            // The last row in three: which save is played, the online database, and the way out.
            Vector2 third = new Vector2((continueButtonSize.x * 2f + 30f) / 3f, continueButtonSize.y);
            SaveMenu saves = gameObject.AddComponent<SaveMenu>();
            OnlineMenu online = gameObject.AddComponent<OnlineMenu>();
            RuntimeUI.CreateButton(mainmenu.transform, "Save Slot " + SaveData.Slot, new Vector2(x - third.x - 15f, -325f), third, saves.Open);
            RuntimeUI.CreateButton(mainmenu.transform, "Online", new Vector2(x, -325f), third, online.Open);
            RuntimeUI.CreateButton(mainmenu.transform, "Quit", new Vector2(x + third.x + 15f, -325f), third, QuitGame);

            Transform canvas = mainmenu.GetComponentInParent<Canvas>().rootCanvas.transform; // last: drawn over the rest
            levels.Build(canvas, level => setup.Open("Level " + level, () => ExperienceManager.PlayLevel(level)));
            controls.Build(canvas, controls.Close);
            journal.Build(canvas, journal.Close);
            saves.Build(canvas, saves.Close);
            online.Build(canvas, online.Close);
            // Over the level list; the charm list over the setup.
            CharmMenu charms = gameObject.AddComponent<CharmMenu>();
            setup.Build(canvas, charms);
            bossSetup.Build(canvas, charms);
            charms.Build(canvas, () =>
            {
                charms.Close();
                setup.Refresh();
                if (bossSetup.IsOpen) bossSetup.Refresh();
            });

            // Back from a boss fight: its "every charm" was for that fight only.
            if (BossFight.Active)
            {
                BossFight.Active = false;
                Charms.Reset();
                Script.World.Pacts.Reset();
            }
            if (BossFight.OpenSetupOnMenu)
            {
                BossFight.OpenSetupOnMenu = false;
                bossSetup.Open();
            }

            // A signed-in player's saves are brought in step with the database before anything can be pressed
            // (Online.Sync): a save fetched a moment after Continue would land under the game being played.
            if (Online.SignedIn)
            {
                RectTransform wait = RuntimeUI.CreateRect("Syncing", canvas, Vector2.zero, Vector2.zero);
                RuntimeUI.Stretch(wait);
                wait.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
                RuntimeUI.CreateLabel(wait, "Syncing saves...", Vector2.zero, new Vector2(900f, 80f), 44f);
                Destroy(wait.gameObject, 5f); // no answer: play on with the saves here
                Online.Sync(replaced =>
                {
                    if (this == null) return; // the menu was left meanwhile
                    if (replaced) SceneManager.LoadScene(0); // its buttons are the fetched save's
                    else if (wait != null) Destroy(wait.gameObject);
                });
            }
            else if (Online.SetUp && !Online.PlayOffline) OnlineMenu.AskToSignIn(canvas); // the game opens on the account
        }

        // World_1, the connected map, has its own save: PLAY and Continue are for the levels.
        private void BuildWorldButtons(Vector2 at, float row)
        {
            if (!WorldSave.Exists)
            {
                RuntimeUI.CreateButton(mainmenu.transform, "Start World", at, continueButtonSize, () => setup.Open("Start World", WorldSave.StartNew));
                return;
            }

            RuntimeUI.CreateButton(mainmenu.transform, "Continue World", at, continueButtonSize, () => SceneFade.Then(WorldSave.Continue));
            TMP_Text label = null;
            Button newWorld = RuntimeUI.CreateButton(mainmenu.transform, "New World", at - new Vector2(0f, row), continueButtonSize, () =>
            {
                if (askedToErase) setup.Open("New World", WorldSave.StartNew);
                askedToErase = true;
                label.text = "Erase save?";
            });
            label = newWorld.GetComponentInChildren<TMP_Text>();
        }

        // New game: Level 1 with fresh stats (ExperienceManager already reset them when this menu loaded).
        public void PlayGame()
        {
            SceneManager.LoadSceneAsync(1);
        }

        public void Option()
        {
            if (option != null) option.SetActive(true);
        }

        public void BackToMainMenu()
        {
            if (option != null) option.SetActive(false);
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}
