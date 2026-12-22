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
            string now = EnemyZones.ZoneName(player.position);
            CameraRoom room = CameraRoom.Current;
            Weather want = now != null && Areas.TryGetValue(now, out var area) ? area.Weather : Weather.None;
            if (room != null && room.name.Contains("Crystal")) want = Weather.Sparkles;
            else if (room != null && (want == Weather.Rain || want == Weather.Snow) && IsUnderground(room.name)) want = Weather.Dust;
            if (want != weather) SetWeather(want);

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
