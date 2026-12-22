using System.Collections;
using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // The rule of one puzzle, over its PuzzleSwitches:
    //   AllLit   = each strike lights a switch (a torch) for `seconds`; all lit at once solves it.
    //   Sequence = strike them in `order`; a wrong one flashes red and starts over.
    //   Timed    = a strike opens the doors for `seconds`, then they shut again (never solved for good).
    // Solving opens its doors and alsoOpens (a door somewhere else: puzzles lead to each other), shows `reveal`
    // (a hint for the next one) and is kept with the world save, like a broken wall.
    public class PuzzleLock : MonoBehaviour
    {
        public enum Kind { AllLit, Sequence, Timed }

        [SerializeField] private Kind kind;
        [SerializeField] private PuzzleSwitch[] switches;
        [Tooltip("Sequence: indexes into switches, in the order they must be struck")]
        [SerializeField] private int[] order;
        [Tooltip("AllLit: how long a torch burns. Timed: how long the doors stay open")]
        [SerializeField] private float seconds = 7f;
        [SerializeField] private PuzzleDoor[] doors;
        [SerializeField] private PuzzleDoor[] alsoOpens;
        [SerializeField] private GameObject[] reveal;
        [TextArea] [SerializeField] private string solvedMessage;
        [SerializeField] private AudioClip sound;

        private static readonly Color Wrong = new Color(1f, 0.25f, 0.2f);

        private string id;
        private bool solved;
        private float[] litUntil;
        private int step;
        private float openUntil = -1f;

        public bool Solved => solved;

        private void Awake()
        {
            id = Checkpoint.SceneObjectId(gameObject);
            litUntil = new float[switches.Length];
        }

        private void Start()
        {
            foreach (GameObject hint in reveal) hint.SetActive(false);
            if (kind != Kind.Timed && Checkpoint.WasKilled(id)) Solve(true);
        }

        public void Press(PuzzleSwitch hit)
        {
            if (solved || failing) return;
            int index = System.Array.IndexOf(switches, hit);
            switch (kind)
            {
                case Kind.AllLit:
                    litUntil[index] = Time.time + seconds;
                    hit.Show(true);
                    PlaySound(1f);
                    if (System.Array.TrueForAll(litUntil, t => t > Time.time)) Solve(false);
                    break;
                case Kind.Sequence:
                    if (order[step] == index)
                    {
                        hit.Show(true);
                        PlaySound(1f + step * 0.15f); // a little higher each right one
                        if (++step == order.Length) Solve(false);
                    }
                    else StartCoroutine(Fail());
                    break;
                case Kind.Timed:
                    openUntil = Time.time + seconds;
                    hit.Show(true);
                    PlaySound(1f);
                    foreach (PuzzleDoor door in doors) door.SetOpen(true);
                    break;
            }
        }

        private void Update()
        {
            if (kind == Kind.AllLit && !solved)
            {
                for (int i = 0; i < switches.Length; i++)
                    if (litUntil[i] > 0f && litUntil[i] <= Time.time) { litUntil[i] = 0f; switches[i].Show(false); } // burnt out
            }
            if (kind == Kind.Timed && openUntil > 0f && Time.time >= openUntil && !PlayerBeyond())
            {
                openUntil = -1f;
                foreach (PuzzleSwitch s in switches) s.Show(false);
                foreach (PuzzleDoor door in doors) door.SetOpen(false);
            }
        }

        // Past a timed door, on the side away from its lever: shutting now would lock the player in
        // (the Stone Vault's seal lies in an alcove with no other way out).
        private bool PlayerBeyond()
        {
            PlayerHealth player = PlayerHealth.instance;
            if (player == null || switches.Length == 0) return false;
            foreach (PuzzleDoor door in doors)
            {
                Vector2 size = door.TryGetComponent(out BoxCollider2D box) ? Vector2.Scale(box.size, door.transform.lossyScale) : Vector2.up;
                Vector2 fromSwitch = door.transform.position - switches[0].transform.position, toPlayer = player.transform.position - door.transform.position;
                bool wall = Mathf.Abs(size.y) >= Mathf.Abs(size.x); // a column blocks sideways, a hatch up and down
                if ((wall ? fromSwitch.x * toPlayer.x : fromSwitch.y * toPlayer.y) > 0f && toPlayer.sqrMagnitude < 30f * 30f) return true;
            }
            return false;
        }

        private bool failing;

        private IEnumerator Fail()
        {
            failing = true; // a right rune hit during the red flash was lit, then put out with the rest
            step = 0;
            PlaySound(0.6f);
            foreach (PuzzleSwitch s in switches) s.Flash(Wrong);
            yield return new WaitForSeconds(0.5f);
            if (!solved) foreach (PuzzleSwitch s in switches) s.Show(false);
            failing = false;
        }

        private void Solve(bool loading)
        {
            solved = true;
            foreach (PuzzleSwitch s in switches) s.Show(true);
            foreach (PuzzleDoor door in doors) door.SetOpen(true, loading);
            foreach (PuzzleDoor door in alsoOpens) door.SetOpen(true, loading);
            foreach (GameObject hint in reveal) hint.SetActive(true);
            if (loading) return;

            Checkpoint.RecordKill(id);
            WorldSave.Save();
            PlaySound(0.8f);
            Script.player.CameraFollow.Shake(0.3f, 0.4f);
            if (!string.IsNullOrEmpty(solvedMessage) && PlayerHealth.instance != null && PlayerHealth.instance.TryGetComponent(out PlayerHUD hud))
                hud.ShowMessage(solvedMessage, 4f);
        }

        private void PlaySound(float pitch)
        {
            if (sound == null) return;
            AudioSource source = new GameObject("Puzzle Sound").AddComponent<AudioSource>();
            source.transform.position = transform.position;
            source.clip = sound;
            source.pitch = pitch;
            source.Play();
            Destroy(source.gameObject, sound.length / pitch + 0.1f);
        }
    }
}
