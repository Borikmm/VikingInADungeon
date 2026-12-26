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
            int variant = (floor + i * 5) % Variants;
            var decor = new GameObject("Dungeon detail").AddComponent<DungeonDecor>();
            decor.transform.SetParent(cell.transform, false);
            decor._cell = cell;
            decor._stone = cell.transform.Find("Stone");
            decor._art = decor.gameObject.AddComponent<SpriteRenderer>();
            var rect = new Rect(variant % 3 * 128, variant < 3 ? 64 : 0, 128, 64);
            float width = variant is 1 or 3 ? .76f : .65f;
            SagaArt.Fit(decor._art, SagaArt.Slice("DungeonDecor", variant, rect, 384, 128), width, width / 2, 1);
            decor._art.color = new Color(1, 1, 1, .84f);
            decor._art.flipX = random.Next(2) == 1;
            decor.transform.position = cell.transform.position + new Vector3(decor._art.flipX ? -.1f : .1f, .055f);
            decor._art.enabled = _visible;
        }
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
