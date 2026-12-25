using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Buy items and permanent upgrades with coins. Lives on the PauseMenu object and opens while the game
    // is paused (Shop button in the pause menu, or B), both only while the player stands in a SafeZone.
    public class ShopMenu : MonoBehaviour
    {
        // One row of the shop: what it shows that changes after a purchase.
        private struct Card
        {
            public TextMeshProUGUI Count;
            public TextMeshProUGUI Price;
            public Button Buy;
        }

        private GameObject panel;
        private TextMeshProUGUI coinsLabel;
        private TextMeshProUGUI messageLabel;
        private Card[] itemCards;
        private Card[] upgradeCards;
        private Card furyCard;

        public bool IsOpen => panel != null && panel.activeSelf;

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Shop", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1640f, 880f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Shop", new Vector2(0f, 370f), new Vector2(600f, 100f), 64f)
                .fontStyle = FontStyles.Bold;
            RuntimeUI.CreateIcon(panel.transform, RuntimeUI.CoinIcon, new Vector2(-40f, 295f), 52f);
            coinsLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(70f, 295f), new Vector2(180f, 60f), 42f);
            coinsLabel.alignment = TextAlignmentOptions.Left;

            const float leftX = -400f, rightX = 400f;
            RuntimeUI.CreateLabel(panel.transform, "Items", new Vector2(leftX, 225f), new Vector2(740f, 50f), 38f);
            RuntimeUI.CreateLabel(panel.transform, "Upgrades (permanent)", new Vector2(rightX, 225f), new Vector2(740f, 50f), 38f);

            itemCards = new Card[Inventory.Items.Length];
            for (int i = 0; i < itemCards.Length; i++)
            {
                Inventory.ItemInfo info = Inventory.Items[i];
                ItemType item = (ItemType)i;
                itemCards[i] = CreateCard(new Vector2(leftX, 150f - i * 122f), RuntimeUI.ItemIcon(item), info.Name,
                    info.Description + "    Use: " + Keys.Name(info.UseKey), () => BuyItem(item));
            }

            (string furyName, string furyText) = Charms.All[(int)CharmType.Fury];
            furyCard = CreateCard(new Vector2(leftX, 150f - itemCards.Length * 122f), RuntimeUI.CharmIcon(CharmType.Fury), furyName,
                "Charm: " + furyText, BuyFury);

            upgradeCards = new Card[Inventory.Upgrades.Length];
            for (int i = 0; i < upgradeCards.Length; i++)
            {
                Inventory.UpgradeInfo info = Inventory.Upgrades[i];
                UpgradeType upgrade = (UpgradeType)i;
                upgradeCards[i] = CreateCard(new Vector2(rightX, 150f - i * 122f), RuntimeUI.UpgradeIcon(upgrade), info.Name,
                    info.Description, () => BuyUpgrade(upgrade));
            }

            messageLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, -312f), new Vector2(800f, 50f), 32f);
            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, -380f), new Vector2(400f, 80f), onBack);
            panel.SetActive(false);
        }

        private Card CreateCard(Vector2 position, Sprite icon, string heading, string description, UnityAction onBuy)
        {
            Transform card = RuntimeUI.CreatePanel(panel.transform, position, new Vector2(740f, 110f), RuntimeUI.CardTint).transform;

            RuntimeUI.CreateIcon(card, icon, new Vector2(-305f, 0f), 80f);
            TextMeshProUGUI title = RuntimeUI.CreateLabel(card, heading, new Vector2(-85f, 20f), new Vector2(330f, 46f), 34f);
            TextMeshProUGUI detail = RuntimeUI.CreateLabel(card, description, new Vector2(-85f, -22f), new Vector2(330f, 40f), 22f);
            title.alignment = detail.alignment = TextAlignmentOptions.Left;
            title.color = detail.color = RuntimeUI.DarkText;
            title.fontStyle = FontStyles.Bold;

            TextMeshProUGUI count = RuntimeUI.CreateLabel(card, "", new Vector2(145f, 0f), new Vector2(110f, 60f), 30f);
            count.color = RuntimeUI.DarkText;

            Button buy = RuntimeUI.CreateButton(card, "", new Vector2(285f, 0f), new Vector2(150f, 80f), onBuy);
            RuntimeUI.CreateIcon(buy.transform, RuntimeUI.CoinIcon, new Vector2(-40f, 0f), 36f);
            TextMeshProUGUI price = buy.GetComponentInChildren<TextMeshProUGUI>();
            ((RectTransform)price.transform).offsetMin = new Vector2(50f, 8f);
            return new Card { Count = count, Price = price, Buy = buy };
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

        private void BuyItem(ItemType item)
        {
            string itemName = Inventory.Items[(int)item].Name;
            messageLabel.text = Inventory.Buy(item) ? "Bought " + itemName :
                Inventory.Count(item) >= Inventory.MaxCarried ? "You can carry no more of these" : "Not enough coins";
            Refresh();
        }

        private void BuyFury()
        {
            if (Charms.IsFound(CharmType.Fury) || !Inventory.Spend(Charms.FuryPrice))
            {
                messageLabel.text = "Not enough coins";
                return;
            }

            Charms.Find(CharmType.Fury);
            messageLabel.text = "Bought Fury. C: choose charms";
            Refresh();
        }

        private void BuyUpgrade(UpgradeType upgrade)
        {
            if (!Inventory.BuyUpgrade(upgrade))
            {
                messageLabel.text = "Not enough coins";
                return;
            }

            // Damage and cooldowns read the level on every use; max HP has to be raised on the live player.
            if (upgrade == UpgradeType.MaxHealth && Script.Player.PlayerHealth.instance != null)
            {
                Script.Player.PlayerHealth.instance.AddMaxHealth(Inventory.HealthPerUpgrade);
            }

            messageLabel.text = Inventory.Upgrades[(int)upgrade].Name + " is now level " + Inventory.UpgradeLevel(upgrade);
            Refresh();
        }

        private void Refresh()
        {
            coinsLabel.text = Inventory.Coins.ToString();
            for (int i = 0; i < itemCards.Length; i++)
            {
                int price = Inventory.Items[i].Price;
                itemCards[i].Count.text = Inventory.Count((ItemType)i) + "/" + Inventory.MaxCarried;
                itemCards[i].Price.text = price.ToString();
                // Greyed out instead of letting the click fail.
                itemCards[i].Buy.interactable = Inventory.Coins >= price && Inventory.Count((ItemType)i) < Inventory.MaxCarried;
            }

            bool furyOwned = Charms.IsFound(CharmType.Fury);
            furyCard.Count.text = furyOwned ? "Owned" : "";
            furyCard.Price.text = furyOwned ? "SOLD" : Charms.FuryPrice.ToString();
            furyCard.Buy.interactable = !furyOwned && Inventory.Coins >= Charms.FuryPrice;

            for (int i = 0; i < upgradeCards.Length; i++)
            {
                UpgradeType upgrade = (UpgradeType)i;
                int level = Inventory.UpgradeLevel(upgrade);
                bool maxed = level >= Inventory.MaxUpgradeLevel;
                int price = Inventory.UpgradePrice(upgrade);
                upgradeCards[i].Count.text = "Lv " + level + "/" + Inventory.MaxUpgradeLevel;
                upgradeCards[i].Price.text = maxed ? "MAX" : price.ToString();
                upgradeCards[i].Buy.interactable = !maxed && Inventory.Coins >= price;
            }
        }
    }
}
