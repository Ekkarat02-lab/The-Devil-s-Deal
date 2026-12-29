using System.Collections;
using System.Collections.Generic;
using Script.ManagerGame;
using TMPro;
using UnityEngine;

namespace Script.World
{
    // World_1's mood: the area's name when the player walks into a new part of the map, weather for that part
    // (rain, snow, dust, embers, fireflies, sparkles) and crystals that glow underground.
    public class WorldAtmosphere : MonoBehaviour
    {
        private enum Weather { None, Rain, Snow, Dust, Embers, Fireflies, Sparkles }

        // By EnemyZones zone name: shown title, weather.
        private static readonly Dictionary<string, (string Title, Weather Weather)> Areas = new Dictionary<string, (string, Weather)>
        {
            { "1 Caves", ("Forgotten Caves", Weather.Dust) },
            { "2 Forest", ("Greenwood", Weather.Rain) },
            { "3 Village", ("Old Village", Weather.Fireflies) },
            { "4 Castle", ("Crimson Castle", Weather.Embers) },
            { "5 Dark forest", ("Dark Forest", Weather.Rain) },
            { "6 Mountain", ("Windy Peaks", Weather.Snow) },
            { "7 Depths", ("The Depths", Weather.Dust) },
            { "8 Dungeon", ("Dungeon", Weather.Dust) },
            { "9 Ruins", ("Fallen Ruins", Weather.Dust) },
            { "11 Hollows", ("Silk Hollows", Weather.Dust) },
            { "12 Cinder", ("The Cinder Depths", Weather.Embers) }, // World_2
            { "10 Throne", ("Throne of the Red Blade", Weather.Embers) },
        };

        // Rooms under the ground in zones that are otherwise outdoors: no rain or snow there.
        private static readonly string[] Underground = { "Tunnels", "Hollow", "Cellars", "Burrow", "Inside", "Cavern" };
        private static readonly string[] CaveZones = { "1 Caves", "7 Depths", "11 Hollows", "12 Cinder" };
        private static readonly string[] ForestZones = { "2 Forest", "5 Dark forest" };

        private Transform player;
        private string zone;
        private Weather weather = Weather.None;
        private ParticleSystem sky;
        private CanvasGroup banner;
        private TextMeshProUGUI title;
        private Coroutine showing;
        private readonly List<(SpriteRenderer Glow, float Phase)> glows = new List<(SpriteRenderer, float)>();

        public static string Shown { get; private set; } // for tests: the last title put on screen

        private void Start()
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.transform;
            BuildBanner();
            LightCrystals();
            InvokeRepeating(nameof(Look), 0.5f, 0.25f);
        }

        private void Look()
        {
            if (player == null) return;
            // Walking into another room, the screen darkens over the old one first: its backdrop and weather stay until the camera jumps.
            if (!Script.player.CameraFollow.ShowsCurrentRoom) return;
            looked = true;
            seenRoom = CameraRoom.Current;
            string now = EnemyZones.ZoneName(player.position);
            CameraRoom room = CameraRoom.Current;
            Weather want = now != null && Areas.TryGetValue(now, out var area) ? area.Weather : Weather.None;
            if (room != null && room.name.Contains("Crystal")) want = Weather.Sparkles;
            else if (room != null && (want == Weather.Rain || want == Weather.Snow) && IsUnderground(room.name)) want = Weather.Dust;
            if (want != weather) SetWeather(want);
            bool cave = now != null && (System.Array.IndexOf(CaveZones, now) >= 0 || (room != null && IsUnderground(room.name)));
            SetBackdrop(cave || System.Array.IndexOf(ForestZones, now) >= 0 ? now : null, !cave);

            if (now == null || now == zone) return;
            zone = now;
            if (Areas.TryGetValue(now, out var named))
            {
                if (showing != null) StopCoroutine(showing);
                showing = StartCoroutine(ShowTitle(named.Title));
            }
        }

        private static bool IsUnderground(string room)
        {
            foreach (string word in Underground) if (room.Contains(word)) return true;
            return false;
        }

        // ---- Cave and forest backdrop ----

