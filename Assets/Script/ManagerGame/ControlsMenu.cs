using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Every key of the game on one screen. Opened from the Main Menu and from the pause menu.
    public class ControlsMenu : MonoBehaviour
    {
        // A key changed in the script that reads it has to be changed here too (potions come from Inventory).
        private static readonly (string Key, string Action)[] Fight =
        {
            ("A / D", "Move"),
            ("Space", "Jump. Hold it to jump higher"),
            ("1", "Dash"),
            ("Left click", "Slash"),
            ("S + Left click", "In the air: slash down and bounce"),
            ("Right click", "Heavy slash, from level 2"),
            ("2", "Double slash"),
            ("3", "Wave"),
        };

        private static readonly (string Key, string Action)[] Other =
        {
            (ItemKey(ItemType.HealthPotion), ItemText(ItemType.HealthPotion)),
            (ItemKey(ItemType.PowerPotion), ItemText(ItemType.PowerPotion)),
            ("B", "Shop"),
            ("C", "Charms"),
            ("M", "Map and travel, only in World"),
            ("J", "Enemy journal"),
            ("E", "Talk. In the levels, L for the next line"),
            (Script.Player.PlayerFocus.Key.ToString(), "Hold to heal. Hits fill the bar"),
            ("Esc", "Pause"),
        };

        private static string ItemKey(ItemType item) => Inventory.Items[(int)item].UseKey.ToString();
        private static string ItemText(ItemType item) => Inventory.Items[(int)item].Name + ": " + Inventory.Items[(int)item].Description;

        private GameObject panel;

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Controls", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1500f, 860f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Controls", new Vector2(0f, 360f), new Vector2(600f, 100f), 64f)
                .fontStyle = FontStyles.Bold;
            CreateColumn(Fight, -365f);
            CreateColumn(Other, 365f);
            RuntimeUI.CreateLabel(panel.transform, "In World, double jump, dash and climbing walls have to be found first", new Vector2(0f, -270f), new Vector2(1400f, 40f), 28f);
            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, -355f), new Vector2(400f, 80f), onBack);
            panel.SetActive(false);
        }

        private void CreateColumn((string Key, string Action)[] rows, float x)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 265f - i * 60f; // 9 rows end above the note at -270
                Transform key = RuntimeUI.CreatePanel(panel.transform, new Vector2(x - 235f, y), new Vector2(230f, 58f), Color.white).transform;
                TextMeshProUGUI keyLabel = RuntimeUI.CreateLabel(key, rows[i].Key, Vector2.zero, new Vector2(220f, 50f), 28f);
                keyLabel.color = RuntimeUI.DarkText;
                keyLabel.fontStyle = FontStyles.Bold;
                RuntimeUI.CreateLabel(panel.transform, rows[i].Action, new Vector2(x + 115f, y), new Vector2(440f, 50f), 26f)
                    .alignment = TextAlignmentOptions.Left;
            }
        }

        public void Open() => panel.SetActive(true);

        public void Close() => panel.SetActive(false);
    }
}
