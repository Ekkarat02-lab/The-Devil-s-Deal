using System;
using System.Linq;
using Script.ManagerGame;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Script.World
{
    // Shown by PauseMenu after the last boss (BossArena with Ends Game ticked): how the run went, then the menu or more exploring.
    public class EndScreen : MonoBehaviour
    {
        private GameObject panel;
        private TextMeshProUGUI values;
        private TextMeshProUGUI title;
        private TextMeshProUGUI names;
        private TextMeshProUGUI verdict;
        private GameObject toWorld;

        public void Build(Transform parent, UnityAction keepPlaying, UnityAction mainMenu)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("End", parent, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1000f, 760f), RuntimeUI.PanelTint);
            title = RuntimeUI.CreateLabel(panel.transform, "World cleared", new Vector2(0f, 280f), new Vector2(900f, 110f), 76f);
            title.fontStyle = FontStyles.Bold;
            verdict = RuntimeUI.CreateLabel(panel.transform, "Thank you for playing", new Vector2(0f, 195f), new Vector2(900f, 60f), 38f);

            names = RuntimeUI.CreateLabel(panel.transform, "Time\nDeaths\nRooms found\nPacts signed", new Vector2(-170f, 15f), new Vector2(340f, 260f), 44f);
            names.alignment = TextAlignmentOptions.Left;
            values = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(170f, 15f), new Vector2(340f, 260f), 44f);
            values.alignment = TextAlignmentOptions.Right;

            Vector2 buttonSize = new Vector2(400f, 80f);
            RuntimeUI.CreateButton(panel.transform, "Main Menu", new Vector2(0f, -170f), buttonSize, mainMenu);
            RuntimeUI.CreateButton(panel.transform, "Keep exploring", new Vector2(0f, -270f), buttonSize, keepPlaying);
            // After the last level: the way on is the connected world.
            toWorld = RuntimeUI.CreateButton(panel.transform, "Play the World", new Vector2(0f, 25f), buttonSize, () => SceneFade.Then(() =>
            {
                if (WorldSave.Exists) WorldSave.Continue();
                else WorldSave.StartNew();
            })).gameObject;
            panel.SetActive(false);
        }

        public void Open()
        {
            TimeSpan time = TimeSpan.FromSeconds(WorldSave.PlayTime);
            values.text = $"{(int)time.TotalHours}:{time:mm\\:ss}\n{WorldSave.Deaths}\n{CameraRoom.All.Count(room => room.Visited)} / {CameraRoom.All.Count}\n{Pacts.Count} / {Pacts.All.Length}";
            verdict.text = Pacts.Verdict; // what the contracts made of the one who got through
            Online.SubmitWorld();
            Show("World cleared", world: false);
        }

        // The last level is won.
        public void OpenLevels() => Show("All levels cleared", world: true);

        private void Show(string heading, bool world)
        {
            title.text = heading;
            names.gameObject.SetActive(!world);
            values.gameObject.SetActive(!world);
            toWorld.SetActive(world);
            panel.SetActive(true);
        }

        public void Close() => panel.SetActive(false);
    }
}
