using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Buy items with coins. Lives on the PauseMenu object and opens while the game is paused
    // (Shop button in the pause menu, or B in a level).
    public class ShopMenu : MonoBehaviour
    {
        private GameObject panel;
        private TextMeshProUGUI coinsLabel;
        private TextMeshProUGUI messageLabel;
        private TextMeshProUGUI[] ownedLabels;
        private Button[] buyButtons;

        public bool IsOpen => panel != null && panel.activeSelf;

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Shop", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1000f, 780f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Shop", new Vector2(0f, 320f), new Vector2(600f, 100f), 64f)
                .fontStyle = FontStyles.Bold;
            RuntimeUI.CreateIcon(panel.transform, RuntimeUI.CoinIcon, new Vector2(-40f, 240f), 52f);
            coinsLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(70f, 240f), new Vector2(180f, 60f), 42f);
            coinsLabel.alignment = TextAlignmentOptions.Left;

            ownedLabels = new TextMeshProUGUI[Inventory.Items.Length];
            buyButtons = new Button[Inventory.Items.Length];
            for (int i = 0; i < Inventory.Items.Length; i++)
            {
                Inventory.ItemInfo info = Inventory.Items[i];
                ItemType item = (ItemType)i;
                Transform card = RuntimeUI.CreatePanel(panel.transform, new Vector2(0f, 100f - i * 175f),
                    new Vector2(900f, 150f), RuntimeUI.CardTint).transform;

                RuntimeUI.CreateIcon(card, RuntimeUI.ItemIcon(item), new Vector2(-370f, 0f), 110f);
                TextMeshProUGUI title = RuntimeUI.CreateLabel(card, info.Name, new Vector2(-90f, 25f), new Vector2(440f, 50f), 38f);
                TextMeshProUGUI description = RuntimeUI.CreateLabel(card, info.Description + "    Use: " + info.UseKey,
                    new Vector2(-90f, -25f), new Vector2(440f, 40f), 26f);
                title.alignment = description.alignment = TextAlignmentOptions.Left;
                title.color = description.color = RuntimeUI.DarkText;
                title.fontStyle = FontStyles.Bold;

                ownedLabels[i] = RuntimeUI.CreateLabel(card, "", new Vector2(190f, 0f), new Vector2(120f, 60f), 38f);
                ownedLabels[i].color = RuntimeUI.DarkText;

                buyButtons[i] = RuntimeUI.CreateButton(card, info.Price.ToString(), new Vector2(340f, 0f),
                    new Vector2(180f, 84f), () => Buy(item));
                RuntimeUI.CreateIcon(buyButtons[i].transform, RuntimeUI.CoinIcon, new Vector2(-45f, 0f), 40f);
                ((RectTransform)buyButtons[i].GetComponentInChildren<TextMeshProUGUI>().transform).offsetMin = new Vector2(60f, 8f);
            }

            messageLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, -200f), new Vector2(800f, 60f), 32f);
            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, -300f), new Vector2(400f, 80f), onBack);
            panel.SetActive(false);
        }

        public void Open()
        {
            messageLabel.text = "";
            Refresh();
            panel.SetActive(true);
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Buy(ItemType item)
        {
            string itemName = Inventory.Items[(int)item].Name;
            messageLabel.text = Inventory.Buy(item) ? "Bought " + itemName : "Not enough coins";
            Refresh();
        }

        private void Refresh()
        {
            coinsLabel.text = Inventory.Coins.ToString();
            for (int i = 0; i < ownedLabels.Length; i++)
            {
                ownedLabels[i].text = "x" + Inventory.Count((ItemType)i);
                // Greyed out instead of letting the click fail.
                buyButtons[i].interactable = Inventory.Coins >= Inventory.Items[i].Price;
            }
        }
    }
}
