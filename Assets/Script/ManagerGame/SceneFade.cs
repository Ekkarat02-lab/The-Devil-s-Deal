using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Leaving for another scene: the screen darkens, the scene changes behind the black, the picture comes back.
    public class SceneFade : MonoBehaviour
    {
        private const float Out = 0.5f, In = 0.8f;
        private static SceneFade running;

        // load: whatever loads the next scene.
        public static void Then(Action load)
        {
            if (running != null) return; // a second click while it darkens
            Canvas canvas = new GameObject("Scene Fade").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // over every menu
            canvas.gameObject.AddComponent<GraphicRaycaster>(); // the black takes the clicks: no other button meanwhile
            DontDestroyOnLoad(canvas.gameObject);
            RectTransform whole = RuntimeUI.CreateRect("Black", canvas.transform, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(whole);
            Image black = whole.gameObject.AddComponent<Image>();
            black.color = Color.clear;
            running = canvas.gameObject.AddComponent<SceneFade>();
            running.StartCoroutine(running.Run(black, load));
        }

        private IEnumerator Run(Image black, Action load)
        {
            // Unscaled: a menu may have the game paused. A frame counts for 0.05 s at most: the one after a load is long.
            for (float t = 0f; t < Out; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                black.color = new Color(0f, 0f, 0f, t / Out);
                yield return null;
            }
            black.color = Color.black;

            Scene from = SceneManager.GetActiveScene();
            load();
            // LoadSceneAsync takes a few frames. Not for ever: a load that never came must not leave the screen black.
            for (float until = Time.realtimeSinceStartup + 10f; SceneManager.GetActiveScene() == from && Time.realtimeSinceStartup < until;) yield return null;
            yield return null;

            for (float t = 0f; t < In; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                black.color = new Color(0f, 0f, 0f, 1f - t / In);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
