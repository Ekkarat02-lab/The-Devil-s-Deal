using System;
using UnityEngine;

namespace Script.ManagerGame
{
    // Every key the player can change, saved in PlayerPrefs. Scripts ask Keys.Down / Keys.Held instead of a fixed KeyCode.
    // Esc is not here: it always pauses and closes menus, so a player can never lock themselves out.
    public static class Keys
    {
        public enum Act
        {
            Left, Right, Jump, Dash, Slash, Down, HeavySlash, DoubleSlash, Wave,
            HealthPotion, PowerPotion, Heal, Talk, Shop, Charms, Map, Journal,
            AirDash, // new ones go last: the Defaults below are in this order
        }

        private static readonly KeyCode[] Defaults =
        {
            KeyCode.A, KeyCode.D, KeyCode.Space, KeyCode.Alpha1, KeyCode.Mouse0, KeyCode.S, KeyCode.Mouse1, KeyCode.Alpha2, KeyCode.Alpha3,
            KeyCode.Q, KeyCode.R, KeyCode.F, KeyCode.E, KeyCode.B, KeyCode.C, KeyCode.M, KeyCode.J,
            KeyCode.K,
        };

        private const string Prefix = "keys.";
        private static KeyCode[] bound;

        // While the Controls menu waits for a key, nothing else may react to it (C would open the charms).
        public static bool Listening { get; set; }

        // Goes up on every change: screens that show a key compare it with the one they wrote down.
        public static int Version { get; private set; }

        private static KeyCode[] Bound
        {
            get
            {
                if (bound != null) return bound;
                bound = new KeyCode[Defaults.Length];
                for (int i = 0; i < bound.Length; i++) bound[i] = (KeyCode)PlayerPrefs.GetInt(Prefix + (Act)i, (int)Defaults[i]);
                // An action added by an update has no saved key: if its default is one the player already gave to
                // something else, it starts with no key (Settings shows it) instead of one key doing two things.
                for (int i = 0; i < bound.Length; i++)
                    if (!PlayerPrefs.HasKey(Prefix + (Act)i) && Array.FindAll(bound, k => k == bound[i]).Length > 1)
                        bound[i] = KeyCode.None;
                return bound;
            }
        }

        public static KeyCode Get(Act act) => Bound[(int)act];

        public static bool Down(Act act) => !Listening && Input.GetKeyDown(Get(act));
        public static bool Held(Act act) => !Listening && Input.GetKey(Get(act));

        // -1, 0 or 1, like the old "Horizontal" axis on a keyboard.
        public static float Horizontal => (Held(Act.Right) ? 1f : 0f) - (Held(Act.Left) ? 1f : 0f);

        // A key already used by another action is swapped with it, so no key ever does two things.
        public static void Set(Act act, KeyCode key)
        {
            KeyCode old = Get(act);
            for (int i = 0; i < Bound.Length; i++)
            {
                if (i != (int)act && Bound[i] == key) Store((Act)i, old);
            }
            Store(act, key);
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < Defaults.Length; i++) Store((Act)i, Defaults[i]);
            PlayerPrefs.Save();
        }

        private static void Store(Act act, KeyCode key)
        {
            Bound[(int)act] = key;
            PlayerPrefs.SetInt(Prefix + act, (int)key);
            Version++;
        }

        // Keys a player may pick: keyboard and mouse, not Esc (always pause) and not joystick buttons.
        public static bool Allowed(KeyCode key) => key != KeyCode.Escape && key != KeyCode.None && key < KeyCode.JoystickButton0;

        public static string Name(Act act) => Name(Get(act));

        // For the small key corner of the skill slots.
        public static string Short(Act act) => Get(act) switch
        {
            KeyCode.Mouse0 => "LMB",
            KeyCode.Mouse1 => "RMB",
            KeyCode.Mouse2 => "MMB",
            _ => Name(act),
        };

        public static string Name(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "Left click";
                case KeyCode.Mouse1: return "Right click";
                case KeyCode.Mouse2: return "Middle click";
                case KeyCode.Space: return "Space";
                case KeyCode.Return: return "Enter";
                case KeyCode.LeftShift: return "L Shift";
                case KeyCode.RightShift: return "R Shift";
                case KeyCode.LeftControl: return "L Ctrl";
                case KeyCode.RightControl: return "R Ctrl";
                case KeyCode.LeftAlt: return "L Alt";
                case KeyCode.RightAlt: return "R Alt";
                case KeyCode.UpArrow: return "Up";
                case KeyCode.DownArrow: return "Down";
                case KeyCode.LeftArrow: return "Left";
                case KeyCode.RightArrow: return "Right";
            }
            string name = key.ToString();
            if (name.StartsWith("Alpha")) return name.Substring(5);
            if (name.StartsWith("Keypad")) return "Num " + name.Substring(6);
            if (name.StartsWith("Mouse")) return "Mouse " + (int.Parse(name.Substring(5)) + 1);
            return name;
        }

        // The key pressed this frame, if any a player may pick.
        public static KeyCode Pressed()
        {
            foreach (KeyCode key in (KeyCode[])Enum.GetValues(typeof(KeyCode)))
            {
                if (Allowed(key) && Input.GetKeyDown(key)) return key;
            }
            return KeyCode.None;
        }
    }
}
