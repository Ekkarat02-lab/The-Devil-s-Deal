using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // An altar with one of the devil's contracts on it (Pacts). E reads it page by page like a villager's talk;
    // E on the last page signs, walking away refuses. Signed is for good.
    [RequireComponent(typeof(Collider2D))]
    public class DevilAltar : MonoBehaviour
    {
        [SerializeField] private Pacts.Kind pact;

        private const string Gold = "<color=#ffd36b>";
        private const string Red = "<color=#ff6b5a>";

        private PlayerHUD listener;
        private SpriteRenderer look;
        private int page = -1;
        private bool speaking;

        private void Awake() => look = GetComponentInChildren<SpriteRenderer>();

        private void Update()
        {
            if (look != null) look.color = Color.Lerp(new Color(0.75f, 0.2f, 0.25f), Color.white, Pacts.Has(pact) ? 0.15f : 0.5f + Mathf.Sin(Time.time * 3f) * 0.25f);
            if (listener == null || (PlayerHealth.instance != null && PlayerHealth.instance.CurrentHealth <= 0)) return; // the body lies there for a second

            if (Keys.Down(Keys.Act.Talk) && !PauseMenu.IsPaused) Next();
            else if (!speaking && !listener.HasMessage) Show();
        }

        private void Next()
        {
            if (Pacts.Has(pact)) return;
            if (page < 2) { page++; Show(); return; }

            Pacts.Sign(pact);
            WorldSave.Save();
            Script.Enemy.EnemyFx.Burst(look, listener.transform.position, Script.Enemy.EnemyFx.Soul, 40, 7f, 1.2f, -0.6f);
            SpriteFx.Play(SpriteFx.Kind.Void, listener.transform.position, 6f, look, listener.transform);
            Script.player.CameraFollow.Shake(0.35f, 0.5f);
            page = -1;
            Show();
        }

        private void Show()
        {
            speaking = true;
            (string name, string gift, string price) = Pacts.All[(int)pact];
            string text =
                Pacts.Has(pact) ? Red + name + "</color>\n<size=55%>Signed. It cannot be unsigned</size>\n<size=50%>" + Gold + gift + "</color>   " + Red + price + "</color></size>"
                : page < 0 ? "Devil's Altar\n<size=55%>E: read the contract</size>"
                : page == 0 ? "<size=68%>A contract lies on the altar. The ink is still wet</size>\n<size=45%>E: next</size>"
                : page == 1 ? Red + name + "</color>\n<size=58%>" + Gold + gift + "</color>\n" + Red + price + "</color></size>\n<size=45%>E: next</size>"
                : "<size=68%>Sign it in blood?</size>\n<size=50%>E: sign   Walk away: refuse</size>";
            listener.ShowMessage(text, float.PositiveInfinity);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || !other.TryGetComponent(out listener)) return;
            page = -1;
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
