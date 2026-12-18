using Script.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Main Menu → Boss Fight: which boss, the player's level, the mode and the charms (all of them, collected or not).
    public class BossSetup : MonoBehaviour
    {
        private static readonly Color Chosen = new Color(1f, 0.8f, 0.45f);

        private GameObject panel;
        private Button[] bossButtons;
        private Button[] modeButtons;
        private TextMeshProUGUI levelLabel;
        private TextMeshProUGUI description;
        private TextMeshProUGUI wornLabel;
        private CharmMenu charms;

        public bool IsOpen => panel != null && panel.activeSelf;

        public void Build(Transform canvas, CharmMenu charmMenu)
        {
            charms = charmMenu;
            RectTransform backdrop = RuntimeUI.CreateRect("Boss Setup", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
            panel = backdrop.gameObject;
            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1540f, 860f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Boss Fight", new Vector2(0f, 360f), new Vector2(1000f, 90f), 60f).fontStyle = FontStyles.Bold;

            RuntimeUI.CreateLabel(panel.transform, "Boss", new Vector2(0f, 290f), new Vector2(600f, 50f), 36f);
            bossButtons = new Button[BossFight.BossNames.Length];
            for (int i = 0; i < bossButtons.Length; i++)
            {
                int boss = i;
                bossButtons[i] = RuntimeUI.CreateButton(panel.transform, BossFight.BossNames[i], new Vector2((i - 1) * 380f, 225f), new Vector2(350f, 75f), () =>
                {
                    BossFight.Boss = boss;
                    Refresh();
                });
            }

            RuntimeUI.CreateLabel(panel.transform, "Level", new Vector2(0f, 150f), new Vector2(600f, 50f), 36f);
            RuntimeUI.CreateButton(panel.transform, "-", new Vector2(-200f, 90f), new Vector2(90f, 70f), () => ChangeLevel(-1));
            levelLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, 90f), new Vector2(280f, 70f), 40f);
            RuntimeUI.CreateButton(panel.transform, "+", new Vector2(200f, 90f), new Vector2(90f, 70f), () => ChangeLevel(1));

            RuntimeUI.CreateLabel(panel.transform, "Difficulty", new Vector2(0f, 15f), new Vector2(600f, 50f), 36f);
            modeButtons = new Button[Difficulty.All.Length];
            for (int i = 0; i < modeButtons.Length; i++)
            {
                Mode mode = (Mode)i;
                modeButtons[i] = RuntimeUI.CreateButton(panel.transform, Difficulty.All[i].Name, new Vector2((i - 2) * 290f, -50f), new Vector2(270f, 75f), () =>
                {
                    BossFight.Mode = mode;
                    Refresh();
                });
            }
            description = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, -115f), new Vector2(1400f, 50f), 28f);

            wornLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, -185f), new Vector2(1400f, 50f), 30f);
            RuntimeUI.CreateButton(panel.transform, "Choose Charms", new Vector2(0f, -255f), new Vector2(400f, 75f), () => charms.Open());

            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(-230f, -360f), new Vector2(400f, 80f), Close);
            RuntimeUI.CreateButton(panel.transform, "Fight", new Vector2(230f, -360f), new Vector2(400f, 80f), () =>
            {
                BossFight.Worn = Charms.WornBits;
                BossFight.Start();
            });
            panel.SetActive(false);
        }

        public void Open()
        {
            Charms.UnlockAll(); // for the charm list too; Close and the Main Menu put the collection back
            Charms.Wear(BossFight.Worn);
            Refresh();
            panel.SetActive(true);
        }

        private void Close()
        {
            Charms.Reset();
            panel.SetActive(false);
        }

        private void ChangeLevel(int by)
        {
            BossFight.Level = Mathf.Clamp(BossFight.Level + by, 1, BossFight.MaxLevel);
            Refresh();
        }

        // Also CharmMenu's Back.
        public void Refresh()
        {
            for (int i = 0; i < bossButtons.Length; i++) bossButtons[i].image.color = i == BossFight.Boss ? Chosen : Color.white;
            for (int i = 0; i < modeButtons.Length; i++) modeButtons[i].image.color = i == (int)BossFight.Mode ? Chosen : Color.white;
            levelLabel.text = "Level " + BossFight.Level;
            description.text = Difficulty.All[(int)BossFight.Mode].Description;
            string worn = "";
            for (int i = 0; i < Charms.All.Length; i++) if (Charms.IsWorn((CharmType)i)) worn += (worn == "" ? "" : ",  ") + Charms.All[i].Name;
            wornLabel.text = "Charms: " + (worn == "" ? "none" : worn) + "     <size=80%>(all " + Charms.All.Length + " to choose from)</size>";
        }
    }
}
