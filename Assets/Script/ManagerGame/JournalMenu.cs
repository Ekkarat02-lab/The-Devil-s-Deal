using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // The enemy journal (EnemyJournal), from the pause menu and the Main Menu: one card per kind, "???" until one is beaten.
    public class JournalMenu : MonoBehaviour
    {
        private static readonly Color BossTint = new Color(0.75f, 0.55f, 0.5f);

        private GameObject panel;
        private TextMeshProUGUI countLabel;
        private TextMeshProUGUI[] titles;
        private TextMeshProUGUI[] details;
        private TextMeshProUGUI[] kills;

        public bool IsOpen => panel != null && panel.activeSelf;

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Journal", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1560f, 880f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Enemy Journal", new Vector2(0f, 370f), new Vector2(800f, 100f), 64f)
                .fontStyle = FontStyles.Bold;
            countLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, 300f), new Vector2(800f, 50f), 34f);

            int count = EnemyJournal.All.Length;
            titles = new TextMeshProUGUI[count];
            details = new TextMeshProUGUI[count];
            kills = new TextMeshProUGUI[count];
            for (int i = 0; i < count; i++)
            {
                bool seven = count > 12; // seven rows, smaller cards: all still clear the Back button
                float step = seven ? 82f : count > 10 ? 96f : 112f;
                Vector2 position = new Vector2(i % 2 == 0 ? -380f : 380f, (seven ? 235f : count > 10 ? 225f : 210f) - i / 2 * step); // two columns
                Image card = RuntimeUI.CreatePanel(panel.transform, position, new Vector2(740f, step - 10f), EnemyJournal.All[i].Boss ? BossTint : RuntimeUI.CardTint);
                titles[i] = RuntimeUI.CreateLabel(card.transform, "", new Vector2(-90f, seven ? 15f : 20f), new Vector2(520f, 44f), seven ? 28f : 32f);
                details[i] = RuntimeUI.CreateLabel(card.transform, "", new Vector2(-90f, seven ? -19f : -22f), new Vector2(520f, 34f), 22f);
                kills[i] = RuntimeUI.CreateLabel(card.transform, "", new Vector2(275f, 0f), new Vector2(170f, 80f), 26f);
                titles[i].alignment = details[i].alignment = TextAlignmentOptions.Left;
                titles[i].color = details[i].color = kills[i].color = RuntimeUI.DarkText;
                titles[i].fontStyle = FontStyles.Bold;
                details[i].enableAutoSizing = true;
                details[i].fontSizeMin = 15f;
                details[i].fontSizeMax = 22f;
            }

            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, -365f), new Vector2(400f, 80f), onBack);
            panel.SetActive(false);
        }

        public void Open()
        {
            countLabel.text = "Known  " + EnemyJournal.Known + " / " + EnemyJournal.All.Length;
            for (int i = 0; i < titles.Length; i++)
            {
                int beaten = EnemyJournal.Kills(i);
                titles[i].text = beaten > 0 ? EnemyJournal.All[i].Name : "???";
                details[i].text = beaten > 0 ? EnemyJournal.All[i].Description : "Defeat one to learn about it";
                kills[i].text = beaten > 0 ? "Defeated\n<b>" + beaten + "</b>" : "";
            }
            panel.SetActive(true);
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
        }
    }
}
