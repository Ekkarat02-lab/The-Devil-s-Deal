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
        [SerializeField] private Vector2 worldButtonPosition = new Vector2(114f, -410f);

        private bool askedToErase;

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

            RuntimeUI.CreateVolumeSlider(mainmenu.transform, volumeSliderPosition, volumeSliderSize);
            RuntimeUI.StyleDefaultButtons();

            // Shown only once a level has been reached before (saved by ExperienceManager on every level load).
            ExperienceManager.UpgradeOldSave();
            Vector2 step = new Vector2(continueButtonSize.x + 20f, 0f);
            Vector2 middle = continueButtonPosition - step / 2f; // two buttons; three with Continue
            if (ExperienceManager.HasSavedGame)
            {
                middle = continueButtonPosition;
                RuntimeUI.CreateButton(mainmenu.transform, "Continue", middle - step, continueButtonSize,
                    ExperienceManager.ContinueSavedGame);
            }

            LevelSelect levels = gameObject.AddComponent<LevelSelect>();
            RuntimeUI.CreateButton(mainmenu.transform, "Levels", middle, continueButtonSize, levels.Open);
            ControlsMenu controls = gameObject.AddComponent<ControlsMenu>();
            RuntimeUI.CreateButton(mainmenu.transform, "Controls", middle + step, continueButtonSize, controls.Open);

            BuildWorldButtons();
            Transform canvas = mainmenu.GetComponentInParent<Canvas>().rootCanvas.transform; // last: drawn over the rest
            levels.Build(canvas);
            controls.Build(canvas, controls.Close);
        }

        // World_1, the connected map, has its own save: PLAY and Continue are for the levels.
        private void BuildWorldButtons()
        {
            if (!WorldSave.Exists)
            {
                RuntimeUI.CreateButton(mainmenu.transform, "World", worldButtonPosition, continueButtonSize, WorldSave.StartNew);
                return;
            }

            Vector2 aside = new Vector2(continueButtonSize.x / 2f + 10f, 0f);
            RuntimeUI.CreateButton(mainmenu.transform, "Continue World", worldButtonPosition - aside, continueButtonSize, WorldSave.Continue);
            TMP_Text label = null;
            Button newWorld = RuntimeUI.CreateButton(mainmenu.transform, "New World", worldButtonPosition + aside, continueButtonSize, () =>
            {
                if (askedToErase) WorldSave.StartNew();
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
