using System.Text.RegularExpressions;
using UnityEngine;

namespace Script.ManagerGame
{
    // Every kind of enemy and how many of it the player has ever beaten, in every game and save (like the charm collection).
    public static class EnemyJournal
    {
        public struct Entry
        {
            public string Key;  // the enemy's name in the scenes without numbers, or a boss's title
            public string Name;
            public string Description;
            public bool Boss;
        }

        public static readonly Entry[] All =
        {
            new Entry { Key = "BlackSlug", Name = "Black Slug", Description = "Crawls along its ledge and hops back from a slash" },
            new Entry { Key = "SpellMonster", Name = "Spell Monster", Description = "Wanders the old roads, quick to give chase" },
            new Entry { Key = "redblade", Name = "Red Blade Knight", Description = "Cuts from a distance and calls others to the fight" },
            new Entry { Key = "Slime", Name = "Slime", Description = "Hops toward any sound and lands hard" },
            new Entry { Key = "FlyingSkull", Name = "Flying Skull", Description = "Drifts after you and darts away from your blade" },
            new Entry { Key = "Worm", Name = "Spitting Worm", Description = "Spits from afar and guesses where you will run" },
            new Entry { Key = "Cave Spider", Name = "Cave Spider", Description = "Leaps out of the silk of the Hollows" },
            new Entry { Key = "Devil", Name = "Lesser Devil", Description = "Waits at the end of the old roads", Boss = true },
            new Entry { Key = "The Devil", Name = "The Devil", Description = "Remembers what hurt you, and does it again", Boss = true },
            new Entry { Key = "Guardian", Name = "The Guardian", Description = "Keeper of the throne's seal. Fire from every side", Boss = true },
            new Entry { Key = "The Red Blade", Name = "The Red Blade", Description = "Lord of the castle. Swords fall where it points", Boss = true },
            new Entry { Key = "The Broodmother", Name = "The Broodmother", Description = "Queen of the Silk Hollows. Drops from the dark", Boss = true },
            new Entry { Key = "Cerberus", Name = "Cerberus", Description = "Hound of the Cinder Depths. Three heads, three fires", Boss = true },
        };

        private const string Prefix = "journal.kills.";

        public static int Kills(int entry) => SaveData.GetInt(Prefix + All[entry].Key, 0);

        public static int Known
        {
            get
            {
                int count = 0;
                for (int i = 0; i < All.Length; i++) if (Kills(i) > 0) count++;
                return count;
            }
        }

        // The kind an object is: its boss title, or its name without what Unity adds to copies.
        public static string KeyOf(string objectName, string bossTitle) =>
            bossTitle ?? Regex.Replace(objectName.Replace("(Clone)", ""), @"\s*\(\d+\)$|\s*\d+$", "").Trim();

        // EnemyRecieveDamage, on a kill by the player. bossTitle: Boss.Title, or null.
        public static void RecordKill(string objectName, string bossTitle)
        {
            string key = KeyOf(objectName, bossTitle);
            SaveData.SetInt(Prefix + key, SaveData.GetInt(Prefix + key, 0) + 1);
        }
    }
}
