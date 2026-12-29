using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    public class GameOver : MonoBehaviour
    {
        public GameObject gameOverUI;

        [Tooltip("Horizontal distance between the Checkpoint buttons")]
        [SerializeField] private float checkpointButtonSpacing = 170f;

        private const int CheckpointsPerRow = 5; // World_1 has nine: one row would be wider than a small window
        private const float CheckpointRowHeight = 38f;

        private GameObject checkpointTemplate;

        private void Awake()
        {
            // The "checkpoint" button in the GameOver UI prefab is a template, copied once per reached checkpoint.
            Transform template = gameOverUI != null ? gameOverUI.transform.Find("checkpoint") : null;
            if (template != null)
            {
                checkpointTemplate = template.gameObject;
                checkpointTemplate.SetActive(false);
            }

            // The title's box is the screen's width minus 1720: on a small screen it stood one letter above the other.
            foreach (TMP_Text label in gameOverUI != null ? gameOverUI.GetComponentsInChildren<TMP_Text>(true) : new TMP_Text[0])
            {
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }

            // The title stretched to the screen's width minus 1720: off centre below 1920. Now centred, above three rows of
            // checkpoint buttons and under the HUD's "Progress saved".
            foreach (RectTransform rect in gameOverUI != null ? gameOverUI.GetComponentsInChildren<RectTransform>(true) : new RectTransform[0])
            {
                if (rect.name != "over") continue;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(0f, 90f);
                rect.sizeDelta = new Vector2(1920f + rect.sizeDelta.x, rect.sizeDelta.y);
            }

            // Level_4 was saved with the menu switched on, so it covered the screen from the start.
            if (gameOverUI != null && gameOverUI != gameObject) gameOverUI.SetActive(false);
        }

        public void gameOver()
        {
            gameObject.SetActive(true); // found switched off in World_1 once: dying then showed nothing at all
            gameOverUI.SetActive(true);
            CreateCheckpointButtons();
        }

        // One button per reached checkpoint, in rows centred where the template sits, each further row above the last.
        private void CreateCheckpointButtons()
        {
            if (checkpointTemplate == null)
            {
                return;
            }

            List<int> numbers = new List<int>(Checkpoint.Reached);
            numbers.Remove(Checkpoint.BossDoor); // no flag in the scene and no number to show: Restart goes there
            Vector2 rowCentre = ((RectTransform)checkpointTemplate.transform).anchoredPosition;

            for (int i = 0; i < numbers.Count; i++)
            {
                int checkpointNumber = numbers[i];
                GameObject button = Instantiate(checkpointTemplate, checkpointTemplate.transform.parent);
                button.name = "checkpoint " + checkpointNumber;
                button.SetActive(true);

                // The top row holds the lowest numbers.
                int rows = (numbers.Count - 1) / CheckpointsPerRow + 1, row = i / CheckpointsPerRow;
                int inRow = Mathf.Min(CheckpointsPerRow, numbers.Count - row * CheckpointsPerRow);
                float x = (i % CheckpointsPerRow - (inRow - 1) / 2f) * checkpointButtonSpacing;
                ((RectTransform)button.transform).anchoredPosition = rowCentre + new Vector2(x, (rows - 1 - row) * CheckpointRowHeight);
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                label.text = "Checkpoint " + checkpointNumber;
                label.fontSizeMax = label.fontSize;
                label.enableAutoSizing = true; // two digits are wider than the button
                button.GetComponent<Button>().onClick.AddListener(() => RestartFromCheckpoint(checkpointNumber));
            }
        }

        // "Restart" button: back to the start of the level, forgetting all checkpoints.
        public void Restart() => SceneFade.Then(() =>
        {
            Checkpoint.Clear();
            ExperienceManager.RestoreLevelStart();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });

        // "Checkpoint N" buttons: reload the level; PlayerMovement then places the player at that checkpoint.
        public void RestartFromCheckpoint(int checkpointNumber) => SceneFade.Then(() =>
        {
            Checkpoint.Select(checkpointNumber);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });

        public void MainMenu() => SceneFade.Then(() => SceneManager.LoadScene("Main Menu"));

        public void Quit()
        {
            Application.Quit();
        }
    }
}
