using System.Collections;
using Script.ManagerGame;
using Script.player;
using Script.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.World
{
    // Cutscenes in the game world: black bars, the camera on whoever speaks, one line at a time.
    // Talk (E) or a click shows the next line (or the whole line while it is still being written), Jump (Space) or Skip skips the rest.
    // With Auto on (a button, remembered), each line goes on by itself once there was time to read it.
    // The player stands still meanwhile, and so does every enemy (frozen in place, blind to the player); Esc still pauses.
    public class Cutscene : MonoBehaviour
    {
        public struct Line
        {
            public Transform look; // the camera follows this; null keeps it where it is
            public string speaker; // empty: a narrator
            public string text;
            public Line(Transform look, string speaker, string text) { this.look = look; this.speaker = speaker; this.text = text; }
        }

        private const float BarHeight = 200f;
        private const float LettersPerSecond = 45f;
        private const string AutoKey = "cutscene.auto";

        private static bool Auto
        {
            get => PlayerPrefs.GetInt(AutoKey, 0) == 1;
            set => PlayerPrefs.SetInt(AutoKey, value ? 1 : 0);
        }

        private static string AutoText => Auto ? "Auto: On" : "Auto: Off";

        // Seconds a whole line stays before Auto moves on: a moment, and a little more for a long line.
        private static float ReadTime(string line) => 1.2f + line.Length * 0.04f;

        private static GameObject current; // destroyed with the scene, so a cutscene cut off by leaving never sticks
        public static bool Playing => current != null;

        // Set by WorldSave.StartNew: a new World game opens with the intro.
        public static bool IntroNext;

        [RuntimeInitializeOnLoadMethod]
        private static void Hook() => SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (!IntroNext || scene.name != WorldSave.SceneName) return;
            IntroNext = false;
            new GameObject("Intro").AddComponent<Cutscene>().StartCoroutine(Intro());
        };

        private static IEnumerator Intro()
        {
            yield return null; // the player and the camera start first
            Transform player = PlayerHealth.instance != null ? PlayerHealth.instance.transform : null;
            yield return Play(
                new Line(player, "", "Long ago, a dying knight made a deal with the Devil."),
                new Line(player, "", "One more life. And in return... the throne of the Red Blade."),
                new Line(player, "The Devil", "Wake up, little knight. You owe me a kingdom."),
                new Line(player, "The Devil", "The Red Blade sits on my throne. Climb out of these caves, and take it back."));
        }

        // Before a fight, the first time only: the boss has a word with the player.
        public static IEnumerator BossIntro(Boss boss)
        {
            Transform at = boss.transform;
            string name = boss.Title;
            switch (name)
            {
                case "The Devil":
                    return Play(new Line(at, name, "Did you think I would just sit and wait for my kingdom?"),
                        new Line(at, name, "Come. Show me the knight I paid for."));
                case "The Broodmother":
                    return Play(new Line(at, name, "Fresh meat, wandering into my nest..."),
                        new Line(at, name, "My children have not eaten in a hundred years. Neither have I."));
                case "Cerberus":
                    return Play(new Line(at, name, "Another soul come down to pay the Devil's debt..."),
                        new Line(at, name, "Three heads. Three hungers. None leave the Depths past me."));
                case "Guardian":
                    return Play(new Line(at, name, "...The throne is sealed. I am the seal."),
                        new Line(at, name, "Turn back, or sleep here with me."));
                case "The Red Blade":
                    return Play(new Line(at, name, "Another puppet of the Devil. I have cut down a hundred like you."),
                        new Line(at, name, "Kneel, and I will make it quick."));
                default:
                    return Play(new Line(at, name, "You should not have come here."));
            }
        }

        public static IEnumerator Ending()
        {
            Transform player = PlayerHealth.instance != null ? PlayerHealth.instance.transform : null;
            return Play(
                new Line(player, "", "The Red Blade falls. Its crown rolls to your feet."),
                new Line(player, "The Devil", "Well done, little knight. The throne is mine again."),
                new Line(player, "The Devil", "And you are free... for now."));
        }

        // Yield on it: it ends when the last line is read or the rest is skipped.
        public static IEnumerator Play(params Line[] lines)
        {
            if (Playing) yield break;
            current = new GameObject("Cutscene");
            PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
            Behaviour[] held = { FindFirstObjectByType<PlayerFocus>(), FindFirstObjectByType<PlayerItems>() };
            foreach (Behaviour behaviour in held) if (behaviour != null) behaviour.enabled = false; // focus would undo Rooted (also as it is turned off)
            if (movement != null) movement.Rooted = true; // no walking, jumping, dashing or attacking
            var frozen = new System.Collections.Generic.List<Rigidbody2D>();
            var stopped = new System.Collections.Generic.List<(Animator animator, float speed)>();
            foreach (Script.Enemy.EnemyRecieveDamage enemy in FindObjectsByType<Script.Enemy.EnemyRecieveDamage>(FindObjectsSortMode.None))
            {
                if (enemy.TryGetComponent(out Rigidbody2D body) && body.simulated)
                {
                    body.simulated = false; // no walking, falling or bumping into the player
                    frozen.Add(body);
                }
                foreach (Animator animator in enemy.GetComponentsInChildren<Animator>())
                {
                    stopped.Add((animator, animator.speed));
                    animator.speed = 0f; // not walking on the spot
                }
            }
            CameraFollow follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            Transform followed = follow != null ? follow.target : null;

            bool clickedNext = false, clickedSkip = false;
            Build(out RectTransform top, out RectTransform bottom, out TextMeshProUGUI speaker, out TextMeshProUGUI text,
                () => clickedNext = true, () => clickedSkip = true);
            yield return Bars(top, bottom, 0f, 1f);

            bool skipped = false;
            foreach (Line line in lines)
            {
                if (follow != null && line.look != null) follow.target = line.look;
                speaker.text = line.speaker;
                text.text = line.text;
                text.fontStyle = line.speaker == "" ? FontStyles.Italic : FontStyles.Normal;
                text.maxVisibleCharacters = 0;
                float shown = 0f, read = 0f;
                while (true)
                {
                    yield return null;
                    if (current == null) yield break; // left the scene
                    if (PauseMenu.IsPaused) continue;
                    if (Keys.Down(Keys.Act.Jump) || clickedSkip) { skipped = true; break; }
                    bool next = Keys.Down(Keys.Act.Talk) || clickedNext;
                    clickedNext = false;
                    int length = Lang.T(line.text).Length; // Thai is not as long as the English it replaces
                    if (shown < length)
                    {
                        shown = next ? length : shown + LettersPerSecond * Time.deltaTime;
                        text.maxVisibleCharacters = (int)shown;
                    }
                    else if (next || Auto && (read += Time.deltaTime) >= ReadTime(line.text)) break;
                }
                if (skipped) break;
            }

            text.text = speaker.text = "";
            if (follow != null) follow.target = followed;
            yield return Bars(top, bottom, 1f, 0f);
            yield return null; // the Space that skipped must not also jump
            Destroy(current);
            foreach (Rigidbody2D body in frozen) if (body != null) body.simulated = true;
            foreach ((Animator animator, float speed) in stopped) if (animator != null) animator.speed = speed;
            if (movement != null) movement.Rooted = false;
            foreach (Behaviour behaviour in held) if (behaviour != null) behaviour.enabled = true;
        }

        private static IEnumerator Bars(RectTransform top, RectTransform bottom, float from, float to)
        {
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                if (top == null) yield break;
                float height = Mathf.SmoothStep(from, to, t / 0.4f) * BarHeight;
                top.sizeDelta = bottom.sizeDelta = new Vector2(0f, height);
                yield return null;
            }
            if (top != null) top.sizeDelta = bottom.sizeDelta = new Vector2(0f, to * BarHeight);
        }

        private static void Build(out RectTransform top, out RectTransform bottom, out TextMeshProUGUI speaker, out TextMeshProUGUI text,
            UnityEngine.Events.UnityAction next, UnityEngine.Events.UnityAction skip)
        {
            Canvas canvas = current.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // over the HUD, under the pause menu
            CanvasScaler scaler = current.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            current.AddComponent<GraphicRaycaster>(); // or no click reaches Next, Skip or Auto

            top = Bar(1f);
            bottom = Bar(0f);
            speaker = RuntimeUI.CreateLabel(bottom, "", new Vector2(0f, 150f), new Vector2(1400f, 56f), 42f);
            speaker.fontStyle = FontStyles.Bold;
            speaker.color = new Color(1f, 0.45f, 0.35f);
            speaker.rectTransform.anchorMin = speaker.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            text = RuntimeUI.CreateLabel(bottom, "", new Vector2(0f, 85f), new Vector2(1500f, 90f), 38f);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            TextMeshProUGUI hint = RuntimeUI.CreateLabel(bottom, Keys.Name(Keys.Act.Talk) + "  next      " + Keys.Name(Keys.Act.Jump) + "  skip", new Vector2(-30f, 12f), new Vector2(500f, 34f), 22f);
            hint.alignment = TextAlignmentOptions.Right;
            hint.color = new Color(1f, 1f, 1f, 0.5f);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = new Vector2(1f, 0f);

            // Clicks: anywhere for the next line, the Skip button for the rest.
            RuntimeUI.EnsureEventSystem();
            RectTransform anywhere = RuntimeUI.CreateRect("Next", current.transform, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(anywhere);
            anywhere.gameObject.AddComponent<Image>().color = Color.clear;
            anywhere.gameObject.AddComponent<Button>().onClick.AddListener(next);
            Button skipButton = RuntimeUI.CreateButton(current.transform, "Skip", new Vector2(-110f, -60f), new Vector2(160f, 60f), skip);
            RectTransform corner = (RectTransform)skipButton.transform;
            corner.anchorMin = corner.anchorMax = new Vector2(1f, 1f);
            TMP_Text autoLabel = null;
            Button autoButton = RuntimeUI.CreateButton(current.transform, AutoText, new Vector2(-310f, -60f), new Vector2(210f, 60f), () =>
            {
                Auto = !Auto;
                autoLabel.text = AutoText;
            });
            autoLabel = autoButton.GetComponentInChildren<TMP_Text>();
            corner = (RectTransform)autoButton.transform;
            corner.anchorMin = corner.anchorMax = new Vector2(1f, 1f);
        }

        // A black bar along the top (edge 1) or the bottom (edge 0), as high as sizeDelta.y.
        private static RectTransform Bar(float edge)
        {
            RectTransform bar = RuntimeUI.CreateRect("Bar", current.transform, Vector2.zero, Vector2.zero);
            bar.anchorMin = new Vector2(0f, edge);
            bar.anchorMax = new Vector2(1f, edge);
            bar.pivot = new Vector2(0.5f, edge);
            bar.gameObject.AddComponent<Image>().color = Color.black;
            return bar;
        }
    }
}
