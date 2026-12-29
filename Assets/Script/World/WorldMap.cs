using System.Collections.Generic;
using Script.ManagerGame;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Script.World
{
    // Map of a level made of CameraRooms, opened by PauseMenu (M). Only rooms the player has been in are shown.
    // At a checkpoint, the numbers on it travel to the other checkpoints that have been reached.
    // Drawn from the level's own tiles each time it opens, one pixel per tile, so editing a room needs no work here.
    public class WorldMap : MonoBehaviour
    {
        private static readonly Vector2 MaxSize = new Vector2(1560f, 640f);

        private static readonly Color32 Room = new Color32(0x6b, 0x55, 0x88, 0xff);
        private static readonly Color32 RoomHere = new Color32(0x9a, 0x80, 0xbd, 0xff);
        private static readonly Color32 Solid = new Color32(0x24, 0x1c, 0x30, 0xff);
        private static readonly Color32 Blocked = new Color32(0xe0, 0x3c, 0x32, 0xff);
        private static readonly Color32 Flag = new Color32(0x5c, 0xe0, 0x5c, 0xff);
        private static readonly Color32 PlayerMark = new Color32(0xff, 0xff, 0xff, 0xff);

        private GameObject panel;
        private RawImage picture;
        private TextMeshProUGUI travelLabel;
        private readonly List<GameObject> travelButtons = new List<GameObject>();
        private Texture2D texture;
        private Color32[] pixels;
        private RectInt area;

        public bool IsOpen => panel != null && panel.activeSelf;

        public void Build(Transform parent)
        {
            RectTransform backdrop = RuntimeUI.CreateRect("Map", parent, Vector2.zero, Vector2.zero);
            RuntimeUI.Stretch(backdrop);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            panel = backdrop.gameObject;

            RuntimeUI.CreatePanel(panel.transform, Vector2.zero, new Vector2(1680f, 900f), RuntimeUI.PanelTint);
            RuntimeUI.CreateLabel(panel.transform, "Map", new Vector2(0f, 385f), new Vector2(600f, 90f), 64f)
                .fontStyle = TMPro.FontStyles.Bold;
            RuntimeUI.CreateLabel(panel.transform,
                $"{Coloured(PlayerMark, "You")}     {Coloured(Flag, "Checkpoint")}     {Coloured(Blocked, "Blocked")}     M: close",
                new Vector2(0f, -390f), new Vector2(1400f, 60f), 34f);
            picture = RuntimeUI.CreateRect("Picture", panel.transform, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            travelLabel = RuntimeUI.CreateLabel(panel.transform, "", new Vector2(0f, -345f), new Vector2(1400f, 50f), 30f);
            panel.SetActive(false);
        }

        private static string Coloured(Color32 color, string text) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

        public void Close() => panel.SetActive(false);

        public void Open()
        {
            Draw();
            PlaceTravelButtons();
            panel.SetActive(true);
        }

        private void OnDestroy() => Destroy(texture);

        private void Draw()
        {
            // As large as all rooms together, seen or not: the picture must not jump when a new one is found.
            Rect all = CameraRoom.All[0].Area;
            foreach (CameraRoom room in CameraRoom.All)
            {
                all = Rect.MinMaxRect(Mathf.Min(all.xMin, room.Area.xMin), Mathf.Min(all.yMin, room.Area.yMin),
                    Mathf.Max(all.xMax, room.Area.xMax), Mathf.Max(all.yMax, room.Area.yMax));
            }
            area = new RectInt(Vector2Int.FloorToInt(all.min), Vector2Int.CeilToInt(all.size));
            pixels = new Color32[area.width * area.height]; // clear = not seen yet

            TilemapCollider2D[] ground = FindObjectsByType<TilemapCollider2D>();
            foreach (CameraRoom room in CameraRoom.All)
            {
                if (room.Visited) DrawRoom(room, ground);
            }

            foreach (DashWall wall in FindObjectsByType<DashWall>()) DrawBlocked(wall.gameObject);
            foreach (ShortcutGate gate in FindObjectsByType<ShortcutGate>()) DrawBlocked(gate.gameObject);

            // Larger in a larger world, where a tile is only a pixel or two.
            float mark = Mathf.Max(1f, area.width / 400f);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) Fill(new Rect((Vector2)player.transform.position - new Vector2(1.5f * mark, 3.5f), new Vector2(3f, 5f) * mark), PlayerMark);

            Destroy(texture);
            texture = new Texture2D(area.width, area.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texture.SetPixels32(pixels);
            texture.Apply();
            picture.texture = texture;
            picture.rectTransform.sizeDelta = (Vector2)area.size * Mathf.Min(MaxSize.x / area.width, MaxSize.y / area.height);
        }

        private const float TravelReach = 5f;

        private void PlaceTravelButtons()
        {
            foreach (GameObject button in travelButtons) Destroy(button);
            travelButtons.Clear();

            // Only from a checkpoint: travelling loads the scene again, which heals like a respawn and would be a way out of any fight.
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Checkpoint here = null;
            Checkpoint[] all = FindObjectsByType<Checkpoint>();
            foreach (Checkpoint checkpoint in all)
            {
                if (checkpoint.IsReached && player != null && Vector2.Distance(checkpoint.transform.position, player.transform.position) < TravelReach) here = checkpoint;
            }

            foreach (Checkpoint checkpoint in all)
            {
                if (!checkpoint.IsReached) continue;
                int number = checkpoint.Number;
                Vector2 place = ((Vector2)checkpoint.transform.position - area.position) / area.size - new Vector2(0.5f, 0.5f);
                Button button = RuntimeUI.CreateButton(picture.transform, number.ToString(), place * picture.rectTransform.sizeDelta, new Vector2(44f, 38f), () => Travel(number));
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                RuntimeUI.Stretch((RectTransform)label.transform);
                label.fontSize = 24f;
                label.color = Color.white;
                button.image.color = Flag;
                button.interactable = here != null && checkpoint != here;
                travelButtons.Add(button.gameObject);
            }
            travelLabel.text = here != null ? "Click a number to travel there" : "Stand at a checkpoint to travel";
        }

        private static void Travel(int checkpointNumber) => SceneFade.Then(() =>
        {
            Checkpoint.Select(checkpointNumber);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // closes the map and unpauses
        });

        private void DrawRoom(CameraRoom room, TilemapCollider2D[] ground)
        {
            Color32 open = room == CameraRoom.Current ? RoomHere : Room;
            RectInt cells = new RectInt(Vector2Int.FloorToInt(room.Area.min), Vector2Int.RoundToInt(room.Area.size));
            foreach (Vector2Int cell in cells.allPositionsWithin)
            {
                Set(cell, IsSolid(cell, ground) ? Solid : open);
            }
        }

        private static bool IsSolid(Vector2Int cell, TilemapCollider2D[] ground)
        {
            Vector3 centre = new Vector3(cell.x + 0.5f, cell.y + 0.5f);
            foreach (TilemapCollider2D part in ground)
            {
                Tilemap map = part.GetComponent<Tilemap>();
                if (map.HasTile(map.WorldToCell(centre))) return true;
            }
            return false;
        }

        // What still stands in the way: worth coming back to. Opened gates and broken walls have no collider left.
        private void DrawBlocked(GameObject obstacle)
        {
            foreach (Collider2D part in obstacle.GetComponentsInChildren<Collider2D>())
            {
                if (part.enabled && !part.isTrigger) Fill(new Rect(part.bounds.min, part.bounds.size), Blocked);
            }
        }

        // Nothing is drawn where the map is still hidden.
        private void Fill(Rect rect, Color32 color)
        {
            RectInt cells = new RectInt(Vector2Int.RoundToInt(rect.min), Vector2Int.RoundToInt(rect.size));
            foreach (Vector2Int cell in cells.allPositionsWithin)
            {
                if (area.Contains(cell) && pixels[Index(cell)].a > 0) Set(cell, color);
            }
        }

        private void Set(Vector2Int cell, Color32 color) => pixels[Index(cell)] = color;

        private int Index(Vector2Int cell) => (cell.y - area.y) * area.width + cell.x - area.x;
    }
}
