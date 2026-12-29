using System.Collections;
using Script.ManagerGame;
using Script.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.World
{
    // What the Boss Fight setup (BossSetup, on the Main Menu) chose. Lives only while the game runs.
    public static class BossFight
    {
        public const string SceneName = "Boss Fight";
        public static readonly string[] Bosses = { "The Devil", "Guardian", "The Red Blade", "The Broodmother" }; // Boss.Title of each
        public static readonly string[] BossNames = { "The Devil", "The Guardian", "The Red Blade", "The Broodmother" };

        public static int Boss;
        public static Mode Mode = Mode.Normal;
        public static int Worn;
        public static bool Active;          // set on the way in; the Main Menu puts the charm collection back
        public static bool OpenSetupOnMenu; // "Change Boss" on the result screen

        public static void Start()
        {
            Active = true;
            SceneManager.LoadScene(SceneName);
        }
    }

    // The Boss Fight scene: World_1's three boss rooms and nothing else. Applies the chosen mode and charms,
    // puts the player in the chosen boss's arena (the fight starts as they land in it) and shows the result.
    [DefaultExecutionOrder(-200)] // mode and charms before the player's scripts read them
    public class BossFightMode : MonoBehaviour
    {
        private Boss boss;
        private float startedAt;
        private int hitsTaken;
        private int lastHealth;
        private PlayerHealth health;
        private GameObject result;

        private void Awake()
        {
            BossFight.Active = true;
            Checkpoint.Clear(); // every fight from the start: the boss killed last time is not "gone for this run"
            Inventory.Reset();
            Difficulty.Current = BossFight.Mode;
            Charms.UnlockAll(); // every charm can be worn here, collected or not
            Moves.UnlockAll();
            Charms.Wear(BossFight.Worn);
        }

        private IEnumerator Start()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player.TryGetComponent(out Script.player.CharacterController2D body)) body.DoubleJumpUnlocked = body.WallJumpUnlocked = true;
            if (player.TryGetComponent(out PlayerMovement move)) move.DashUnlocked = true;
            health = player.GetComponent<PlayerHealth>();

            BossArena arena = null;
            foreach (BossArena each in FindObjectsByType<BossArena>())
            {
                if (each.Boss != null && each.Boss.Title == BossFight.Bosses[BossFight.Boss]) arena = each;
                else if (each.Boss != null) each.Boss.gameObject.SetActive(false); // the others sleep, out of sight
            }
            boss = arena.Boss;

            // In on the side away from the boss, on the floor; the arena's trigger starts the fight.
            Bounds area = arena.GetComponent<Collider2D>().bounds;
            float x = boss.transform.position.x > area.center.x ? area.min.x + 4f : area.max.x - 4f;
            var solid = new ContactFilter2D { useTriggers = false };
            solid.SetLayerMask(LedgeCheck.DefaultGround);
            RaycastHit2D[] floor = new RaycastHit2D[4];
            Vector2 from = new Vector2(x, area.center.y);
            int count = Physics2D.Raycast(from, Vector2.down, solid, floor, area.size.y);
            float y = area.center.y;
            for (int i = 0; i < count; i++) if (floor[i].rigidbody == null || floor[i].rigidbody.gameObject != player) { y = floor[i].point.y + 2f; break; }
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(x, y);
            player.transform.position = rb.position;
            if (move != null) move.ForgetFall();
            Camera.main.transform.position = new Vector3(x, y, Camera.main.transform.position.z);

            yield return null;
            startedAt = Time.time;
            lastHealth = health.CurrentHealth;
        }

        private void Update()
        {
            if (startedAt <= 0f || result != null) return;
            if (health != null && health.CurrentHealth < lastHealth) hitsTaken++;
            if (health != null) lastHealth = health.CurrentHealth;
            if (boss == null && health != null && !health.IsDead) StartCoroutine(Won(Time.time - startedAt));
        }

        private IEnumerator Won(float seconds)
        {
            result = new GameObject("Boss Fight Result"); // also stops Update from coming here again
            yield return new WaitForSeconds(3f); // the win message and the boss's fall first
            if (health == null || health.IsDead) yield break;
            BuildResult(seconds);
            Online.Submit(Online.BossBoard(BossFight.Boss), seconds, hitsTaken);
            Time.timeScale = 0f;
        }

        private void BuildResult(float seconds)
        {
            Canvas canvas = result.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = result.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            result.AddComponent<GraphicRaycaster>();
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));

            RectTransform backdrop = RuntimeUI.CreateRect("Result", result.transform, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            RuntimeUI.CreatePanel(backdrop, Vector2.zero, new Vector2(1100f, 640f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(backdrop, "Victory", new Vector2(0f, 220f), new Vector2(800f, 110f), 80f).fontStyle = FontStyles.Bold;
            string worn = "";
            for (int i = 0; i < Charms.All.Length; i++) if (Charms.IsWorn((CharmType)i)) worn += (worn == "" ? "" : ", ") + Charms.All[i].Name;
            RuntimeUI.CreateLabel(backdrop, BossFight.BossNames[BossFight.Boss] + " defeated\n<size=75%>Time " + (int)(seconds / 60f) + ":" + ((int)seconds % 60).ToString("00")
                + "    Hits taken " + hitsTaken + "\n" + Difficulty.Name + "    " + (worn == "" ? "No charms" : worn) + "</size>",
                new Vector2(0f, 60f), new Vector2(1000f, 200f), 40f);
            RuntimeUI.CreateButton(backdrop, "Fight Again", new Vector2(-330f, -200f), new Vector2(300f, 80f), () => Leave(SceneManager.GetActiveScene().buildIndex, false));
            RuntimeUI.CreateButton(backdrop, "Change Boss", new Vector2(0f, -200f), new Vector2(300f, 80f), () => Leave(0, true));
            RuntimeUI.CreateButton(backdrop, "Main Menu", new Vector2(330f, -200f), new Vector2(300f, 80f), () => Leave(0, false));
        }

        private static void Leave(int scene, bool openSetup) => SceneFade.Then(() =>
        {
            Time.timeScale = 1f;
            BossFight.OpenSetupOnMenu = openSetup;
            SceneManager.LoadScene(scene);
        });
    }
}
