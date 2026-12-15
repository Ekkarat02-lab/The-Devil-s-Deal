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

        public void Build(Transform parent, UnityAction keepPlaying, UnityAction mainMenu)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("End", parent, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1000f, 760f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "World cleared", new Vector2(0f, 280f), new Vector2(900f, 110f), 76f)
                .fontStyle = FontStyles.Bold;
            RuntimeUI.CreateLabel(panel.transform, "Thank you for playing", new Vector2(0f, 195f), new Vector2(900f, 60f), 38f);

            TextMeshProUGUI names = RuntimeUI.CreateLabel(panel.transform, "Time\nDeaths\nRooms found", new Vector2(-170f, 25f), new Vector2(340f, 220f), 46f);
            names.alignment = TextAlignmentOptions.Left;
            values = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(170f, 25f), new Vector2(340f, 220f), 46f);
            values.alignment = TextAlignmentOptions.Right;

            Vector2 buttonSize = new Vector2(400f, 80f);
            RuntimeUI.CreateButton(panel.transform, "Main Menu", new Vector2(0f, -170f), buttonSize, mainMenu);
            RuntimeUI.CreateButton(panel.transform, "Keep exploring", new Vector2(0f, -270f), buttonSize, keepPlaying);
            panel.SetActive(false);
        }

        public void Open()
        {
            TimeSpan time = TimeSpan.FromSeconds(WorldSave.PlayTime);
            values.text = $"{(int)time.TotalHours}:{time:mm\\:ss}\n{WorldSave.Deaths}\n{CameraRoom.All.Count(room => room.Visited)} / {CameraRoom.All.Count}";
            panel.SetActive(true);
        }

        public void Close() => panel.SetActive(false);
    }
}
