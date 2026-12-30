using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

// Значки не занимают клетку и не участвуют в поиске пути. Один пул на весь этаж.
internal sealed class DeepMarks
{
    private sealed class Pin
    {
        internal readonly SpriteRenderer Icon;
        internal readonly TextMeshPro Value;

        internal Pin(Transform parent)
        {
            Icon = new GameObject("Deep mark").AddComponent<SpriteRenderer>();
            Icon.transform.SetParent(parent, false);
            Value = new GameObject("Deep count", typeof(RectTransform)).AddComponent<TextMeshPro>();
            Value.transform.SetParent(parent, false);
            Value.rectTransform.sizeDelta = new Vector2(.53f, .22f);
            Value.alignment = TextAlignmentOptions.Midline;
            Value.font = SagaHud.Font;
            Value.fontSize = 2.45f;
            Value.fontStyle = FontStyles.Bold;
            Value.outlineWidth = .28f;
            Value.outlineColor = new Color32(17, 15, 21, 255);
            Value.color = new Color32(255, 246, 191, 255);
            Value.sortingOrder = 76;
            Value.textWrappingMode = TextWrappingModes.NoWrap;
        }

        internal void Hide()
        {
            Icon.enabled = false;
            Value.enabled = false;
        }
    }

    private readonly Map _map;
    private readonly Transform _root;
    private readonly List<Pin> _pins = new();
    private readonly List<MapCell> _tiles = new();
    private int _used;

    internal DeepMarks(Map map)
    {
        _map = map;
        _root = new GameObject("Deep marks").transform;
        _root.SetParent(map.transform, true);
    }

    private void Mark(MapCell cell, Sprite sprite, float x, float y, float size,
        string count = null, float opacity = 1, Feat? talent = null, DeepTrial trial = DeepTrial.None)
    {
        if (!cell) return;
        if (_used == _pins.Count) _pins.Add(new Pin(_root));
        var pin = _pins[_used++];
        pin.Icon.enabled = true;
        pin.Icon.color = new Color(1, 1, 1, opacity);
        SagaArt.Fit(pin.Icon, sprite, size, size, 75);
        pin.Icon.transform.position = cell.transform.position + new Vector3(x, y);
        pin.Value.enabled = !string.IsNullOrEmpty(count);
        if (pin.Value.enabled)
        {
            pin.Value.text = count;
            pin.Value.transform.position = pin.Icon.transform.position + Vector3.down * (size * .5f);
        }
        cell.DeepTalent = talent;
        cell.DeepTrial = trial;
        _tiles.Add(cell);
    }

    private void Reset()
    {
        foreach (var cell in _tiles)
        {
            if (!cell) continue;
            cell.DeepTalent = null;
            cell.DeepTrial = DeepTrial.None;
        }
        _tiles.Clear();
        _used = 0;
    }

    internal void Clear()
    {
        Reset();
        if (_root) Object.Destroy(_root.gameObject);
    }

    internal void Draw(DeepBattle battle, RunSkills skills)
    {
        Reset();
        var state = battle.State;
        if (battle.Carrier)
        {
            bool hunt = state.Trial == DeepTrial.Hunt;
            Mark(battle.Carrier.ThisMapSell, DeepRules.Icon(state.Trial), -.4f, .38f, .34f,
                hunt && battle.Fast ? ">>" : null, trial: state.Trial);
            if (!hunt)
            {
                foreach (var actor in _map.entitiesOnMap)
                {
                    if (actor is Enemy enemy && battle.Protected(enemy))
                        Mark(enemy.ThisMapSell, GuardianShield.Icon, -.4f, .34f, .27f, trial: state.Trial);
                }
            }
        }
        if (battle.Marked)
        {
            int left = skills.Remaining(Feat.HuntSeal);
            Mark(battle.Marked.ThisMapSell, Feats.Icon(Feat.HuntSeal), .39f, .36f, .31f,
                left <= 5 ? new string('|', left) : left.ToString(), talent: Feat.HuntSeal);
        }
        if (state.Steps.Count > 0)
        {
            Mark(_map.GetPlayerCell(), Feats.Icon(Feat.ThunderRing), .41f, .36f, .29f,
                state.Steps.Count + "/" + DeepRules.Runes, talent: Feat.ThunderRing);
        }
        if (state.Banner > 0)
        {
            Mark(_map.GetCellWithNumber(state.Banner), Feats.Icon(Feat.ReturnBanner), -.37f, .07f, .38f,
                state.Kills + "/" + DeepRules.Kills, state.Kills < DeepRules.Kills ? .61f : 1, Feat.ReturnBanner);
        }
        if (state.Smoke > 0)
            Mark(_map.GetCellWithNumber(state.Smoke), Feats.Icon(Feat.SmokeTrail), 0, .04f, .59f,
                opacity: .73f, talent: Feat.SmokeTrail);
        foreach (var crack in state.Rifts)
            Mark(_map.GetCellWithNumber(crack.Cell), Feats.Icon(Feat.FlameLegacy), .29f, -.06f, .39f,
                crack.Left.ToString(), talent: Feat.FlameLegacy);
        foreach (int address in state.Rain)
            Mark(_map.GetCellWithNumber(address), DeepRules.Icon(DeepTrial.Rain), -.07f, .16f, .62f, trial: DeepTrial.Rain);
        for (int i = _used; i < _pins.Count; i++) _pins[i].Hide();
    }

    internal void Impact(List<int> addresses)
    {
        foreach (int address in addresses)
        {
            var cell = _map.GetCellWithNumber(address);
            if (!cell) continue;
            var spark = new GameObject("Rain impact").AddComponent<SpriteRenderer>();
            spark.transform.SetParent(cell.transform, false);
            SagaArt.Fit(spark, Feats.Icon(Feat.FlameLegacy), .54f, .54f, 85);
            spark.transform.position = cell.transform.position + Vector3.up * 1.25f;
            DOTween.Sequence().SetLink(spark.gameObject)
                .Append(spark.transform.DOMove(cell.transform.position, .14f).SetEase(Ease.InQuad))
                .Append(spark.DOFade(0, .17f))
                .Join(spark.transform.DOScale(spark.transform.localScale * 1.45f, .17f))
                .OnComplete(() => Object.Destroy(spark.gameObject));
        }
    }
}
