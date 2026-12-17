using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Choose which two charms to wear. Lives on the PauseMenu object like the shop (Charms button, or C in a level).
    public class CharmMenu : MonoBehaviour
    {
        private struct Card
        {
            public Image Panel;
            public Image Icon;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Detail;
            public Button Button;
            public TextMeshProUGUI ButtonLabel;
        }

        private GameObject panel;
        private TextMeshProUGUI slotsLabel;
        private Card[] cards;

        public bool IsOpen => panel != null && panel.activeSelf;

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Charms", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1640f, 880f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Charms", new Vector2(0f, 370f), new Vector2(600f, 100f), 64f)
                .fontStyle = FontStyles.Bold;
            slotsLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, 295f), new Vector2(600f, 60f), 38f);

            cards = new Card[Charms.All.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                CharmType charm = (CharmType)i;
                cards[i] = CreateCard(charm, new Vector2(i % 2 == 0 ? -400f : 400f, 185f - i / 2 * 130f)); // two columns
            }

            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, -360f), new Vector2(400f, 80f), onBack);
            panel.SetActive(false);
        }

        private Card CreateCard(CharmType charm, Vector2 position)
        {
            Card card = new Card { Panel = RuntimeUI.CreatePanel(panel.transform, position, new Vector2(740f, 116f), RuntimeUI.CardTint) };
            Transform parent = card.Panel.transform;
            card.Icon = RuntimeUI.CreateIcon(parent, RuntimeUI.CharmIcon(charm), new Vector2(-305f, 0f), 80f);
            card.Title = RuntimeUI.CreateLabel(parent, "", new Vector2(-55f, 22f), new Vector2(390f, 46f), 34f);
            card.Detail = RuntimeUI.CreateLabel(parent, "", new Vector2(-55f, -24f), new Vector2(390f, 40f), 23f);
            card.Detail.enableAutoSizing = true;
            card.Detail.fontSizeMin = 16f;
            card.Detail.fontSizeMax = 23f;
            card.Title.alignment = card.Detail.alignment = TextAlignmentOptions.Left;
            card.Title.color = card.Detail.color = RuntimeUI.DarkText;
            card.Title.fontStyle = FontStyles.Bold;
            card.Button = RuntimeUI.CreateButton(parent, "", new Vector2(270f, 0f), new Vector2(170f, 80f), () =>
            {
                Charms.Toggle(charm);
                Refresh();
            });
            card.ButtonLabel = card.Button.GetComponentInChildren<TextMeshProUGUI>();
            return card;
        }

        public void Open()
        {
            Refresh();
            panel.SetActive(true);
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Refresh()
        {
            slotsLabel.text = "Worn  " + Charms.WornCount + " / " + Charms.Slots;
            for (int i = 0; i < cards.Length; i++)
            {
                CharmType charm = (CharmType)i;
                bool found = Charms.IsFound(charm), worn = Charms.IsWorn(charm);
                cards[i].Panel.color = worn ? Color.white : RuntimeUI.CardTint;
                cards[i].Icon.color = found ? Color.white : Color.black;
                cards[i].Title.text = found ? Charms.All[i].Name : "???";
                cards[i].Detail.text = found ? Charms.All[i].Description : Charms.Hint(charm);
                cards[i].Button.gameObject.SetActive(found);
                cards[i].Button.interactable = worn || Charms.SlotFree; // both slots full: take one off first
                cards[i].ButtonLabel.text = worn ? "Take off" : "Wear";
            }
        }
    }
}
