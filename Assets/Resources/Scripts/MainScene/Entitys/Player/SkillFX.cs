using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class SkillFX : MonoBehaviour
{
    private Player _player;
    private RectTransform _board;
    private Camera _camera;
    private Vector2 _measured;
    private ForgeHint _note;
    private Image _step;
    private SkillMarker _looking;
    private SkillMarker _selected;
    private float _next;
    private readonly Dictionary<(MapCell, Feat), SkillMarker> _visible = new();
    private readonly List<(MapCell, Feat)> _remove = new();
    private readonly List<Feat> _stack = new();

    internal static void Signal(BaseEntity target, Feat feat, string value = null) =>
        CombatFloat.Card(target, new[] { feat }, value);

    internal void Init(Player player, Transform canvas)
    {
        _player = player;
        _camera = Camera.main;
        Canvas.willRenderCanvases += UpdateAnchors;
        _board = new GameObject("TalentHints", typeof(RectTransform)).GetComponent<RectTransform>();
        _board.SetParent(canvas, false);
        _board.anchorMin = Vector2.zero;
        _board.anchorMax = Vector2.one;
        _board.sizeDelta = Vector2.zero;
    }

    private void OnDestroy()
    {
        Canvas.willRenderCanvases -= UpdateAnchors;
        if (_board)
        {
            Destroy(_board.gameObject);
        }
    }

    private void LateUpdate()
    {
        if (!_board || !_player || !_camera || !_player.Map)
        {
            return;
        }
        bool active = _player.XP > 0 && !_player.Map.Presenter.ReadingStory && Time.timeScale > 0 &&
            !AchievementsManager.Instance.IsRevealing && !MSManager.MapHollow;
        if (_board.gameObject.activeSelf != active)
        {
            _board.gameObject.SetActive(active);
        }
        if (!active || Time.unscaledTime < _next)
        {
            return;
        }
        _next = Time.unscaledTime + .045f;

        var map = _player.Map;
        var skills = _player.Build.Skills;
        bool choose = _player.CanAction && !_player.IsBusy && map.Events?.Aiming != true &&
            !map.Presenter.SeeEnemysMove;
        bool move = _player.ModeNow is PlayerVikingMoveMode or PlayerArcherMoveMode;
        bool axe = _player.ModeNow is PlayerVikingRangeAttackMode;
        bool weapon = _player.HasAxe || _player.Build.IsArcher;
        foreach (var actor in map.entitiesOnMap)
        {
            if (actor is not Enemy enemy || !enemy || !enemy.IsAlife || !enemy.ThisMapSell)
            {
                continue;
            }
            var cell = enemy.ThisMapSell;
            _stack.Clear();
            if (enemy.Rooted)
            {
                _stack.Add(Feat.Pin);
            }
            if (enemy.Silenced)
            {
                _stack.Add(Feat.Disarm);
            }
            if (enemy.Dented)
            {
                _stack.Add(Feat.Dent);
            }
            if (choose && !move && weapon && map.Presenter.GreenCells.Contains(cell))
            {
                if (skills.Charged)
                {
                    _stack.Add(Feat.Charge);
                }
                if (skills.Grit && !axe)
                {
                    _stack.Add(Feat.Grit);
                }
                if (skills.Ready(Feat.Wall) && BattleSkills.WallBonus(_player, cell, BattleSkills.Behind(_player, cell)))
                {
                    _stack.Add(Feat.Wall);
                }
                var attack = BattleSkills.Healthy(enemy) ? Feat.Pierce : Feat.Finish;
                if (skills.Ready(attack))
                {
                    _stack.Add(attack);
                }
                if (axe && !enemy.Rooted && skills.Ready(Feat.Pin))
                {
                    _stack.Add(Feat.Pin);
                }
            }
            ShowStack(cell);
        }

        if (choose && skills.Ready(Feat.Barrel) && _player.ModeNow is PlayerAttackMode)
        {
            foreach (var cell in map.Presenter.GreenCells)
            {
                if (map.Events?.CanStrikeBarrel(cell) == true)
                {
                    _stack.Clear();
                    _stack.Add(Feat.Barrel);
                    ShowStack(cell);
                }
            }
        }
        if (choose && move && skills.Ready(Feat.Roll))
        {
            foreach (var cell in map.Presenter.GreenCells)
            {
                if (BattleSkills.Distance(cell, _player.ThisMapSell) > 1)
                {
                    _stack.Clear();
                    _stack.Add(Feat.Roll);
                    ShowStack(cell);
                }
            }
        }
        if (skills.Ready(Feat.Stock) && _player.Build.Ward < _player.Build.WardLimit ||
            choose && axe && skills.Ready(Feat.Chips))
        {
            foreach (var row in map.MapCells)
            {
                foreach (var cell in row)
                {
                    if (!cell.HasCrate)
                    {
                        continue;
                    }
                    _stack.Clear();
                    if (skills.Ready(Feat.Stock) && _player.Build.Ward < _player.Build.WardLimit)
                    {
                        _stack.Add(Feat.Stock);
                    }
                    if (choose && axe && skills.Ready(Feat.Chips) && map.Presenter.GreenCells.Contains(cell))
                    {
                        _stack.Add(Feat.Chips);
                    }
                    ShowStack(cell);
                }
            }
        }
        _remove.Clear();
        foreach (var entry in _visible)
        {
            if (entry.Value.Frame != Time.frameCount)
            {
                if (entry.Value == _looking)
                {
                    Close();
                }
                Destroy(entry.Value.gameObject);
                _remove.Add(entry.Key);
            }
        }
        foreach (var key in _remove)
        {
            _visible.Remove(key);
        }
        if (skills.BonusStep && !_step)
        {
            _step = SagaHud.Image(_board, "FreeStep", SagaArt.Plate(4));
            SagaHud.Place(_step.transform, .5f, 0, 670, 62, 0, 180);
            Label(_step, DataBook.Text("SkillFX.01", "Ещё шаг! Нажми на героя, чтобы остаться."), 590, 44, 0, 25);
        }
        if (_step)
        {
            _step.gameObject.SetActive(skills.BonusStep);
        }
    }

    private void ShowStack(MapCell cell)
    {
        if (_stack.Count == 0)
        {
            return;
        }
        Vector2 pt = Center(cell);
        float width = _stack.Count > 3 ? 36 : 43;
        for (int i = 0; i < _stack.Count; i++)
        {
            var feat = _stack[i];
            if (!_visible.TryGetValue((cell, feat), out var marker))
            {
                var image = SagaHud.Image(_board, "Hint." + feat, SagaArt.Plate(4));
                image.raycastTarget = true;
                var icon = SagaHud.Image(image.transform, "Symbol", Feats.Icon(feat));
                icon.preserveAspect = true;
                SagaHud.Place(icon.transform, .5f, .5f, width * .81f, width * .81f);
                marker = image.gameObject.AddComponent<SkillMarker>();
                marker.Owner = this;
                marker.Cell = cell;
                marker.Feat = feat;
                _visible.Add((cell, feat), marker);
            }
            marker.Frame = Time.frameCount;
            float dx = (i - (_stack.Count - 1) * .5f) * width;
            float dy = 56 + Mathf.Sin(Time.unscaledTime * 4f + cell.X) * 3f;
            marker.Offset = new Vector2(dx, dy);
            SagaHud.Place(marker.transform, .5f, .5f, width + 4, width + 4, pt.x + dx, pt.y + dy);
        }
    }

    // The camera is orthographic. A CanvasScaler may resize this frame after LateUpdate
    // (orientation changes and screenshots). Re-align before the canvas is drawn.
    private Vector2 Center(MapCell cell) =>
        (Vector2)(cell.transform.position - _camera.transform.position) *
        (_board.rect.height / (2 * _camera.orthographicSize));

    private void UpdateAnchors()
    {
        if (!_board || !_camera || _board.rect.size == _measured)
        {
            return;
        }
        _measured = _board.rect.size;
        foreach (var marker in _visible.Values)
        {
            if (marker && marker.Cell)
            {
                ((RectTransform)marker.transform).anchoredPosition = Center(marker.Cell) + marker.Offset;
            }
        }
    }

    private static void Label(Image board, string message, float width, float height, float y, float size)
    {
        var label = SagaHud.Text(board.transform, message, size);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16;
        label.fontSizeMax = size;
        SagaHud.Place(label.transform, .5f, .5f, width, height, 0, y);
    }

    internal void Describe(SkillMarker marker, bool pressed)
    {
        if (_selected && !pressed)
        {
            return;
        }
        bool dismiss = pressed && marker == _selected;
        Close();
        if (dismiss || !marker)
        {
            return;
        }
        _looking = marker;
        _selected = pressed ? marker : null;
        _note = ForgeHint.Open(marker.transform, "TalentInfo", ForgeHint.Anchor.Marker);
        _note.Closed += OnClosed;
        _note.Talent(TalentLesson.ForFeat(_player.Build.Skills, marker.Feat));
        if (pressed) _note.Pin();
    }

    private void Close()
    {
        if (_note) _note.Hide();
        OnClosed();
    }

    private void OnClosed()
    {
        _note = null;
        _looking = _selected = null;
    }
}

internal sealed class SkillMarker : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    internal SkillFX Owner;
    internal Feat Feat;
    internal MapCell Cell;
    internal Vector2 Offset;
    internal int Frame;

    public void OnPointerEnter(PointerEventData data) => Owner.Describe(this, false);
    public void OnPointerExit(PointerEventData data) => Owner.Describe(null, false);
    public void OnPointerClick(PointerEventData data) => Owner.Describe(this, true);
}
