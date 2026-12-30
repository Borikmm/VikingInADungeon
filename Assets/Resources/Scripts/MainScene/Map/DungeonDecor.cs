using System.Collections.Generic;
using UnityEngine;

// Floor details are visual children only. Selection never consumes any gameplay random numbers.
internal sealed class DungeonDecor : MonoBehaviour
{
    private const string Preference = "DungeonDecor";
    private const int Variants = 6;
    private MapCell _cell;
    private Transform _stone;
    private SpriteRenderer _art;
    private static bool _visible;

    // Kept separate from terrain and entity placement, including the four future Jarl obstacles.
    private static readonly (int x, int y, int art)[] Hall =
    {
        (0, 0, 2), (1, 2, 4), (0, 4, 0), (1, 7, 5), (2, 5, 1), (2, 1, 3),
        (3, 3, 0), (3, 6, 2), (4, 7, 7), (4, 1, 1), (5, 2, 5), (6, 0, 0),
        (6, 6, 1), (7, 3, 3), (7, 7, 4), (8, 1, 6), (8, 5, 0), (9, 6, 2),
        (9, 3, 7), (10, 0, 1), (10, 4, 3), (10, 7, 6)
    };

    private static readonly (int x, int y, int art)[] Ship =
    {
        (2, 1, 12), (3, 3, 13), (7, 5, 14), (8, 2, 15),
        (0, 1, 8), (0, 4, 10), (1, 6, 9), (1, 3, 11), (2, 7, 8), (3, 5, 10),
        (4, 1, 9), (4, 6, 11), (5, 7, 8), (6, 2, 11), (6, 0, 8), (8, 7, 9),
        (9, 0, 10), (9, 4, 8), (10, 2, 9), (10, 6, 11)
    };

    internal static bool SetArena(Map map, int floor)
    {
        var background = GameObject.Find("CanvasBG").GetComponentInChildren<UnityEngine.UI.Image>();
        ArenaLight.Set(background, map, floor);
        if (floor is not (20 or 50))
        {
            background.sprite = SagaArt.Background(false);
            return false;
        }

        _visible = Visible;
        string sheet = floor == 20 ? "GateHall" : "IceShip";
        background.sprite = SagaArt.Slice(sheet, 0, new Rect(0, 0, 1672, 941), 1672, 941);
        foreach (var (x, y, art) in floor == 20 ? Hall : Ship)
        {
            if (x < map.X && y < map.Y)
                Draw(map.GetCellWithXY(x, y), Variants + art, art < 12 && (x + y) % 2 == 0);
        }
        return true;
    }

    internal static bool Visible
    {
        get => PlayerPrefs.GetInt(Preference, 1) != 0;
        set
        {
            _visible = value;
            PlayerPrefs.SetInt(Preference, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    internal static void Place(Map map, int floor)
    {
        _visible = Visible;
        var choices = new List<MapCell>();
        foreach (var cell in map.Model.NumberDictMapCells.Values)
        {
            if (Free(cell) && !map.IsExit(cell))
            {
                choices.Add(cell);
            }
        }
        int count = Mathf.Clamp(map.Size / 11, 1, Variants);
        var random = new System.Random(floor * 53 + map.Size);
        for (int i = 0; i < count && choices.Count > 0; i++)
        {
            var cell = choices[random.Next(choices.Count)];
            choices.RemoveAll(other => Allies.Distance(cell, other) < 3);
            int variant = (floor % Variants + i * 5) % Variants;
            Draw(cell, variant, random.Next(2) == 1);
        }
    }

    [System.Serializable]
    internal struct Detail
    {
        public int Cell, Variant;
        public bool Flip;
    }

    private int _variant;
    internal Detail Capture() => new() { Cell = _cell.Number, Variant = _variant, Flip = _art.flipX };

    internal static void Resume(Map map, Detail[] details)
    {
        _visible = Visible;
        foreach (var detail in details)
        {
            Draw(map.GetCellWithNumber(detail.Cell), detail.Variant, detail.Flip);
        }
    }

    private static void Draw(MapCell cell, int variant, bool flip)
    {
        var decor = new GameObject("Dungeon detail").AddComponent<DungeonDecor>();
        decor.transform.SetParent(cell.transform, false);
        decor._cell = cell;
        decor._stone = cell.transform.Find("Stone");
        decor._art = decor.gameObject.AddComponent<SpriteRenderer>();
        int art = variant - Variants;
        if (art >= 0)
        {
            var rect = new Rect(art % 4 * 100, (3 - art / 4) * 100, 100, 100);
            float side = art >= 12 ? .91f : art >= 4 ? .71f : .62f;
            SagaArt.Fit(decor._art, SagaArt.Slice("BossDecor", art, rect, 400, 400), side, side, 1);
        }
        else
        {
            var rect = new Rect(variant % 3 * 128, variant < 3 ? 64 : 0, 128, 64);
            float width = variant is 1 or 3 ? .76f : .65f;
            SagaArt.Fit(decor._art, SagaArt.Slice("DungeonDecor", variant, rect, 384, 128), width, width / 2, 1);
        }
        decor._art.color = new Color(1, 1, 1, art >= 12 ? 1f : .84f);
        decor._art.flipX = flip;
        decor.transform.position = cell.transform.position + new Vector3(art >= 12 ? 0 : flip ? -.1f : .1f, .055f);
        decor._art.enabled = _visible;
        decor._variant = variant;
    }

    private static bool Free(MapCell cell) =>
        cell.Hollow && cell.IsEnemyTerrain && !cell.EntityInside && cell.ColorNow == cell.DefaultColor;

    private void LateUpdate()
    {
        bool show = _visible && Free(_cell);
        // Field objects and highlights can appear after the floor is populated.
        for (int i = 0; show && i < _cell.transform.childCount; i++)
        {
            Transform item = _cell.transform.GetChild(i);
            if (item != transform && item != _stone && item.gameObject.activeSelf &&
                item.TryGetComponent<SpriteRenderer>(out var overlay) && overlay.enabled)
            {
                show = false;
            }
        }
        _art.enabled = show;
    }
}
