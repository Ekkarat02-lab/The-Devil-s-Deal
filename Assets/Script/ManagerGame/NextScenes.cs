using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.ManagerGame
{
    public class NextScenes : MonoBehaviour
    {
        public string sceneName;
        private bool loading;

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!loading && other.CompareTag("Player") && !BossAlive())
            {
                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    Debug.LogError("Scene is not in Build Settings: " + sceneName, this);
                    return;
                }
                loading = true;
                StartCoroutine(LoadSceneGame(sceneName));
            }
        }

        private static bool BossAlive()
        {
            foreach (AIenemy enemy in FindObjectsByType<AIenemy>())
            {
                if (enemy.gameObject.name.StartsWith("Devil") && enemy.isActiveAndEnabled)
                    return true;
            }
            return false;
        }

        public IEnumerator LoadSceneGame(string sceneName)
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            loadOperation.allowSceneActivation = false;
            while (!loadOperation.isDone)
            {
                float progress = Mathf.Clamp01(loadOperation.progress / 0.9f);
                Debug.Log((progress * 100).ToString("n0") + "%");

                if (progress == 1f)
                {
                    loadOperation.allowSceneActivation = true;
                }

                yield return null;
            }
        }
    }
}
