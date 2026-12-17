using UnityEngine;

namespace Script.Enemy
{
    // There are no effect assets in the project: like the blood in PlayerHealth, sparks and trails are built here.
    public static class EnemyFx
    {
        public static readonly Color Dust = new Color(0.75f, 0.7f, 0.65f);
        public static readonly Color HitSpark = new Color(1f, 0.95f, 0.7f);
        public static readonly Color Soul = new Color(0.55f, 0.15f, 0.75f);

        private static Material material;

        private static Material Material => material != null ? material : material = new Material(Shader.Find("Sprites/Default"));

        // Sparks flying out from one point, drawn over "over"; gravity pulls them down (dust) or up (negative: smoke).
        public static void Burst(Renderer over, Vector2 at, Color color, int count, float speed, float lifetime, float gravity = 0f)
        {
            GameObject effect = new GameObject("Burst");
            effect.transform.position = at;
            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // settings below can only change while stopped
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.5f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.6f));
            main.gravityModifier = gravity;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 1f, 1f, 0f));
            ParticleSystemRenderer look = effect.GetComponent<ParticleSystemRenderer>();
            look.material = Material;
            if (over != null)
            {
                look.sortingLayerID = over.sortingLayerID;
                look.sortingOrder = over.sortingOrder + 2;
            }
            particles.Play();
            Destroy(effect, lifetime + 0.2f);
        }

        // A fading streak behind a flying shot. Once per shot: the first colour given wins.
        public static void Trail(GameObject shot, Color color, float width = 0.7f)
        {
            if (shot.GetComponent<TrailRenderer>() != null) return;
            TrailRenderer trail = shot.AddComponent<TrailRenderer>();
            trail.material = Material;
            trail.time = 0.25f;
            trail.startWidth = width;
            trail.endWidth = 0f;
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            if (shot.TryGetComponent(out SpriteRenderer look))
            {
                trail.sortingLayerID = look.sortingLayerID;
                trail.sortingOrder = look.sortingOrder - 1;
            }
        }

        private static void Destroy(Object thing, float seconds) => Object.Destroy(thing, seconds);
    }
}
