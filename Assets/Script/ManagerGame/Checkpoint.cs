using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.ManagerGame
{
    // Put on an object with a trigger Collider2D and give each checkpoint in a level its own number (1, 2, 3...).
    // Every checkpoint the player touches is remembered; on death the Game Over menu offers a button for each,
    // and after the scene reloads the player starts at the chosen one.
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Shown as \"Checkpoint N\" in the Game Over menu. Use a different number for each checkpoint in the level.")]
        [SerializeField] private int number = 1;

        [Header("Feedback when reached")]
        [Tooltip("Tint for this object's sprites once reached (stays after a respawn)")]
        [SerializeField] private Color reachedColor = new Color(0.45f, 1f, 0.45f);
        [Tooltip("Optional: played the first time the player reaches this checkpoint")]
        [SerializeField] private AudioClip reachedSound;
        [SerializeField] private float popScale = 1.3f;
        [Tooltip("The floor around this flag is a safe zone: no damage, slow healing, and the shop opens there")]
        [SerializeField] private bool safeZone = true;

        // Static so it survives the scene reload done by the Game Over buttons.
        private static string savedScene;
        private static readonly SortedDictionary<int, Vector3> reached = new SortedDictionary<int, Vector3>();
        private static int selected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Going to another scene (next level, Main Menu) forgets the checkpoints; reloading the same scene keeps them.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != savedScene)
            {
                Clear();
            }

            // Potions placed in the level: remove the ones already picked up, remember where the rest started.
            // Ids come from the start position because a potion can be nudged before it is picked up.
            pickupIds.Clear();
            foreach (GameObject pickup in GameObject.FindGameObjectsWithTag("Health"))
            {
                if (pickup.scene != scene) continue;
                string id = SceneObjectId(pickup);
                if (removed.Contains(id)) Destroy(pickup);
                else pickupIds[pickup] = id;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) Reach(other.transform);
        }

        // Also when the player walks into this flag's SafeZone.
        public void Reach(Transform other)
        {
            if (savedScene != gameObject.scene.name)
            {
                // Not Clear(): enemies killed before this first checkpoint must stay dead after a respawn.
                reached.Clear();
                selected = 0;
                savedScene = gameObject.scene.name;
            }

            bool firstTime = !reached.ContainsKey(number);

            // The player's own position, not the checkpoint pivot, so it never respawns inside the ground.
            reached[number] = other.position;
            selected = number; // where a saved game continues
            bool saved = Script.World.WorldSave.Save();

            if (firstTime)
            {
                Script.World.SpriteFx.Play(Script.World.SpriteFx.Kind.Firework, (Vector2)transform.position + Vector2.up * 2f, 5f, GetComponentInChildren<SpriteRenderer>());
                if (saved && other.TryGetComponent(out Script.Player.PlayerHUD hud)) hud.ShowMessage("<size=60%>Progress saved</size>", 2f);
                ShowReached();
                StartCoroutine(Pop());
                if (reachedSound != null)
                {
                    AudioSource.PlayClipAtPoint(reachedSound, transform.position);
                }
            }
        }

        // After a respawn the scene is fresh, so re-tint the checkpoints already reached (quietly, no pop/sound).
        private void Start()
        {
            if (safeZone) gameObject.AddComponent<Script.World.SafeZone>();
            if (IsReached)
            {
                ShowReached();
            }
        }

        public int Number => number;

        public bool IsReached => savedScene == gameObject.scene.name && reached.ContainsKey(number);

        private void ShowReached()
        {
            foreach (SpriteRenderer spriteRenderer in GetComponentsInChildren<SpriteRenderer>())
            {
                spriteRenderer.color = reachedColor;
            }
        }

        private System.Collections.IEnumerator Pop()
        {
            Vector3 baseScale = transform.localScale;
            const float duration = 0.25f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                // Up and back down: sin goes 0 -> 1 -> 0 over the duration.
                transform.localScale = baseScale * Mathf.Lerp(1f, popScale, Mathf.Sin(t / duration * Mathf.PI));
                yield return null;
            }
            transform.localScale = baseScale;
        }

        // Numbers of the checkpoints reached in the current level, lowest first.
        public static IReadOnlyCollection<int> Reached =>
            savedScene == SceneManager.GetActiveScene().name ? reached.Keys : (IReadOnlyCollection<int>)System.Array.Empty<int>();

        // Not a checkpoint in the scene: where the player stood before walking into a boss room (BossArena), set when the
        // fight kills them. Restart, the Main Menu's Continue and the next launch then start there instead of checkpoints
        // away. The next checkpoint touched takes over again.
        public const int BossDoor = 0;

        public static void SetBossDoor(Vector3 position)
        {
            string scene = SceneManager.GetActiveScene().name;
            if (savedScene != scene)
            {
                reached.Clear();
                savedScene = scene;
            }
            reached[BossDoor] = position;
            selected = BossDoor;
        }

        // Call before reloading the scene; the player then starts at this checkpoint.
        public static void Select(int checkpointNumber)
        {
            selected = checkpointNumber;
        }

        // World_1's save (WorldSave).
        [System.Serializable]
        private class Progress
        {
            public int selected;
            public List<int> numbers;
            public List<Vector3> positions;
            public List<string> removed;
        }

        public static string ToJson() => JsonUtility.ToJson(new Progress
        {
            selected = selected,
            numbers = new List<int>(reached.Keys),
            positions = new List<Vector3>(reached.Values),
            removed = new List<string>(removed)
        });

        // Call before loading that scene.
        // null or empty json: the first visit, nothing done there yet.
        public static void Load(string sceneName, string json)
        {
            Clear();
            savedScene = sceneName; // even without a checkpoint reached, or the scene load would clear the rest
            if (string.IsNullOrEmpty(json)) return;
            Progress progress = JsonUtility.FromJson<Progress>(json);
            selected = progress.selected;
            for (int i = 0; i < progress.numbers.Count; i++) reached[progress.numbers[i]] = progress.positions[i];
            removed.UnionWith(progress.removed);
        }

        public static void Clear()
        {
            savedScene = null;
            reached.Clear();
            selected = 0;
            removed.Clear();
        }

        // Enemies killed and potions picked up in this level. Respawning at a checkpoint reloads the scene, which
        // brought them all back; they now stay gone until Restart, the next level or the Main Menu (all call Clear).
        private static readonly HashSet<string> removed = new HashSet<string>();
        private static readonly Dictionary<GameObject, string> pickupIds = new Dictionary<GameObject, string>();

        // Scene + name + position: the same for an object placed in the level every time the scene reloads.
        public static string SceneObjectId(GameObject sceneObject)
        {
            Vector3 position = sceneObject.transform.position;
            return sceneObject.scene.name + "/" + sceneObject.name + "/" +
                   position.x.ToString("F2") + "," + position.y.ToString("F2");
        }

        public static void RecordKill(string enemyId)
        {
            removed.Add(enemyId);
        }

        // Quests: how many recorded ids start with this (e.g. "World_1/Slime" = slimes killed).
        public static int CountRemoved(string prefix)
        {
            int count = 0;
            foreach (string id in removed) if (id.StartsWith(prefix)) count++;
            return count;
        }

        public static bool WasKilled(string enemyId)
        {
            return removed.Contains(enemyId);
        }

        // Enemy drops aren't in the list (spawned after load), so they are simply not remembered.
        public static void RecordPickup(GameObject pickup)
        {
            if (pickupIds.TryGetValue(pickup, out string id))
            {
                removed.Add(id);
            }
        }

        // False when there is no checkpoint to start at.
        public static bool MoveToSaved(Transform player)
        {
            if (savedScene != player.gameObject.scene.name || !reached.TryGetValue(selected, out Vector3 position))
            {
                return false;
            }

            // A save from before the map was rearranged: its spot is rock or another room now. Start at the flag
            // itself, or where the level starts when that flag is gone.
            if (selected != BossDoor)
            {
                Checkpoint flag = System.Array.Find(FindObjectsByType<Checkpoint>(FindObjectsSortMode.None), c => c.number == selected);
                if (flag == null) return false;
                if (Vector2.Distance(flag.transform.position, position) > 15f) position = flag.transform.position + Vector3.up * 2f;
            }

            Place(player, position);
            return true;
        }

        public static void Place(Transform player, Vector3 position)
        {
            player.position = position;
            if (player.TryGetComponent(out Script.Player.PlayerMovement movement)) movement.ForgetFall();

            // Snap the camera too, otherwise CameraFollow pans all the way from the level start.
            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.transform.position = new Vector3(position.x, position.y, camera.transform.position.z);
            }
        }
    }
}
