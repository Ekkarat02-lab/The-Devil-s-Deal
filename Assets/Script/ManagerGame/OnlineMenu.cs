using System;
using System.Collections.Generic;
using Script.World;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // The online database (Online), from the Main Menu: the player's account and when the save slot in play was last
    // saved here and there on the left (Online.Sync keeps the two in step by itself), the best times on the right.
    public class OnlineMenu : MonoBehaviour
    {
        private GameObject panel;
        private GameObject signedOut;
        private GameObject signedIn;
        private TextMeshProUGUI status;
        private TextMeshProUGUI saveInfo;
        private TMP_Text boardLabel;
        private TextMeshProUGUI countHeading;
        private TextMeshProUGUI players;
        private TextMeshProUGUI times;
        private TextMeshProUGUI counts;
        private int board; // 0 the world, then the bosses of Boss Fight

        private static readonly Vector2 ButtonSize = new Vector2(250f, 80f);

        public void Build(Transform canvas, UnityAction onBack)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Online", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1560f, 880f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Online", new Vector2(0f, 370f), new Vector2(800f, 100f), 64f).fontStyle = FontStyles.Bold;
            RuntimeUI.CreateButton(panel.transform, "Back", new Vector2(0f, -365f), new Vector2(400f, 80f), onBack);
            panel.SetActive(false);
            if (!Online.SetUp)
            {
                RuntimeUI.CreateLabel(panel.transform, "This copy of the game has no online database", Vector2.zero, new Vector2(1200f, 80f), 40f);
                return;
            }

            const float left = -390f, right = 390f;
            RuntimeUI.CreateLabel(panel.transform, "Account", new Vector2(left, 285f), new Vector2(700f, 60f), 44f);
            status = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(left, 215f), new Vector2(720f, 70f), 28f);

            signedOut = Group("Signed out");
            // Playing offline: back to the screen the game opens on (AskToSignIn).
            RuntimeUI.CreateButton(signedOut.transform, "Sign In", new Vector2(left, 85f), ButtonSize, () =>
            {
                Online.PlayOffline = false;
                SceneManager.LoadScene(0);
            });

            signedIn = Group("Signed in");
            saveInfo = RuntimeUI.CreateLabel(signedIn.transform, "", new Vector2(left, 85f), new Vector2(700f, 150f), 32f);
            RuntimeUI.CreateButton(signedIn.transform, "Sign Out", new Vector2(left, -60f), ButtonSize, () =>
            {
                Online.SignOut();
                SceneManager.LoadScene(0); // to the sign-in screen
            });

            RuntimeUI.CreateLabel(panel.transform, "Best Times", new Vector2(right, 285f), new Vector2(700f, 60f), 44f);
            boardLabel = RuntimeUI.CreateButton(panel.transform, "", new Vector2(right, 215f), new Vector2(520f, 70f), () =>
            {
                board = (board + 1) % (BossFight.BossNames.Length + 1);
                ShowBoard();
            }).GetComponentInChildren<TMP_Text>();
            RuntimeUI.CreateLabel(panel.transform, "Player", new Vector2(right - 150f, 150f), new Vector2(340f, 40f), 28f).alignment = TextAlignmentOptions.Left;
            RuntimeUI.CreateLabel(panel.transform, "Time", new Vector2(right + 115f, 150f), new Vector2(190f, 40f), 28f).alignment = TextAlignmentOptions.Right;
            countHeading = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(right + 265f, 150f), new Vector2(120f, 40f), 28f);
            countHeading.alignment = TextAlignmentOptions.Right;
            players = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(right - 150f, -85f), new Vector2(340f, 420f), 30f);
            times = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(right + 115f, -85f), new Vector2(190f, 420f), 30f);
            counts = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(right + 265f, -85f), new Vector2(120f, 420f), 30f);
            players.alignment = TextAlignmentOptions.TopLeft;
            times.alignment = counts.alignment = TextAlignmentOptions.TopRight;
            players.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private GameObject Group(string groupName)
        {
            RectTransform group = RuntimeUI.CreateRect(groupName, panel.transform, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(group);
            return group.gameObject;
        }

        public void Open()
        {
            panel.SetActive(true);
            if (Online.SetUp) Refresh();
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Refresh()
        {
            bool inside = Online.SignedIn;
            signedOut.SetActive(!inside);
            signedIn.SetActive(inside);
            status.text = inside ? "Signed in as " + Online.PlayerName : "Sign in to keep saves online and post times";
            if (inside)
            {
                Online.SubmitWorld();
                ShowSave();
            }
            ShowBoard();
        }

        // ---- account

        // What the game opens on until the player has an account on this machine: over the whole Main Menu, which
        // shows by itself once they are in. Playing offline is allowed: with no network nobody could play at all.
        public static void AskToSignIn(Transform canvas)
        {
            RectTransform screen = RuntimeUI.CreateRect("Sign In Screen", canvas, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(screen);
            screen.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.06f, 0.12f); // the Main Menu's own, nothing shows through
            RuntimeUI.CreateLabel(screen, "The Devil\u2019s Deal", new Vector2(0f, 300f), new Vector2(1200f, 130f), 96f).fontStyle = FontStyles.Bold;
            TextMeshProUGUI status = RuntimeUI.CreateLabel(screen, "Sign in or register to play", new Vector2(0f, 170f), new Vector2(1200f, 70f), 34f);
            TMP_InputField nameInput = RuntimeUI.CreateInput(screen, "Name", new Vector2(0f, 80f), new Vector2(520f, 70f), false);
            TMP_InputField passwordInput = RuntimeUI.CreateInput(screen, "Password", new Vector2(0f, -5f), new Vector2(520f, 70f), true);

            void Sign(bool register)
            {
                status.text = "Connecting...";
                Online.Sign(nameInput.text, passwordInput.text, register, problem =>
                {
                    if (screen == null) return; // the menu was left meanwhile
                    passwordInput.text = "";
                    if (problem != null)
                    {
                        status.text = problem;
                        return;
                    }
                    status.text = "Syncing saves...";
                    Online.Sync(replaced =>
                    {
                        if (screen == null) return;
                        if (replaced) SceneManager.LoadScene(0); // the menu's buttons are the fetched save's
                        else Destroy(screen.gameObject);
                    });
                });
            }

            RuntimeUI.CreateButton(screen, "Sign In", new Vector2(-135f, -100f), ButtonSize, () => Sign(false));
            RuntimeUI.CreateButton(screen, "Register", new Vector2(135f, -100f), ButtonSize, () => Sign(true));
            RuntimeUI.CreateButton(screen, "Play Offline", new Vector2(0f, -240f), ButtonSize, () =>
            {
                Online.PlayOffline = true;
                Destroy(screen.gameObject);
            });
        }

        // ---- the save slot in play

        private static string When(long at) =>
            at < 0 ? "?" : at == 0 ? "none" : DateTimeOffset.FromUnixTimeSeconds(at).LocalDateTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);

        private void ShowSave()
        {
            int slot = SaveData.Slot;
            saveInfo.text = "Save Slot " + slot + "\nHere: " + When(Online.SavedAt(slot)) + "\nOnline: ...";
            Online.OnlineSavedAt(slot, at =>
            {
                if (panel == null) return;
                saveInfo.text = "Save Slot " + slot + "\nHere: " + When(Online.SavedAt(slot)) + "\nOnline: " + When(at);
            });
        }

        // ---- best times

        private static string Clock(float seconds)
        {
            TimeSpan time = TimeSpan.FromSeconds(seconds);
            return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{time.Minutes}:{time:ss\\.ff}";
        }

        private void ShowBoard()
        {
            int shown = board;
            boardLabel.text = board == 0 ? "The World" : BossFight.BossNames[board - 1];
            countHeading.text = board == 0 ? "Deaths" : "Hits";
            players.text = "...";
            times.text = counts.text = "";
            Online.Best(board == 0 ? Online.WorldBoard : Online.BossBoard(board - 1), (List<Online.Score> best) =>
            {
                if (panel == null || shown != board) return; // another board was picked meanwhile
                players.text = best == null ? "No connection" : best.Count == 0 ? "No times yet" : "";
                if (best == null) return;
                for (int i = 0; i < best.Count; i++)
                {
                    // a name is another player's text: never markup
                    players.text += (i + 1) + ".  " + best[i].name.Replace("<", "") + "\n";
                    times.text += Clock(best[i].time) + "\n";
                    counts.text += best[i].deaths + "\n";
                }
            });
        }
    }
}
