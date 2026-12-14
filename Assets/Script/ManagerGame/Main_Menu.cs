using UnityEngine;
using UnityEngine.SceneManagement;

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

        private void Awake()
        {
            // The scene has no Options panel, so the slider sits on the main menu between Play and Quit.
            // Only the MainMenu that has its panel assigned builds it (the scene holds several of these components).
            if (mainmenu == null)
            {
                return;
            }

            RuntimeUI.CreateVolumeSlider(mainmenu.transform, volumeSliderPosition, volumeSliderSize);
            RuntimeUI.StyleDefaultButtons();

            // Shown only once a level has been reached before (saved by ExperienceManager on every level load).
            if (ExperienceManager.HasSavedGame)
            {
                RuntimeUI.CreateButton(mainmenu.transform, "Continue", continueButtonPosition, continueButtonSize,
                    ExperienceManager.ContinueSavedGame);
            }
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
