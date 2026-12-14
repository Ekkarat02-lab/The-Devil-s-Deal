using System;
using Script.ManagerGame;
using TMPro;
using UnityEngine;

namespace Script.Player
{
    // Player HUD in the stone style: skill bar with cooldowns (bottom centre), coins and potions (bottom left)
    // and the victory banner. Built from code and added by PlayerHealth, so no scene needs editing.
    public class PlayerHUD : MonoBehaviour
    {
        private struct Slot
        {
            public RectTransform Shade;
            public TextMeshProUGUI Timer;
            public Func<(float left, float total)> Cooldown;
            public int UnlockLevel;
        }

        private GameObject root;
        private Slot[] slots;
        private TextMeshProUGUI levelLabel;
        private TextMeshProUGUI coinsLabel;
        private TextMeshProUGUI boostLabel;
        private TextMeshProUGUI[] itemLabels;
        private GameObject victory;
        private Script.PlayerAttack.Attack attack;
        private PlayerMovement movement;

        private void Awake()
        {
            attack = GetComponent<Script.PlayerAttack.Attack>();
            movement = GetComponent<PlayerMovement>();

            // Own root object: a canvas under the player would flip with it.
            root = new GameObject("PlayerHUD");
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1; // under the HP bar, Game Over screen and pause menu
            UnityEngine.UI.CanvasScaler scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // No GraphicRaycaster: the HUD only shows things and never takes clicks.

            BuildSkillBar(root.transform);
            BuildItems(root.transform);

            victory = RuntimeUI.CreatePanel(root.transform, new Vector2(0f, 150f), new Vector2(720f, 140f), RuntimeUI.PanelTint).gameObject;
            RuntimeUI.CreateLabel(victory.transform, "Victory! Boss defeated", Vector2.zero, new Vector2(700f, 120f), 56f)
                .fontStyle = FontStyles.Bold;
            victory.SetActive(false);
        }

        private void Start()
        {
            PlayerHealth health = GetComponent<PlayerHealth>();
            if (health != null && health.healthSlider != null)
            {
                RuntimeUI.StyleSlider(health.healthSlider, new Color(0.85f, 0.15f, 0.12f));
            }
            RuntimeUI.StyleDefaultButtons();
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root);
        }

        private static void Anchor(RectTransform rect, Vector2 corner, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
        }

        private void BuildSkillBar(Transform parent)
        {
            RectTransform bar = RuntimeUI.CreateRect("Skills", parent, new Vector2(0f, 20f), new Vector2(460f, 150f));
            Anchor(bar, new Vector2(0.5f, 0f), new Vector2(0f, 20f));
            levelLabel = RuntimeUI.CreateLabel(bar, "", new Vector2(0f, 55f), new Vector2(460f, 40f), 28f);

            (string key, string name, Func<(float, float)> cooldown, int unlockLevel)[] skills =
            {
                ("RMB", "Heavy", () => attack != null ? attack.RightClickCooldown : default, 2),
                ("1", "Dash", () => movement != null ? movement.StrikeCooldown : default, 0),
                ("2", "Slash x2", () => attack != null ? attack.SlashCooldown : default, 0),
                ("3", "Wave", () => attack != null ? attack.WaveCooldown : default, 0),
            };

            slots = new Slot[skills.Length];
            for (int i = 0; i < skills.Length; i++)
            {
                Transform panel = RuntimeUI.CreatePanel(bar, new Vector2(-165f + i * 110f, -15f), new Vector2(100f, 100f), Color.white).transform;
                TextMeshProUGUI title = RuntimeUI.CreateLabel(panel, skills[i].name, new Vector2(0f, -12f), new Vector2(92f, 40f), 22f);
                TextMeshProUGUI key = RuntimeUI.CreateLabel(panel, skills[i].key, new Vector2(-22f, 26f), new Vector2(50f, 30f), 24f);
                title.color = key.color = RuntimeUI.DarkText;
                title.fontStyle = key.fontStyle = FontStyles.Bold;

                RectTransform shadeArea = RuntimeUI.CreateRect("Cooldown", panel, Vector2.zero, Vector2.zero);
                RuntimeUI.Stretch(shadeArea, 6f);
                RectTransform shade = RuntimeUI.CreateRect("Shade", shadeArea, Vector2.zero, Vector2.zero);
                RuntimeUI.Stretch(shade);
                UnityEngine.UI.Image shadeImage = shade.gameObject.AddComponent<UnityEngine.UI.Image>();
                shadeImage.color = new Color(0f, 0f, 0f, 0.6f);
                shadeImage.raycastTarget = false;

                TextMeshProUGUI timer = RuntimeUI.CreateLabel(panel, "", Vector2.zero, new Vector2(96f, 60f), 34f);
                timer.fontStyle = FontStyles.Bold;
                slots[i] = new Slot { Shade = shade, Timer = timer, Cooldown = skills[i].cooldown, UnlockLevel = skills[i].unlockLevel };
            }
        }

