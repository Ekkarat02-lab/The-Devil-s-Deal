using System.Collections;
using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A gate to another world. Talk (E) next to it travels to targetScene and arrives at the gate there named targetGate;
    // each world keeps its own save (WorldSave.Travel). sealsNeeded: shut until that many seals are found (Quests, the keeper).
    // Without a target it is only where the player arrives (World_2's landing: the way back is past its boss).
    [RequireComponent(typeof(Collider2D))]
    public class SceneGate : MonoBehaviour
    {
        [SerializeField] private string gateName = "Gate";
        [SerializeField] private string targetScene;
        [SerializeField] private string targetGate;
        [Tooltip("Shown on the way: where it leads")]
        [SerializeField] private string destination;
        [SerializeField] private int sealsNeeded;
        [Tooltip("Said when it has no target")]
        [SerializeField] private string idleText = "The gate is cold";
        [SerializeField] private AudioClip sound;

        // Set before the scene loads: the gate the player comes out of.
        public static string ArriveAt;

        private static readonly Color Shut = new Color(0.35f, 0.35f, 0.4f);

        private SpriteRenderer look;
        private SpriteRenderer halo; // a larger violet copy behind it while it is open
        private PlayerHUD listener;
        private bool prompting;
        private bool leaving;

        private bool CanTravel => !string.IsNullOrEmpty(targetScene) && Quests.SealsFound >= sealsNeeded;

        private void Awake()
        {
            look = GetComponentInChildren<SpriteRenderer>();
            halo = new GameObject("Halo").AddComponent<SpriteRenderer>();
            halo.transform.SetParent(look.transform, false);
            halo.transform.localScale = Vector3.one * 1.2f;
            halo.transform.localPosition = new Vector3(0f, 0.2f * look.sprite.bounds.size.y * (look.sprite.pivot.y / look.sprite.rect.height - 0.5f), 0f); // grows around its middle
            halo.sprite = look.sprite;
            halo.sortingLayerID = look.sortingLayerID;
            halo.sortingOrder = look.sortingOrder - 1;

            // The claws were lost on the way through: wall jump is off until a pickup in the scene says otherwise, and World_2 has none.
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (gameObject.scene.name == WorldSave.SecondScene && player != null && player.TryGetComponent(out Script.player.CharacterController2D controller))
                controller.WallJumpUnlocked |= WorldSave.FoundInFirstWorld("Pickup - Climbing Claws");
        }

        private IEnumerator Start()
        {
            if (ArriveAt != gateName) yield break;
            ArriveAt = null;
            yield return null; // after the player was put at its checkpoint
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) yield break;
            Vector3 position = transform.position + new Vector3(2f, 2f, 0f); // beside it, not in it
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            Checkpoint.Place(player.transform, position);
            if (sound != null) AudioSource.PlayClipAtPoint(sound, transform.position);
            WorldSave.Save(); // Continue now comes back to this world
        }

        private void Update()
        {
            bool open = CanTravel;
            float glow = 0.8f + 0.2f * Mathf.Sin(Time.time * 3f);
            look.color = open ? Color.white : Shut;
            halo.enabled = open;
            halo.color = new Color(0.8f, 0.45f, 1f, 0.6f * glow);

            if (listener == null || leaving || (PlayerHealth.instance != null && PlayerHealth.instance.CurrentHealth <= 0)) return; // dying in the gate skipped Game Over
            if (Keys.Down(Keys.Act.Talk) && !PauseMenu.IsPaused && Time.timeScale > 0f && open) StartCoroutine(Leave());
            else if (!prompting && !listener.HasMessage) Prompt();
        }

        private void Prompt()
        {
            prompting = true;
            int found = Quests.SealsFound;
            string line = string.IsNullOrEmpty(targetScene) ? idleText
                : found < sealsNeeded ? $"Sealed: {found} / {sealsNeeded} seals. The old keeper nearby knows where they lie"
                : Keys.Name(Keys.Act.Talk) + ": travel to " + destination;
            listener.ShowMessage(gateName + "\n<size=55%>" + line + "</size>", float.PositiveInfinity);
        }

        private IEnumerator Leave()
        {
            leaving = true;
            if (sound != null) AudioSource.PlayClipAtPoint(sound, transform.position);
            listener.ShowMessage(destination, 1f);
            yield return new WaitForSeconds(0.6f);
            WorldSave.Travel(targetScene, targetGate);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || !other.TryGetComponent(out listener)) return;
            prompting = false;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (listener == null || !other.CompareTag("Player")) return;
            if (prompting) listener.ShowMessage("", 0f);
            prompting = false;
            listener = null;
        }
    }
}
