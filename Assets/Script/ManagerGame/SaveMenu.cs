using Script.World;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // The save slots (SaveData), from the Main Menu: what is in each, which one is played, and erasing one.
    // Picking or erasing loads the menu again, so its Continue buttons are the new slot's.
    public class SaveMenu : MonoBehaviour
    {
        private GameObject panel;
        private readonly TMP_Text[] eraseLabels = new TMP_Text[SaveData.Slots + 1];
        private int askedToErase;

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Saves", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1200f, 800f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Saves", new Vector2(0f, 330f), new Vector2(800f, 100f), 64f).fontStyle = FontStyles.Bold;

            for (int slot = 1; slot <= SaveData.Slots; slot++)
            {
                int picked = slot;
                bool playing = slot == SaveData.Slot;
                SaveData.Store save = SaveData.Peek(slot);
                string world = WorldSave.Describe(save), levels = ExperienceManager.Describe(save);
                bool empty = world == null && levels == null;

                Image card = RuntimeUI.CreatePanel(panel.transform, new Vector2(0f, 190f - (slot - 1) * 160f), new Vector2(1100f, 145f), RuntimeUI.CardTint);
                TextMeshProUGUI title = RuntimeUI.CreateLabel(card.transform, "Save Slot " + slot + (playing ? "   (playing)" : ""), new Vector2(-200f, 38f), new Vector2(640f, 50f), 36f);
                TextMeshProUGUI detail = RuntimeUI.CreateLabel(card.transform, empty ? "Empty" : world + (world != null && levels != null ? "\n" : "") + levels,
                    new Vector2(-200f, -25f), new Vector2(640f, 72f), 26f);
                title.alignment = detail.alignment = TextAlignmentOptions.Left;
                title.color = detail.color = RuntimeUI.DarkText;
                title.fontStyle = FontStyles.Bold;

                RuntimeUI.CreateButton(card.transform, "Play", new Vector2(250f, 0f), new Vector2(180f, 80f), () =>
                {
                    SaveData.Use(picked);
                    SceneManager.LoadScene(0);
                }).interactable = !playing;
                Button erase = RuntimeUI.CreateButton(card.transform, "Erase", new Vector2(445f, 0f), new Vector2(180f, 80f), () =>
                {
                    if (askedToErase != picked)
                    {
                        Open(); // the question moves to this slot
                        askedToErase = picked;
                        eraseLabels[picked].text = "Sure?";
                        return;
                    }
                    SaveData.Erase(picked); // a save like any other: the copy in the database is emptied with it (Online)
                    SceneManager.LoadScene(0);
                });
                erase.interactable = !empty;
                eraseLabels[slot] = erase.GetComponentInChildren<TMP_Text>();
            }

            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, -325f), new Vector2(400f, 80f), onBack);
            panel.SetActive(false);
        }

        public void Open()
        {
            askedToErase = 0;
            for (int slot = 1; slot <= SaveData.Slots; slot++) eraseLabels[slot].text = "Erase";
            panel.SetActive(true);
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
        }
    }
}
