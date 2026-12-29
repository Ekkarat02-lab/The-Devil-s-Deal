using Script.World;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Between a "new game" button on the Main Menu and the game: the mode, and the charms to start with
    // (any collected in an earlier run, see Charms). Continue skips it and keeps what the save was started with.
    public class GameSetup : MonoBehaviour
    {
        private static readonly Color Chosen = new Color(1f, 0.8f, 0.45f);

        private GameObject panel;
        private TextMeshProUGUI heading;
        private TextMeshProUGUI description;
        private TextMeshProUGUI wornLabel;
        private Button[] modeButtons;
        private CharmMenu charms;
        private UnityAction start;

        public void Build(Transform canvas, CharmMenu charmMenu)
        {
            charms = charmMenu;
            RectTransform backdrop = RuntimeUI.CreateRect("Setup", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1540f, 820f), RuntimeUI.PanelTint);
            heading = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, 330f), new Vector2(1000f, 90f), 60f);
            heading.fontStyle = FontStyles.Bold;

            RuntimeUI.CreateLabel(panel.transform, "Difficulty", new Vector2(0f, 245f), new Vector2(600f, 60f), 40f);
            modeButtons = new Button[Difficulty.All.Length];
            for (int i = 0; i < modeButtons.Length; i++)
            {
                Mode mode = (Mode)i;
                modeButtons[i] = RuntimeUI.CreateButton(panel.transform, Difficulty.All[i].Name, new Vector2((i - 2) * 290f, 165f),
                    new Vector2(270f, 80f), () =>
                    {
                        Difficulty.Current = mode;
                        Refresh();
                    });
            }
            description = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, 80f), new Vector2(1400f, 60f), 30f);

            RuntimeUI.CreateLabel(panel.transform, "Charms", new Vector2(0f, -10f), new Vector2(600f, 60f), 40f);
            wornLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, -75f), new Vector2(1400f, 60f), 30f);
            RuntimeUI.CreateButton(panel.transform, "Choose Charms", new Vector2(0f, -160f), new Vector2(400f, 80f), () => charms.Open());

            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(-230f, -300f), new Vector2(400f, 80f), () => panel.SetActive(false));
            RuntimeUI.CreateButton(panel.transform, "Start", new Vector2(230f, -300f), new Vector2(400f, 80f), Begin);
            panel.SetActive(false);
        }

        // onStart loads the game; the mode and charms are applied after it, over whatever it loaded from a save.
        public void Open(string title, UnityAction onStart)
        {
            heading.text = title;
            start = onStart;
            Refresh();
            panel.SetActive(true);
        }

        // CharmMenu's Back.
        public void Refresh()
        {
            for (int i = 0; i < modeButtons.Length; i++) modeButtons[i].image.color = i == (int)Difficulty.Current ? Chosen : Color.white;
            description.text = Difficulty.All[(int)Difficulty.Current].Description;

            string worn = "";
            for (int i = 0; i < Charms.All.Length; i++)
            {
                if (Charms.IsWorn((CharmType)i)) worn += (worn == "" ? "" : ",  ") + Charms.All[i].Name;
            }
            wornLabel.text = "Wearing: " + (worn == "" ? "nothing" : worn) + "     <size=80%>(collected " + Charms.CollectedCount + " / " + Charms.All.Length + ")</size>";
        }

        private void Begin()
        {
            SceneFade.Then(() =>
            {
                Mode mode = Difficulty.Current;
                Charms.SaveLoadout();
                start();
                Difficulty.Current = mode; // a level started from Level Select loads its old save first
                Charms.WearLoadout();
            });
        }
    }
}