        // Far to near, with how far each slides as the camera moves. 4a is plain rock, 4b the same with a lake.
        // After the cave's five: the woods, for the forests under the open sky.
        private static readonly (string File, float Slide)[] BackdropLayers =
        {
            ("background1", 0.02f), ("background2", 0.05f), ("background3", 0.1f), ("background4a", 0.18f), ("background4b", 0.18f),
            ("WOODS - Fourth", 0.03f), ("WOODS - Third", 0.07f), ("WOODS - Second", 0.12f), ("VINES - Second", 0.12f)
        };
        private const int CaveLayers = 5;
        private Transform backdrop;
        private readonly List<SpriteRenderer> backdropLayers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> roomWalls = new List<SpriteRenderer>(); // the flat picture behind each room
        private float wallZ = 1f;

        // The pictures in Resources/Backdrop, behind everything, riding on the camera. cave: the zone, null for none.
        // woods: the forest's pictures instead of the cave's.
        private void SetBackdrop(string cave, bool woods)
        {
            Camera view = Camera.main;
            if (view == null) return;
            if (backdrop == null)
            {
                // Saved under the camera in World_1 and World_2, so it shows in the editor and on the first frame;
                // built here where a scene has none.
                backdrop = view.transform.Find("Cave Backdrop");
                if (backdrop == null)
                {
                    backdrop = new GameObject("Cave Backdrop").transform;
                    backdrop.SetParent(view.transform, false);
                }

                for (int i = 0; i < BackdropLayers.Length; i++)
                {
                    Transform saved = backdrop.Find(BackdropLayers[i].File);
                    SpriteRenderer layer = saved != null ? saved.GetComponent<SpriteRenderer>() : new GameObject(BackdropLayers[i].File).AddComponent<SpriteRenderer>();
                    layer.transform.SetParent(backdrop, false);
                    layer.sprite = Resources.Load<Sprite>("Backdrop/" + BackdropLayers[i].File);
                    layer.sortingLayerName = "Default";
                    if (layer.sprite != null)
                    {
                        layer.drawMode = SpriteDrawMode.Tiled; // three side by side: sliding never shows an edge
                        layer.size = new Vector2(layer.sprite.bounds.size.x * 3f, layer.sprite.bounds.size.y);
                    }
                    backdropLayers.Add(layer);
                }
            }

            backdrop.gameObject.SetActive(cave != null);
            if (cave == null) return;
            bool lake = cave == "7 Depths";
            for (int i = 0; i < backdropLayers.Count; i++)
                backdropLayers[i].enabled = i < CaveLayers ? !woods && (i < 3 || (i == 4) == lake)
                    : woods && (i != CaveLayers + 2 || cave != "5 Dark forest"); // the Dark Forest keeps its pines in view: no solid layer there
            Color tint = cave == "12 Cinder" ? new Color(1f, 0.55f, 0.45f) // World_2 burns
                : cave == "5 Dark forest" ? new Color(0.5f, 0.55f, 0.8f) : Color.white;
            // Drawn with the wall behind this room and just in front of it (LateUpdate): whatever showed against
            // that wall, like a Devil's Altar, still shows against the cave.
            int order = WallBehind(player.position, out wallZ);
            foreach (SpriteRenderer layer in backdropLayers)
            {
                layer.color = tint;
                layer.sortingOrder = order;
            }
        }

        // The sorting order and depth of the flat wall behind this spot (-1000: none, open sky).
        private int WallBehind(Vector2 at, out float z)
        {
            if (roomWalls.Count == 0)
                foreach (SpriteRenderer wall in FindObjectsByType<SpriteRenderer>())
                    if (wall.drawMode == SpriteDrawMode.Tiled && wall.sortingLayerID == 0 && wall.bounds.size.x >= 10f && wall.bounds.size.y >= 8f
                        && !backdropLayers.Contains(wall)) roomWalls.Add(wall); // the backdrop is tiled and large too
            int order = -1000;
            z = 1f;
            foreach (SpriteRenderer wall in roomWalls)
                if (wall != null && wall.sortingOrder >= order && wall.bounds.Contains(new Vector3(at.x, at.y, wall.bounds.center.z)))
                {
                    order = wall.sortingOrder;
                    z = wall.transform.position.z;
                }
            return order;
        }

        private bool looked;
        private CameraRoom seenRoom;

