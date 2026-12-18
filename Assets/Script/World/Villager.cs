using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // Someone to talk to: E starts and turns the page, in the HUD's message window like the signs.
    // (Level_1's Dialogue needs a window and an indicator built in the scene for every speaker.)
    [RequireComponent(typeof(Collider2D))]
    public class Villager : MonoBehaviour
    {
        [SerializeField] private string speaker;
        [Tooltip("About 75 letters fit on a page")]
        [TextArea] [SerializeField] private string[] lines;
        [SerializeField] private Quests.Kind quest;

        private string[] pages; // lines, then what the quest has to say now

        private SpriteRenderer look;
        private Vector3 lookScale;
        private PlayerHUD listener;
        private int line = -1;
        private bool speaking;

        private void Awake()
        {
            look = GetComponentInChildren<SpriteRenderer>();
            lookScale = look.transform.localScale;
        }

        private void Update()
        {
            look.transform.localScale = Vector3.Scale(lookScale, new Vector3(1f, 1f + Mathf.Sin(Time.time * 2.5f) * 0.02f, 1f)); // breathes
            if (listener == null) return;

            look.flipX = listener.transform.position.x > transform.position.x; // the picture looks left
            if (Input.GetKeyDown(KeyCode.E) && !PauseMenu.IsPaused) NextLine();
            else if (!speaking && !listener.HasMessage) Show(); // not over what a pickup next to them just said
        }

        private void NextLine()
        {
            if (line < 0) pages = Concat(Quests.Talk(quest), lines); // a new talk: the quest first, it may have moved on
            line = line + 1 < pages.Length ? line + 1 : -1;
            Show();
        }

        private void Show()
        {
            speaking = true;
            listener.ShowMessage(line < 0
                ? speaker + "\n<size=55%>E: talk</size>"
                : "<size=68%>" + pages[line] + "</size>\n<size=45%>" + speaker + "   " + (line + 1) + " / " + pages.Length + "   E: " + (line + 1 < pages.Length ? "next" : "bye") + "</size>",
                float.PositiveInfinity);
        }

        private static string[] Concat(string[] a, string[] b)
        {
            string[] all = new string[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || !other.TryGetComponent(out listener)) return;
            line = -1;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (listener == null || !other.CompareTag("Player")) return;
            if (speaking) listener.ShowMessage("", 0f);
            speaking = false;
            listener = null;
        }
    }
}
