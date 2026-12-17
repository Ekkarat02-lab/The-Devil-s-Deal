using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // The Main Menu's list of levels. Reaching a level unlocks it for good (ExperienceManager keeps which).
    public class LevelSelect : MonoBehaviour
    {
        private GameObject panel;

        // pick: what a level button does; GameSetup comes in between on the Main Menu.
        public void Build(Transform canvas, System.Action<int> pick = null)
        {
            pick ??= ExperienceManager.PlayLevel;
            RectTransform backdrop = RuntimeUI.CreateRect("Levels", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            // Four to a row, room for three rows: a level added to Build Settings before World_1 shows up by itself.
            int rows = (ExperienceManager.LevelCount + 3) / 4;
            float top = 170f + rows * 85f;
            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1400f, top * 2f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Levels", new Vector2(0f, top - 80f), new Vector2(600f, 100f), 64f)
                .fontStyle = FontStyles.Bold;

            for (int i = 0; i < ExperienceManager.LevelCount; i++)
            {
                int level = i + 1;
                bool unlocked = level <= ExperienceManager.LevelReached;
                string state = !unlocked ? "Locked"
                    : (level < ExperienceManager.LevelReached ? "Cleared" : "New") + "\nStart at Lv " + ExperienceManager.StartLevelOf(level);
                Button button = RuntimeUI.CreateButton(panel.transform, "Level " + level + "\n<size=75%>" + state + "</size>",
                    new Vector2(-480f + i % 4 * 320f, top - 235f - i / 4 * 170f), new Vector2(300f, 150f), () => pick(level));
                button.interactable = unlocked;
            }

            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, 85f - top), new Vector2(400f, 80f), () => panel.SetActive(false));
            panel.SetActive(false);
        }

        public void Open() => panel.SetActive(true);
    }
}
