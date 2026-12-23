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
            public TextMeshProUGUI Key;
            public Script.ManagerGame.Keys.Act Act;
        }
        private int shownKeys = -1; // Keys.Version the key labels were written for

        private GameObject root;
        private Slot[] slots;
        private TextMeshProUGUI coinsLabel;
        private TextMeshProUGUI boostLabel;
        private TextMeshProUGUI[] itemLabels;
        private GameObject victory;
        private GameObject message;
        private TextMeshProUGUI messageLabel;
        private float messageUntil;
        private const int DashSlot = 1;
        private GameObject combo;
        private TextMeshProUGUI comboLabel;
        private TextMeshProUGUI comboBonus;
        private RectTransform comboTimer;
        private int shownComboCount;
        private Script.PlayerAttack.Attack attack;
        private PlayerMovement movement;

        private static readonly Color HealthRed = new Color(0.8f, 0.12f, 0.1f);
        private static readonly Color HealthPulse = new Color(1f, 0.5f, 0.4f);
        private const float LowHealthFraction = 0.25f;
        private PlayerHealth health;
        private RectTransform healthFill;
        private RectTransform healthTrail;
        private UnityEngine.UI.Image healthFillImage;
        private TextMeshProUGUI healthLabel;
        private float shownHealth = 1f;
        private float trailHealth = 1f;
        private float trailDrainAt;
        private int labelHealth = -1;
        private int labelMaxHealth = -1;

        private Script.Enemy.EnemyRecieveDamage boss;
        private GameObject bossBar;
        private TextMeshProUGUI bossName;
        private RectTransform bossFill;
        private RectTransform bossTrail;
        private float shownBossHealth;
        private float bossTrailHealth;

        private static readonly Color FocusColor = new Color(0.45f, 1f, 0.9f);
        private PlayerFocus focus;
        private RectTransform focusFill;
        private UnityEngine.UI.Image focusFillImage;
        private TextMeshProUGUI focusHint;

        private void Awake()
        {
            attack = GetComponent<Script.PlayerAttack.Attack>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<PlayerHealth>();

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
            BuildCombo(root.transform);
            BuildHealthBar(root.transform);
            BuildBossBar(root.transform);
            BuildFocusBar(root.transform);

            victory = RuntimeUI.CreatePanel(root.transform, new Vector2(0f, 150f), new Vector2(720f, 140f), RuntimeUI.PanelTint).gameObject;
            RuntimeUI.CreateLabel(victory.transform, "Victory! Boss defeated", Vector2.zero, new Vector2(700f, 120f), 56f)
                .fontStyle = FontStyles.Bold;
            victory.SetActive(false);

            message = RuntimeUI.CreatePanel(root.transform, new Vector2(0f, 300f), new Vector2(760f, 150f), RuntimeUI.PanelTint).gameObject;
            messageLabel = RuntimeUI.CreateLabel(message.transform, "", Vector2.zero, new Vector2(740f, 130f), 50f);
            message.SetActive(false);
        }

        public bool HasMessage => message.activeSelf;

        public void ShowMessage(string text, float seconds = 5f)
        {
            if (message == null) return; // leaving a sign because the scene is being unloaded
            messageLabel.text = text;
            messageUntil = Time.time + seconds;
            message.SetActive(true);
        }

        private void Start()
        {
            // The scene's small HP slider is replaced by the HUD's bar (PlayerHealth still sets its value, hidden).
            if (health != null && health.healthSlider != null)
            {
                health.healthSlider.gameObject.SetActive(false);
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
            // Top right: along the bottom it hid the spike traps in the floor.
            RectTransform bar = RuntimeUI.CreateRect("Skills", parent, Vector2.zero, new Vector2(430f, 100f));
            Anchor(bar, Vector2.one, new Vector2(-16f, -16f));

            (Script.ManagerGame.Keys.Act key, string name, Func<(float, float)> cooldown, int unlockLevel)[] skills =
            {
                (Script.ManagerGame.Keys.Act.HeavySlash, "Heavy", () => attack != null ? attack.RightClickCooldown : default, 0),
                (Script.ManagerGame.Keys.Act.Dash, "Dash", () => movement != null ? movement.StrikeCooldown : default, 0),
                (Script.ManagerGame.Keys.Act.DoubleSlash, "Slash x2", () => attack != null ? attack.SlashCooldown : default, 0),
                (Script.ManagerGame.Keys.Act.Wave, "Wave", () => attack != null ? attack.WaveCooldown : default, 0),
            };

            slots = new Slot[skills.Length];
            for (int i = 0; i < skills.Length; i++)
            {
                Transform panel = RuntimeUI.CreatePanel(bar, new Vector2(-165f + i * 110f, 0f), new Vector2(100f, 100f), Color.white).transform;
                TextMeshProUGUI title = RuntimeUI.CreateLabel(panel, skills[i].name, new Vector2(0f, -12f), new Vector2(92f, 40f), 22f);
                TextMeshProUGUI key = RuntimeUI.CreateLabel(panel, "", new Vector2(-12f, 26f), new Vector2(70f, 30f), 24f);
                key.enableAutoSizing = true; // "L Shift" and the like
                key.fontSizeMin = 12f;
                key.fontSizeMax = 24f;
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
                slots[i] = new Slot { Shade = shade, Timer = timer, Cooldown = skills[i].cooldown, UnlockLevel = skills[i].unlockLevel, Key = key, Act = skills[i].key };
            }
        }

        private void BuildItems(Transform parent)
        {
            // Under the health and focus bars: along the bottom it hid the floor and its traps.
            // 560 wide: ends before the message box in the middle of the screen.
            RectTransform panel = (RectTransform)RuntimeUI.CreatePanel(parent, Vector2.zero, new Vector2(560f, 90f), RuntimeUI.PanelTint).transform;
            Anchor(panel, new Vector2(0f, 1f), new Vector2(16f, -206f));

            RuntimeUI.CreateIcon(panel, RuntimeUI.CoinIcon, new Vector2(-245f, 0f), 52f);
            coinsLabel = RuntimeUI.CreateLabel(panel, "", new Vector2(-160f, 0f), new Vector2(110f, 60f), 36f);
            coinsLabel.alignment = TextAlignmentOptions.Left;

            itemLabels = new TextMeshProUGUI[Inventory.Items.Length];
            for (int i = 0; i < itemLabels.Length; i++)
            {
                float x = -85f + i * 170f;
                RuntimeUI.CreateIcon(panel, RuntimeUI.ItemIcon((ItemType)i), new Vector2(x, 0f), 64f);
                itemLabels[i] = RuntimeUI.CreateLabel(panel, "", new Vector2(x + 85f, 0f), new Vector2(110f, 60f), 34f);
                itemLabels[i].alignment = TextAlignmentOptions.Left;
            }

            TextMeshProUGUI shopHint = RuntimeUI.CreateLabel(panel, "B  Shop", new Vector2(-200f, 65f), new Vector2(160f, 34f), 24f);
            shopHint.alignment = TextAlignmentOptions.Left;
            boostLabel = RuntimeUI.CreateLabel(panel, "", new Vector2(100f, 65f), new Vector2(360f, 34f), 26f);
            boostLabel.color = new Color(1f, 0.6f, 0.2f);
        }

        // Right side: "12 HITS", the reward bonus, and a bar for the time left to keep the combo going.
        private void BuildCombo(Transform parent)
        {
            RectTransform area = RuntimeUI.CreateRect("Combo", parent, Vector2.zero, new Vector2(340f, 150f));
            Anchor(area, new Vector2(1f, 0.5f), new Vector2(-40f, 120f));
            combo = area.gameObject;

            comboLabel = RuntimeUI.CreateLabel(area, "", new Vector2(0f, 35f), new Vector2(340f, 80f), 64f);
            comboLabel.fontStyle = FontStyles.Bold;
            comboLabel.color = new Color(1f, 0.6f, 0.2f);
            comboBonus = RuntimeUI.CreateLabel(area, "", new Vector2(0f, -18f), new Vector2(340f, 36f), 26f);

            UnityEngine.UI.Image bar = RuntimeUI.CreatePanel(area, new Vector2(0f, -55f), new Vector2(260f, 26f), RuntimeUI.PanelTint);
            RuntimeUI.SetStone(bar, RuntimeUI.PanelTint, 2f);
            RectTransform fillArea = RuntimeUI.CreateRect("Timer", bar.transform, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(fillArea, 6f);
            comboTimer = RuntimeUI.CreateRect("Fill", fillArea, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(comboTimer);
            comboTimer.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(1f, 0.6f, 0.2f);
            combo.SetActive(false);
        }

        private void UpdateCombo()
        {
            int count = Combo.Count;
            combo.SetActive(count >= 2);
            if (count < 2)
            {
                shownComboCount = 0;
                return;
            }

            if (count != shownComboCount)
            {
                shownComboCount = count;
                comboLabel.text = count + " HITS";
                comboBonus.text = "Coins x" + Combo.RewardMultiplier.ToString("0.00");
                comboLabel.transform.localScale = Vector3.one * 1.3f; // pop on every new hit
            }

            comboLabel.transform.localScale = Vector3.MoveTowards(comboLabel.transform.localScale, Vector3.one, 2f * Time.deltaTime);
            comboTimer.anchorMax = new Vector2(Combo.TimeLeft / Combo.Window, 1f);
        }

        // Top left: heart, stone frame, red fill with a pale "damage trail" behind it, and "85 / 120".
        private void BuildHealthBar(Transform parent)
        {
            RectTransform frame = (RectTransform)RuntimeUI.CreatePanel(parent, Vector2.zero, new Vector2(540f, 80f), RuntimeUI.PanelTint).transform;
            Anchor(frame, new Vector2(0f, 1f), new Vector2(16f, -16f));
            RuntimeUI.CreateIcon(frame, RuntimeUI.ItemIcon(ItemType.HealthPotion), new Vector2(-228f, 0f), 68f);

            UnityEngine.UI.Image trough = RuntimeUI.CreatePanel(frame, new Vector2(38f, 0f), new Vector2(440f, 48f), Color.white);
            RuntimeUI.SetStone(trough, new Color(0.3f, 0.24f, 0.24f), 2f);
            RectTransform bar = RuntimeUI.CreateRect("Bar", trough.transform, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(bar, 6f);

            healthTrail = CreateFill(bar, new Color(1f, 0.85f, 0.55f));
            healthFill = CreateFill(bar, HealthRed);
            healthFillImage = healthFill.GetComponent<UnityEngine.UI.Image>();
            RectTransform shine = CreateFill(healthFill, new Color(1f, 1f, 1f, 0.22f)); // glassy top edge
            shine.anchorMin = new Vector2(0f, 0.6f);
            shine.anchorMax = new Vector2(1f, 0.85f);

            healthLabel = RuntimeUI.CreateLabel(trough.transform, "", Vector2.zero, Vector2.zero, 28f);
            RuntimeUI.Stretch((RectTransform)healthLabel.transform);
            healthLabel.color = Color.white;
            healthLabel.fontStyle = FontStyles.Bold;
        }

        // Under the health bar: what slashes have filled, in as many parts as it can heal.
        private void BuildFocusBar(Transform parent)
        {
            focus = GetComponent<PlayerFocus>();
            UnityEngine.UI.Image trough = RuntimeUI.CreatePanel(parent, Vector2.zero, new Vector2(340f, 32f), Color.white);
            RuntimeUI.SetStone(trough, new Color(0.3f, 0.24f, 0.24f), 2f);
            Anchor((RectTransform)trough.transform, new Vector2(0f, 1f), new Vector2(84f, -100f));
            RectTransform bar = RuntimeUI.CreateRect("Bar", trough.transform, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(bar, 6f);
            focusFill = CreateFill(bar, FocusColor);
            focusFillImage = focusFill.GetComponent<UnityEngine.UI.Image>();
            for (int i = 1; i < PlayerFocus.Heals; i++)
            {
                RectTransform line = CreateFill(bar, RuntimeUI.DarkText);
                line.anchorMin = new Vector2((float)i / PlayerFocus.Heals, 0f);
                line.anchorMax = new Vector2((float)i / PlayerFocus.Heals, 1f);
                line.offsetMin = new Vector2(-2f, 0f);
                line.offsetMax = new Vector2(2f, 0f);
            }
            focusHint = RuntimeUI.CreateLabel(trough.transform, "Hold " + Script.ManagerGame.Keys.Name(Script.ManagerGame.Keys.Act.Heal) + " to heal", new Vector2(0f, -32f), new Vector2(340f, 30f), 24f);
        }

        private void UpdateFocusBar()
        {
            focusFill.anchorMax = new Vector2(focus.Energy, 1f);
            focusFillImage.color = focus.Ready ? FocusColor : FocusColor * new Color(0.65f, 0.65f, 0.65f, 1f);
            focusHint.enabled = focus.Ready;
        }

        // Top centre, between the player's own bar and the same room on the right, so it fits any screen shape.
        // Not at the bottom: boss rooms have their floor there.
        private void BuildBossBar(Transform parent)
        {
            UnityEngine.UI.Image trough = RuntimeUI.CreatePanel(parent, Vector2.zero, Vector2.zero, Color.white);
            RuntimeUI.SetStone(trough, new Color(0.3f, 0.24f, 0.24f), 2f);
            RectTransform frame = (RectTransform)trough.transform;
            frame.anchorMin = new Vector2(0f, 1f);
            frame.anchorMax = Vector2.one;
            frame.offsetMin = new Vector2(580f, -100f);
            frame.offsetMax = new Vector2(-580f, -62f);
            bossBar = frame.gameObject;

            RectTransform bar = RuntimeUI.CreateRect("Bar", frame, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(bar, 6f);
            bossTrail = CreateFill(bar, new Color(1f, 0.85f, 0.55f));
            bossFill = CreateFill(bar, HealthRed);
            bossName = RuntimeUI.CreateLabel(frame, "", new Vector2(0f, 44f), new Vector2(700f, 50f), 40f);
            bossName.fontStyle = FontStyles.Bold;
            bossBar.SetActive(false);
        }

        // Until that enemy is gone.
        public void ShowBoss(string title, Script.Enemy.EnemyRecieveDamage enemy)
        {
            boss = enemy;
            bossName.text = title;
            shownBossHealth = bossTrailHealth = 0f; // fills up while it roars
            bossBar.SetActive(true);
        }

        private void UpdateBossBar()
        {
            if (!bossBar.activeSelf) return;
            if (boss == null)
            {
                bossBar.SetActive(false);
                return;
            }

            float target = boss.health / boss.maxhealth;
            shownBossHealth = target < shownBossHealth ? target : Mathf.MoveTowards(shownBossHealth, target, 1.2f * Time.deltaTime);
            bossTrailHealth = Mathf.Max(shownBossHealth, Mathf.MoveTowards(bossTrailHealth, shownBossHealth, 0.1f * Time.deltaTime));
            bossFill.anchorMax = new Vector2(shownBossHealth, 1f);
            bossTrail.anchorMax = new Vector2(bossTrailHealth, 1f);
        }

        private static RectTransform CreateFill(Transform parent, Color color)
        {
            RectTransform fill = RuntimeUI.CreateRect("Fill", parent, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(fill);
            UnityEngine.UI.Image image = fill.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return fill;
        }

        private void UpdateHealthBar()
        {
            if (health == null) return;
            int current = Mathf.Max(0, health.CurrentHealth);
            int max = Mathf.Max(1, health.MaxHealth);
            float target = Mathf.Clamp01((float)current / max);

            // Damage: the red drops at once and the pale trail shows the lost chunk, then drains after a moment.
            // Healing: the red grows smoothly.
            if (target < shownHealth)
            {
                shownHealth = target;
                trailDrainAt = Time.time + 0.4f;
            }
            else
            {
                shownHealth = Mathf.MoveTowards(shownHealth, target, 1.5f * Time.deltaTime);
            }
            if (Time.time >= trailDrainAt) trailHealth = Mathf.MoveTowards(trailHealth, shownHealth, 0.8f * Time.deltaTime);
            trailHealth = Mathf.Max(trailHealth, shownHealth);

            healthFill.anchorMax = new Vector2(shownHealth, 1f);
            healthTrail.anchorMax = new Vector2(trailHealth, 1f);
            healthFill.gameObject.SetActive(shownHealth > 0f);
            healthTrail.gameObject.SetActive(trailHealth > 0f);

            // Low health: the fill pulses as a warning.
            bool low = current > 0 && target <= LowHealthFraction;
            healthFillImage.color = low ? Color.Lerp(HealthRed, HealthPulse, Mathf.PingPong(Time.time * 3f, 1f)) : HealthRed;

            if (current != labelHealth || max != labelMaxHealth)
            {
                labelHealth = current;
                labelMaxHealth = max;
                healthLabel.text = current + " / " + max;
            }
        }

        private void Update()
        {
            UpdateCombo();
            UpdateHealthBar();
            UpdateBossBar();
            UpdateFocusBar();
            ExperienceManager progress = ExperienceManager.Instance;

            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                (float left, float total) = slot.Cooldown();
                bool notFound = i == DashSlot && movement != null && !movement.DashUnlocked;
                bool locked = notFound;
                float fraction = locked ? 1f : total > 0f ? Mathf.Clamp01(left / total) : 0f;
                slot.Shade.gameObject.SetActive(fraction > 0f);
                slot.Shade.anchorMax = new Vector2(1f, fraction);
                slot.Timer.text = notFound ? "?" : left > 0f ? left.ToString("F1") : "";
            }

            if (shownKeys != Script.ManagerGame.Keys.Version) // changed in Controls while playing
            {
                shownKeys = Script.ManagerGame.Keys.Version;
                foreach (Slot slot in slots) slot.Key.text = Script.ManagerGame.Keys.Short(slot.Act);
                if (focusHint != null) focusHint.text = "Hold " + Script.ManagerGame.Keys.Name(Script.ManagerGame.Keys.Act.Heal) + " to heal";
            }
            coinsLabel.text = Inventory.Coins.ToString();
            for (int i = 0; i < itemLabels.Length; i++)
            {
                itemLabels[i].text = "x" + Inventory.Count((ItemType)i) + "  <size=70%>" + Script.ManagerGame.Keys.Name(Inventory.Items[i].UseKey) + "</size>";
            }

            float boost = attack != null ? attack.BoostTimeLeft : 0f;
            boostLabel.text = boost > 0f ? "Power x2   " + boost.ToString("F1") + "s" : "";
            victory.SetActive(progress != null && progress.GameWon);
            if (message.activeSelf && Time.time >= messageUntil) message.SetActive(false);
        }
    }
}
