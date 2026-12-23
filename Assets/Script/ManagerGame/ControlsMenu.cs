using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Every key of the game on one screen, opened from the Main Menu and from the pause menu.
    // Click a key, then press the new one (Esc cancels); a key taken by another action swaps with it. Saved at once.
    // The Settings screen of the Main Menu and the pause menu: volume, language and the keys.
    public class ControlsMenu : MonoBehaviour
    {
        private static readonly (Keys.Act Act, string Action)[] Fight =
        {
            (Keys.Act.Left, "Move left"),
            (Keys.Act.Right, "Move right"),
            (Keys.Act.Jump, "Jump. Hold it to jump higher"),
            (Keys.Act.Dash, "Dash"),
            (Keys.Act.AirDash, "In the air: dash forward"),
            (Keys.Act.Slash, "Slash"),
            (Keys.Act.Down, "Hold + Slash in the air: slash down"),
            (Keys.Act.HeavySlash, "Heavy slash"),
            (Keys.Act.DoubleSlash, "Double slash"),
            (Keys.Act.Wave, "Wave"),
        };

        private static readonly (Keys.Act Act, string Action)[] Other =
        {
            (Keys.Act.HealthPotion, ItemText(ItemType.HealthPotion)),
            (Keys.Act.PowerPotion, ItemText(ItemType.PowerPotion)),
            (Keys.Act.Heal, "Hold to heal. Hits fill the bar"),
            (Keys.Act.Talk, "Talk. In the levels, L for the next line"),
            (Keys.Act.Shop, "Shop"),
            (Keys.Act.Charms, "Charms"),
            (Keys.Act.Map, "Map and travel, only in World"),
            (Keys.Act.Journal, "Enemy journal"),
        };

        private const float RowStep = 54f; // 10 rows end above the note
        private static readonly Color KeyColor = Color.white;
        private static readonly Color WaitingColor = new Color(1f, 0.8f, 0.35f);

        private static string ItemText(ItemType item) => Inventory.Items[(int)item].Name + ": " + Inventory.Items[(int)item].Description;

        private GameObject panel;
        private Slider volume;
        private readonly TextMeshProUGUI[] keyLabels = new TextMeshProUGUI[System.Enum.GetValues(typeof(Keys.Act)).Length];
        private readonly Image[] keyCells = new Image[System.Enum.GetValues(typeof(Keys.Act)).Length];
        private int waiting = -1;           // the action waiting for its new key
        private int waitingSince;           // frame: the click that started it is not the new key
        private bool releaseNextFrame;      // the key just pressed must not also do its job (C opening the charms)
        private float ignoreClicksUntil;    // a mouse button just bound: its release would click the cell under it

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Controls", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1500f, 860f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Settings", new Vector2(0f, 360f), new Vector2(600f, 100f), 64f)
                .fontStyle = FontStyles.Bold;
            volume = RuntimeUI.CreateVolumeSlider(panel.transform, new Vector2(500f, 345f), new Vector2(400f, 30f));
            CreateColumn(Fight, -365f);
            CreateColumn(Other, 365f);
            CreateRow(null, "Esc", "Pause. Always Esc", 365f, 265f - Other.Length * RowStep);
            RuntimeUI.CreateLabel(panel.transform, "Click a key, then press the new one (Esc cancels)\n<size=80%>In World, double jump, dash and climbing walls have to be found first</size>",
                new Vector2(0f, -278f), new Vector2(1400f, 70f), 27f);
            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(-480f, -355f), new Vector2(400f, 80f), () =>
            {
                Cancel();
                onBack();
            });
            RuntimeUI.CreateButton(panel.transform, "Reset keys", new Vector2(0f, -355f), new Vector2(400f, 80f), () =>
            {
                Cancel();
                Keys.ResetAll();
                Refresh();
            });
            // Shows "ภาษา: ไทย" in Thai: the label itself is translated.
            RuntimeUI.CreateButton(panel.transform, "Language: English", new Vector2(480f, -355f), new Vector2(400f, 80f), () =>
            {
                Cancel();
                Lang.Set(!Lang.Thai);
            });
            panel.SetActive(false);
        }

        private void CreateColumn((Keys.Act Act, string Action)[] rows, float x)
        {
            for (int i = 0; i < rows.Length; i++) CreateRow(rows[i].Act, null, rows[i].Action, x, 265f - i * RowStep);
        }

        // A key cell (a button, unless it is fixed) and what it does.
        private void CreateRow(Keys.Act? act, string fixedKey, string action, float x, float y)
        {
            Image cell;
            if (act.HasValue)
            {
                int index = (int)act.Value;
                Button button = RuntimeUI.CreateButton(panel.transform, "", new Vector2(x - 235f, y), new Vector2(230f, 48f), () => Listen(index));
                cell = button.GetComponent<Image>();
                keyLabels[index] = button.GetComponentInChildren<TextMeshProUGUI>();
                keyCells[index] = cell;
            }
            else
            {
                cell = RuntimeUI.CreatePanel(panel.transform, new Vector2(x - 235f, y), new Vector2(230f, 48f), KeyColor);
                TextMeshProUGUI label = RuntimeUI.CreateLabel(cell.transform, fixedKey, Vector2.zero, new Vector2(220f, 46f), 28f);
                label.color = RuntimeUI.DarkText;
                label.fontStyle = FontStyles.Bold;
            }
            RuntimeUI.CreateLabel(panel.transform, action, new Vector2(x + 115f, y), new Vector2(440f, 50f), 26f)
                .alignment = TextAlignmentOptions.Left;
        }

        private void Listen(int index)
        {
            if (Time.unscaledTime < ignoreClicksUntil) return;
            Cancel();
            waiting = index;
            waitingSince = Time.frameCount;
            Keys.Listening = true;
            keyLabels[index].text = "Press a key";
            keyCells[index].color = WaitingColor;
        }

        private void Update()
        {
            if (releaseNextFrame)
            {
                releaseNextFrame = false;
                Keys.Listening = false;
            }
            if (waiting < 0 || Time.frameCount == waitingSince) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cancel(true);
                return;
            }
            KeyCode key = Keys.Pressed();
            if (key == KeyCode.None) return;
            Keys.Set((Keys.Act)waiting, key);
            if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6) ignoreClicksUntil = Time.unscaledTime + 0.3f;
            Cancel(true);
        }

        // Stops waiting. After a key press Keys.Listening stays on until the next frame, so that key does nothing else.
        private void Cancel(bool byKey = false)
        {
            if (waiting >= 0 && byKey) releaseNextFrame = true;
            else if (!releaseNextFrame) Keys.Listening = false;
            waiting = -1;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < keyLabels.Length; i++)
            {
                if (keyLabels[i] == null) continue;
                keyLabels[i].text = Keys.Name((Keys.Act)i);
                keyCells[i].color = KeyColor;
            }
        }

        public void Open()
        {
            Refresh();
            volume.SetValueWithoutNotify(GameSettings.Volume); // the pause menu has a slider of its own
            panel.SetActive(true);
        }

        public void Close()
        {
            Cancel();
            panel.SetActive(false);
        }
    }
}