        private void LateUpdate()
        {
            // On the first frame and the frame the camera jumps to a new room (the screen is black then), not up to
            // a quarter of a second later: no frame shows the wrong backdrop.
            if (!looked || CameraRoom.Current != seenRoom) Look();
            if (backdrop == null || !backdrop.gameObject.activeSelf) return;
            Camera view = Camera.main;
            if (view == null) return;
            // The camera object itself is scaled in World_1: undone here, so the sizes below are in world units.
            backdrop.localScale = Vector3.one / view.transform.lossyScale.y;
            for (int i = 0; i < backdropLayers.Count; i++)
            {
                if (!backdropLayers[i].enabled || backdropLayers[i].sprite == null) continue;
                Transform layer = backdropLayers[i].transform;
                Vector2 picture = backdropLayers[i].sprite.bounds.size;
                float scale = (view.orthographicSize * 2f + 1f) / picture.y; // a little taller than the view
                layer.localScale = Vector3.one * scale;
                layer.localPosition = new Vector3((picture.x / 2f - Mathf.Repeat(view.transform.position.x * BackdropLayers[i].Slide, picture.x)) * scale, 0f, 0f);
                // The room walls stand at z = 1 and everything else at 0: between them, the nearer layers nearer.
                layer.position = new Vector3(layer.position.x, layer.position.y, wallZ - 0.1f - (i < CaveLayers ? i : i - CaveLayers) * 0.1f);
            }
        }

        // ---- Area name ----

        private void BuildBanner()
        {
            GameObject root = new GameObject("Area Name");
            root.transform.SetParent(transform);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -2; // under the HUD and every menu
            UnityEngine.UI.CanvasScaler scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            banner = root.AddComponent<CanvasGroup>();
            banner.alpha = 0f;
            banner.blocksRaycasts = false;
            title = RuntimeUI.CreateLabel(root.transform, "", new Vector2(0f, 230f), new Vector2(1600f, 130f), 96f);
            title.color = RuntimeUI.LightText;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 6f;
            RuntimeUI.CreatePanel(root.transform, new Vector2(0f, 160f), new Vector2(520f, 4f), new Color(0.87f, 0.76f, 0.68f, 0.8f));
        }

        private IEnumerator ShowTitle(string text)
        {
            title.text = text;
            Shown = text;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { banner.alpha = t; yield return null; }
            banner.alpha = 1f;
            yield return new WaitForSeconds(2.2f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 1.2f) { banner.alpha = t; yield return null; }
            banner.alpha = 0f;
        }

        // ---- Weather ----

        private void SetWeather(Weather kind)
        {
            weather = kind;
            Camera view = Camera.main;
            if (sky == null)
            {
                if (view == null) return;
                GameObject holder = new GameObject("Weather");
                holder.transform.SetParent(view.transform, false);
                holder.transform.localPosition = new Vector3(0f, 0f, 10f);
                sky = holder.AddComponent<ParticleSystem>();
                ParticleSystemRenderer look = holder.GetComponent<ParticleSystemRenderer>();
                look.material = new Material(Shader.Find("Sprites/Default"));
                look.sortingLayerName = "ObjFront";
                look.sortingOrder = 60;
            }

            sky.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (kind == Weather.None) return;

            float height = view.orthographicSize * 2f, width = height * view.aspect;
            var main = sky.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.maxParticles = 600;
            var shape = sky.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width + 8f, height + 6f, 0f);
            var emission = sky.emission;
            var velocity = sky.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            var noise = sky.noise;
            noise.enabled = false;
            var fade = sky.colorOverLifetime;
            fade.enabled = true;
            Gradient fadeInOut = new Gradient();
            fadeInOut.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = fadeInOut;
            ParticleSystemRenderer render = sky.GetComponent<ParticleSystemRenderer>();
            render.renderMode = ParticleSystemRenderMode.Billboard;

