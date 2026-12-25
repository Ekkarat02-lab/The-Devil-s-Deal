using System.Collections.Generic;
using UnityEngine;

namespace Script.World
{
    // The pixel effect sheets in Resources/Fx (six frames each): played once at a spot, then gone.
    // Also the gems in Resources/Gems, which keep turning for as long as their object lives (Loop),
    // and what is placed in a scene with its frames set there: flames, glinting ore, swaying grass.
    public class SpriteFx : MonoBehaviour
    {
        public enum Kind { Explosion, Fire, Lightning, Holy, Void, Water, Wind, Firework, Spark }

        private static readonly string[] Sheets =
        {
            "Explosion_03_Lite", "FireFlamme_Lite", "ElectricLighting1_Lite", "HolyCross_Lite",
            "VoidShield_Lite", "WaterWave_Lite", "WindGround_Lite", "FireWork_002_Lite", "Spark"
        };
        private static readonly Dictionary<string, Sprite[]> gems = new Dictionary<string, Sprite[]>();
        private static readonly Sprite[][] loaded = new Sprite[Sheets.Length][];
        private const float FramesPerSecond = 14f;

        [SerializeField] private Sprite[] frames;
        [SerializeField] private SpriteRenderer look;
        [SerializeField] private bool loop;
        [SerializeField] private float framesPerSecond = FramesPerSecond;
        private float start;

        private void Awake()
        {
            if (loop) start = Time.time - Random.value * 10f; // placed in a scene: not all in step
        }

        // A sheet's slices, or the pictures of a folder, in the order of their names.
        private static Sprite[] Frames(string path)
        {
            Sprite[] frames = Resources.LoadAll<Sprite>(path);
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            return frames;
        }

        // size: height in world units. over: drawn just above this renderer. follow: stays on it (the player).
        public static SpriteRenderer Play(Kind kind, Vector2 at, float size, Renderer over = null, Transform follow = null)
        {
            Sprite[] frames = loaded[(int)kind];
            if (frames == null) frames = loaded[(int)kind] = Frames("Fx/" + Sheets[(int)kind]);

            SpriteFx effect = new GameObject("Fx " + kind).AddComponent<SpriteFx>();
            effect.look = effect.gameObject.AddComponent<SpriteRenderer>();
            effect.frames = frames;
            effect.start = Time.time;
            effect.transform.position = at;
            if (frames.Length > 0)
            {
                effect.look.sprite = frames[0];
                effect.transform.localScale = Vector3.one * (size / frames[0].bounds.size.y);
            }
            if (follow != null) effect.transform.SetParent(follow, true);
            effect.look.sortingLayerName = "ObjFront";
            if (over != null)
            {
                effect.look.sortingLayerID = over.sortingLayerID;
                effect.look.sortingOrder = over.sortingOrder + 3;
            }
            return effect.look;
        }

        // look becomes the gem in Resources/Gems/<gem>, centred where its picture was.
        // height: in world units; 0 for as tall as that picture (some have wide empty margins).
        public static void Loop(SpriteRenderer look, string gem, float height = 0f)
        {
            if (!gems.TryGetValue(gem, out Sprite[] frames)) gems[gem] = frames = Frames("Gems/" + gem);
            if (look == null || frames.Length == 0) return;
            Vector3 centre = look.bounds.center;
            if (height <= 0f) height = look.bounds.size.y;
            look.sprite = frames[0];
            if (height > 0f && look.bounds.size.y > 0f) look.transform.localScale *= height / look.bounds.size.y;
            look.transform.position += centre - look.bounds.center;
            SpriteFx turning = look.gameObject.AddComponent<SpriteFx>();
            turning.look = look;
            turning.frames = frames;
            turning.loop = true;
            turning.start = Time.time - Random.value * 10f; // not all in step
        }

        private void Update()
        {
            int frame = (int)((Time.time - start) * framesPerSecond);
            if (loop)
            {
                if (frames.Length > 0) look.sprite = frames[frame % frames.Length];
            }
            else if (frame >= frames.Length) Destroy(gameObject);
            else look.sprite = frames[frame];
        }
    }
}
