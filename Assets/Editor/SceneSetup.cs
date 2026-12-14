using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Script.Enemy;
using Script.ManagerGame;
using Script.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.EditorTools
{
    // Tools > Devil's Deal > Setup Level Scenes
    // Goes through every level in Build Settings (not the Main Menu) and wires up what the scripts need:
    //   1. Game Over: a GameOverManager in the scene, linked to the player's PlayerHealth.
    //   2. Checkpoints: keeps ones you placed; otherwise turns the old Check1 markers into checkpoints,
    //      or places a few along the way from the player's start to the exit. Each gets a flag to see it.
    //   3. Enemies: Health Potion drop where none is set, 100 coins for the Devil boss.
    // Safe to run again: it only fills in what is missing. Each scene is saved.
    public static class SceneSetup
    {
        private const string GameOverPrefabPath = "Assets/Prefab/Canvas/GameOverManager.prefab";
        private const string PotionPrefabPath = "Assets/Prefab/Health_Full.prefab";
        private const string OldCheckpointPrefabPath = "Assets/Prefab/Check1.prefab";
        private const string FlagSpritePath = "Assets/Sprites/CheckpointFlag.png";
        private const int AutoCheckpointCount = 2;
        private const int GroundMask = (1 << 0) | (1 << 10) | (1 << 11); // Default, Ground, OneWayPlatform
        private static readonly Vector2 CheckpointTriggerSize = new Vector2(2f, 10f);
        private static readonly Color FlagColor = new Color(1f, 0.35f, 0.35f);

        [MenuItem("Tools/Devil's Deal/Setup Level Scenes")]
        public static void SetupLevelScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string startScene = SceneManager.GetActiveScene().path;
            StringBuilder report = new StringBuilder("Devil's Deal scene setup:\n");

            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            {
                if (!entry.enabled || SceneUtility.GetBuildIndexByScenePath(entry.path) <= 0)
                {
                    continue; // Main Menu: nothing to set up there
                }

                Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                List<string> changes = new List<string>();
                SetupGameOver(scene, changes);
                SetupCheckpoints(scene, changes);
                SetupEnemies(scene, changes);

                if (changes.Count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                report.AppendLine("• " + scene.name + ": " + (changes.Count > 0 ? string.Join(", ", changes) : "already set up"));
            }

            if (!string.IsNullOrEmpty(startScene))
            {
                EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
            }

            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("Setup Level Scenes", report.ToString(), "OK");
        }

        private static IEnumerable<T> FindInScene<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        }

        // ---------- 1. Game Over ----------

        private static void SetupGameOver(Scene scene, List<string> changes)
        {
            GameOver gameOver = FindInScene<GameOver>(scene).FirstOrDefault();
            if (gameOver == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPrefabPath);
                if (prefab == null)
                {
                    changes.Add("NO GameOverManager prefab at " + GameOverPrefabPath);
                    return;
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                gameOver = instance.GetComponentInChildren<GameOver>(true);
                changes.Add("added Game Over menu");
            }

            foreach (PlayerHealth health in FindInScene<PlayerHealth>(scene))
            {
                SerializedObject serialized = new SerializedObject(health);
                SerializedProperty link = serialized.FindProperty("gameOverManager");
                if (link.objectReferenceValue == null)
                {
                    link.objectReferenceValue = gameOver;
                    serialized.ApplyModifiedProperties();
                    changes.Add("linked Game Over to " + health.name);
                }
            }
        }

        // ---------- 2. Checkpoints ----------

        private static void SetupCheckpoints(Scene scene, List<string> changes)
        {
            List<Checkpoint> checkpoints = FindInScene<Checkpoint>(scene).ToList();
            bool created = false;

            if (checkpoints.Count == 0)
            {
                checkpoints = ConvertOldMarkers(scene);
                if (checkpoints.Count > 0)
                {
                    changes.Add("turned " + checkpoints.Count + " old Check1 marker(s) into checkpoints");
                }
                else
                {
                    checkpoints = PlaceAlongTheWay(scene);
                    changes.Add(checkpoints.Count > 0
                        ? "placed " + checkpoints.Count + " checkpoint(s) along the level (check their spots)"
                        : "NO checkpoints: couldn't find the player start, an exit or ground");
                }
                created = checkpoints.Count > 0;
            }

            // Numbers follow the way through the level (left to right), so "Checkpoint 1" is the first one reached.
            if (created)
            {
                float direction = LevelDirection(scene);
                List<Checkpoint> ordered = checkpoints.OrderBy(c => c.transform.position.x * direction).ToList();
                for (int i = 0; i < ordered.Count; i++)
                {
                    SerializedObject serialized = new SerializedObject(ordered[i]);
                    serialized.FindProperty("number").intValue = i + 1;
                    serialized.ApplyModifiedProperties();
                }
            }

            // A flag on every checkpoint (yours too) so it can be seen and turns green when reached.
            int flags = 0;
            foreach (Checkpoint checkpoint in checkpoints)
            {
                if (checkpoint.GetComponentInChildren<SpriteRenderer>(true) == null)
                {
                    AddFlag(scene, checkpoint.gameObject);
                    flags++;
                }
            }
            if (flags > 0) changes.Add("added " + flags + " checkpoint flag(s)");
        }

        // Level_3 has Check1 objects from an older checkpoint system whose script no longer exists.
        private static List<Checkpoint> ConvertOldMarkers(Scene scene)
        {
            GameObject oldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OldCheckpointPrefabPath);
            List<Checkpoint> converted = new List<Checkpoint>();
            if (oldPrefab == null) return converted;

            List<GameObject> markers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .Where(go => PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                             PrefabUtility.GetCorrespondingObjectFromSource(go) == oldPrefab)
                .ToList();

            foreach (GameObject marker in markers)
            {
                // Unpacked so the missing script can be removed (it can't be from a prefab instance).
                PrefabUtility.UnpackPrefabInstance(marker, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(marker);
                marker.name = "Checkpoint";
                converted.Add(MakeCheckpoint(marker));
            }
            return converted;
        }

        // Evenly spaced between the player's start and the exit (or the farthest enemy), dropped onto the ground.
        private static List<Checkpoint> PlaceAlongTheWay(Scene scene)
        {
            List<Checkpoint> placed = new List<Checkpoint>();
            PlayerMovement player = FindInScene<PlayerMovement>(scene).FirstOrDefault();
            if (player == null) return placed;

            Vector3 start = player.transform.position;
            NextScenes exit = FindInScene<NextScenes>(scene).FirstOrDefault();
            Vector3 end;
            if (exit != null)
            {
                end = exit.transform.position;
            }
            else
            {
                EnemyRecieveDamage farthest = FindInScene<EnemyRecieveDamage>(scene)
                    .OrderByDescending(e => Mathf.Abs(e.transform.position.x - start.x)).FirstOrDefault();
                if (farthest == null) return placed;
                end = farthest.transform.position;
            }

            Physics2D.SyncTransforms();
            for (int i = 1; i <= AutoCheckpointCount; i++)
            {
                float t = i / (float)(AutoCheckpointCount + 1);
                if (!FindGround(Mathf.Lerp(start.x, end.x, t), Mathf.Lerp(start.y, end.y, t), out Vector2 ground))
                {
                    continue;
                }

                GameObject go = new GameObject("Checkpoint " + i);
                SceneManager.MoveGameObjectToScene(go, scene);
                // Trigger stands on the ground; its centre is half its height up.
                go.transform.position = ground + new Vector2(0f, CheckpointTriggerSize.y / 2f);
                placed.Add(MakeCheckpoint(go));
            }
            return placed;
        }

        // Ground under (x, y): try a few spots nearby in case x is over a pit.
        private static bool FindGround(float x, float y, out Vector2 ground)
        {
            float[] offsets = { 0f, 2f, -2f, 4f, -4f, 7f, -7f };
            foreach (float offset in offsets)
            {
                Vector2 origin = new Vector2(x + offset, y + 6f);
                foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, 60f, GroundMask))
                {
                    // Skip triggers and anything the ray started inside (a wall or ceiling at the origin).
                    if (hit.collider.isTrigger || hit.fraction <= 0f) continue;
                    ground = hit.point;
                    return true;
                }
            }
            ground = default;
            return false;
        }

        private static Checkpoint MakeCheckpoint(GameObject go)
        {
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box == null) box = go.AddComponent<BoxCollider2D>(); // before Checkpoint: it requires a Collider2D
            box.isTrigger = true;
            box.offset = Vector2.zero;
            box.size = CheckpointTriggerSize; // tall, so walking or jumping past both count
            return go.AddComponent<Checkpoint>();
        }

        private static float LevelDirection(Scene scene)
        {
            PlayerMovement player = FindInScene<PlayerMovement>(scene).FirstOrDefault();
            NextScenes exit = FindInScene<NextScenes>(scene).FirstOrDefault();
            if (player == null || exit == null) return 1f;
            return exit.transform.position.x >= player.transform.position.x ? 1f : -1f;
        }

        private static void AddFlag(Scene scene, GameObject checkpoint)
        {
            GameObject flag = new GameObject("Flag");
            flag.transform.SetParent(checkpoint.transform, false);

            // Flag stands on the bottom of the trigger.
            BoxCollider2D box = checkpoint.GetComponent<BoxCollider2D>();
            float bottom = box != null ? box.offset.y - box.size.y / 2f : 0f;
            flag.transform.localPosition = new Vector3(0f, bottom + 2f, 0f); // sprite is 4 units tall, pivot centre

            SpriteRenderer sprite = flag.AddComponent<SpriteRenderer>();
            sprite.sprite = FlagSprite();
            sprite.color = FlagColor; // Checkpoint tints it green when reached

            // Same sorting layer as the player, just behind it, so the background never hides it.
            PlayerMovement player = FindInScene<PlayerMovement>(scene).FirstOrDefault();
            SpriteRenderer playerSprite = player != null ? player.GetComponent<SpriteRenderer>() : null;
            if (playerSprite != null)
            {
                sprite.sortingLayerID = playerSprite.sortingLayerID;
                sprite.sortingOrder = playerSprite.sortingOrder - 1;
            }
        }

        // A plain white pole + flag, made once; white so the checkpoint's tint shows its real colour.
        private static Sprite FlagSprite()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(FlagSpritePath);
            if (existing != null) return existing;

            const int width = 32, height = 64;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool pole = x >= 2 && x <= 4;
                    bool cloth = x > 4 && x <= 28 && y >= 40 && y <= 60 && (x - 4) <= (60 - y) * 1.3f + 4;
                    texture.SetPixel(x, y, pole ? new Color(0.85f, 0.85f, 0.85f) : cloth ? Color.white : clear);
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FlagSpritePath));
            File.WriteAllBytes(FlagSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(FlagSpritePath);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(FlagSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16f; // 2 x 4 units, about as tall as the player
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(FlagSpritePath);
        }

        // ---------- 3. Enemies ----------

        private static void SetupEnemies(Scene scene, List<string> changes)
        {
            GameObject potion = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPrefabPath);
            int drops = 0, bosses = 0;

            foreach (EnemyRecieveDamage enemy in FindInScene<EnemyRecieveDamage>(scene))
            {
                SerializedObject serialized = new SerializedObject(enemy);
                SerializedProperty drop = serialized.FindProperty("dropPrefab");
                if (drop.objectReferenceValue == null && potion != null)
                {
                    drop.objectReferenceValue = potion;
                    drops++;
                }

                SerializedProperty coins = serialized.FindProperty("coinAmount");
                if (enemy.name.StartsWith("Devil") && coins.intValue == 10)
                {
                    coins.intValue = 100;
                    bosses++;
                }

                serialized.ApplyModifiedProperties();
            }

            if (drops > 0) changes.Add(drops + " enemy(s) now drop Health Potions");
            if (bosses > 0) changes.Add("Devil gives 100 coins");
        }
    }
}
