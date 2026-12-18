using System;
using Script.Enemy;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Script.World
{
    // How tough World_1's enemies are, part by part of the map, easiest first. Every enemy rolls its own health and
    // damage inside its zone's range on each load; the larger it looks, the luckier it rolled.
    // Scenes without this (Level_1-5) keep every enemy as its prefab says.
    // Runs before all other Awakes: some enemies remember their size there.
    [DefaultExecutionOrder(-100)]
    public class EnemyZones : MonoBehaviour
    {
        [Serializable]
        private class Zone
        {
            public string name;
            [Tooltip("Names of CameraRoom objects")]
            public string[] rooms;
            [Tooltip("Times the prefab's health, from - to. EXP and coins grow with it. Not for bosses")]
            public Vector2 health = Vector2.one;
            [Tooltip("Times the normal damage to the player, from - to. Bosses always do the most")]
            public Vector2 damage = Vector2.one;
        }

        [SerializeField] private Zone[] zones;
        [SerializeField] private Vector2 size = new Vector2(0.94f, 1.1f);

        private static EnemyZones current;
        private CameraRoom[] rooms;

        private void Awake()
        {
            current = this;
            rooms = FindObjectsByType<CameraRoom>();
            foreach (EnemyRecieveDamage enemy in FindObjectsByType<EnemyRecieveDamage>())
            {
                Zone zone = At(enemy.transform.position);
                if (zone == null) continue;

                if (enemy.GetComponent<Boss>() != null)
                {
                    enemy.Strengthen(1f, zone.damage.y, 1f);
                    continue;
                }

                float health = Random.value, damage = Random.value;
                enemy.Strengthen(Mathf.Lerp(zone.health.x, zone.health.y, health), Mathf.Lerp(zone.damage.x, zone.damage.y, damage),
                    Mathf.Lerp(size.x, size.y, (health + damage) / 2f));
            }
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        // What touching this does to the player, times the normal damage. Shots don't know who fired them: they roll their own.
        public static float DamageOf(Transform source)
        {
            if (current == null) return 1f;
            EnemyRecieveDamage enemy = source.GetComponentInParent<EnemyRecieveDamage>();
            if (enemy != null) return enemy.DamageScale;
            Zone zone = current.At(source.position);
            return zone != null ? Random.Range(zone.damage.x, zone.damage.y) : 1f;
        }

        // WorldAtmosphere: the name of the zone at this point ("1 Caves"), or null.
        public static string ZoneName(Vector2 position) => current != null ? current.At(position)?.name : null;

        private Zone At(Vector2 position)
        {
            foreach (CameraRoom room in rooms)
            {
                if (!room.Area.Contains(position)) continue;
                foreach (Zone zone in zones)
                {
                    if (Array.IndexOf(zone.rooms, room.name) >= 0) return zone;
                }
            }
            return null;
        }
    }
}