            switch (kind)
            {
                case Weather.Rain:
                    Set(main, 0.9f, 1.3f, 0.05f, 0.09f, new Color(0.7f, 0.8f, 1f, 0.45f));
                    emission.rateOverTime = 260f;
                    Velocity(velocity, -5f, -4f, -32f, -26f);
                    render.renderMode = ParticleSystemRenderMode.Stretch;
                    render.velocityScale = 0.05f;
                    render.lengthScale = 1f;
                    break;
                case Weather.Snow:
                    Set(main, 8f, 12f, 0.1f, 0.25f, new Color(1f, 1f, 1f, 0.85f));
                    emission.rateOverTime = 45f;
                    Velocity(velocity, -0.8f, 0.4f, -1.8f, -1f);
                    Wobble(noise, 0.6f);
                    break;
                case Weather.Dust:
                    Set(main, 5f, 8f, 0.05f, 0.13f, new Color(0.85f, 0.8f, 0.7f, 0.45f));
                    emission.rateOverTime = 22f;
                    Velocity(velocity, -0.3f, 0.3f, -0.15f, 0.25f);
                    Wobble(noise, 0.25f);
                    break;
                case Weather.Embers:
                    Set(main, 3f, 5f, 0.07f, 0.15f, new Color(1f, 0.55f, 0.2f, 0.85f));
                    emission.rateOverTime = 28f;
                    Velocity(velocity, -0.4f, 0.4f, 0.8f, 2f);
                    Wobble(noise, 0.5f);
                    break;
                case Weather.Fireflies:
                    Set(main, 4f, 6f, 0.12f, 0.2f, new Color(0.85f, 1f, 0.45f, 0.9f));
                    emission.rateOverTime = 7f;
                    Velocity(velocity, -0.2f, 0.2f, -0.1f, 0.3f);
                    Wobble(noise, 0.8f);
                    break;
                case Weather.Sparkles:
                    Set(main, 1.5f, 3f, 0.08f, 0.2f, new Color(0.6f, 1f, 1f, 0.9f));
                    emission.rateOverTime = 30f;
                    Velocity(velocity, -0.1f, 0.1f, 0.05f, 0.4f);
                    break;
            }
            sky.Play();
        }

        private static void Set(ParticleSystem.MainModule main, float lifeMin, float lifeMax, float sizeMin, float sizeMax, Color color)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.3f));
        }

        private static void Velocity(ParticleSystem.VelocityOverLifetimeModule velocity, float xMin, float xMax, float yMin, float yMax)
        {
            velocity.x = new ParticleSystem.MinMaxCurve(xMin, xMax);
            velocity.y = new ParticleSystem.MinMaxCurve(yMin, yMax);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void Wobble(ParticleSystem.NoiseModule noise, float strength)
        {
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = 0.3f;
        }

        // ---- Glowing crystals ----

        private void LightCrystals()
        {
            Sprite halo = Halo();
            foreach (SpriteRenderer crystal in FindObjectsByType<SpriteRenderer>())
            {
                if (crystal.sprite == null || !crystal.sprite.name.StartsWith("Crystal")) continue;
                string at = EnemyZones.ZoneName(crystal.transform.position);
                if (System.Array.IndexOf(CaveZones, at) < 0 && !InUndergroundRoom(crystal.transform.position)) continue;

                Color tint = crystal.sprite.name.ToLower().Contains("red") ? new Color(1f, 0.35f, 0.45f) : new Color(0.35f, 0.95f, 1f);
                SpriteRenderer glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
                glow.transform.SetParent(crystal.transform, false);
                glow.transform.position = crystal.bounds.center;
                Vector3 size = crystal.bounds.size;
                float across = Mathf.Max(size.x, size.y) * 2.6f + 1.5f;
                glow.transform.localScale = Vector3.one; // world size set below, through the parent's scale
                Vector3 parent = crystal.transform.lossyScale;
                glow.transform.localScale = new Vector3(across / Mathf.Max(0.001f, Mathf.Abs(parent.x)), across / Mathf.Max(0.001f, Mathf.Abs(parent.y)), 1f) / halo.bounds.size.x;
                glow.sprite = halo;
                glow.color = tint;
                glow.sortingLayerID = crystal.sortingLayerID;
                glow.sortingOrder = crystal.sortingOrder - 1;
                glows.Add((glow, Random.value * 6f));
            }
        }

        private static bool InUndergroundRoom(Vector2 position)
        {
            foreach (CameraRoom room in CameraRoom.All)
                if (room.Area.Contains(position) && IsUnderground(room.name)) return true;
            return false;
        }

        private void Update()
        {
            foreach (var (glow, phase) in glows)
            {
                if (glow == null) continue;
                Color c = glow.color;
                c.a = 0.38f + 0.17f * Mathf.Sin(Time.time * 1.6f + phase);
                glow.color = c;
            }
        }

        // A soft round light, bright in the middle.
        private static Sprite Halo()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f - 0.5f, size / 2f - 0.5f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * a));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