        private void BuildItems(Transform parent)
        {
            RectTransform panel = (RectTransform)RuntimeUI.CreatePanel(parent, new Vector2(20f, 20f), new Vector2(600f, 90f), RuntimeUI.PanelTint).transform;
            Anchor(panel, Vector2.zero, new Vector2(20f, 20f));

            RuntimeUI.CreateIcon(panel, RuntimeUI.CoinIcon, new Vector2(-260f, 0f), 52f);
            coinsLabel = RuntimeUI.CreateLabel(panel, "", new Vector2(-170f, 0f), new Vector2(110f, 60f), 36f);
            coinsLabel.alignment = TextAlignmentOptions.Left;

            itemLabels = new TextMeshProUGUI[Inventory.Items.Length];
            for (int i = 0; i < itemLabels.Length; i++)
            {
                float x = -90f + i * 180f;
                RuntimeUI.CreateIcon(panel, RuntimeUI.ItemIcon((ItemType)i), new Vector2(x, 0f), 64f);
                itemLabels[i] = RuntimeUI.CreateLabel(panel, "", new Vector2(x + 90f, 0f), new Vector2(110f, 60f), 34f);
                itemLabels[i].alignment = TextAlignmentOptions.Left;
            }

            TextMeshProUGUI shopHint = RuntimeUI.CreateLabel(panel, "B  Shop", new Vector2(-220f, 65f), new Vector2(160f, 34f), 24f);
            shopHint.alignment = TextAlignmentOptions.Left;
            boostLabel = RuntimeUI.CreateLabel(panel, "", new Vector2(100f, 65f), new Vector2(360f, 34f), 26f);
            boostLabel.color = new Color(1f, 0.6f, 0.2f);
        }

        private void Update()
        {
            ExperienceManager progress = ExperienceManager.Instance;
            int level = progress != null ? progress.Level : 1;
            levelLabel.text = progress != null
                ? "Lv " + level + "    EXP " + progress.Experience + " / " + progress.ExperienceRequired : "";

            foreach (Slot slot in slots)
            {
                (float left, float total) = slot.Cooldown();
                bool locked = level < slot.UnlockLevel;
                float fraction = locked ? 1f : total > 0f ? Mathf.Clamp01(left / total) : 0f;
                slot.Shade.gameObject.SetActive(fraction > 0f);
                slot.Shade.anchorMax = new Vector2(1f, fraction);
                slot.Timer.text = locked ? "Lv " + slot.UnlockLevel : left > 0f ? left.ToString("F1") : "";
            }

            coinsLabel.text = Inventory.Coins.ToString();
            for (int i = 0; i < itemLabels.Length; i++)
            {
                itemLabels[i].text = "x" + Inventory.Count((ItemType)i) + "  <size=70%>" + Inventory.Items[i].UseKey + "</size>";
            }

            float boost = attack != null ? attack.BoostTimeLeft : 0f;
            boostLabel.text = boost > 0f ? "Power x2   " + boost.ToString("F1") + "s" : "";
            victory.SetActive(progress != null && progress.GameWon);
        }
    }
}
