using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Attached to the existing collider. The marker never substitutes a tile or a movement target.
internal sealed class BossMark : MonoBehaviour
{
    internal sealed class Signal
    {
        internal BossMotion Owner;
        internal string Clip;
        internal int Damage;
        internal float Angle;
        internal BossMark Mark;
        internal MapCell Cell => Mark.Cell;
        internal bool Visible => Mark && Mark.Top == this;
    }

    private readonly List<Signal> _signals = new();
    private TextMeshPro _number;
    private ForgeHint _hint;
    private MapCell _cell;
    internal MapCell Cell => _cell;
    internal bool HasDamage => Top != null && Top.Damage > 0;
    private Signal Top => _signals.Count == 0 ? null : _signals[0];

    internal static BossMark On(MapCell cell)
    {
        if (cell.TryGetComponent<BossMark>(out var existing)) return existing;
        var marker = cell.gameObject.AddComponent<BossMark>();
        marker._cell = cell;
        return marker;
    }

    internal Signal Add(BossMotion owner, string clip, int damage, float angle)
    {
        var signal = new Signal { Owner = owner, Clip = clip, Damage = damage, Angle = angle, Mark = this };
        int priority = clip switch { "trail" => 0, "echo" => 1, _ => 2 };
        int i = 0;
        while (i < _signals.Count && (_signals[i].Clip switch { "trail" => 0, "echo" => 1, _ => 2 }) > priority) i++;
        _signals.Insert(i, signal);
        Refresh();
        return signal;
    }

    internal void Remove(Signal signal)
    {
        _signals.Remove(signal);
        Refresh();
    }

    internal void Refresh()
    {
        OnMouseExit();
        if (!HasDamage)
        {
            if (_number) _number.gameObject.SetActive(false);
            return;
        }
        if (!_number)
        {
            _number = new GameObject("Threat", typeof(RectTransform)).AddComponent<TextMeshPro>();
            _number.transform.SetParent(transform, true);
            _number.transform.position = transform.position + new Vector3(.3f, -.21f, 0);
            _number.rectTransform.sizeDelta = new Vector2(.64f, .34f);
            _number.font = SagaHud.Readable;
            _number.fontStyle = FontStyles.Bold;
            _number.textWrappingMode = TextWrappingModes.NoWrap;
            _number.alignment = TextAlignmentOptions.Center;
            _number.fontSize = 2.85f;
            _number.outlineColor = new Color32(62, 6, 0, 255);
            _number.outlineWidth = .4f;
            _number.sortingOrder = 91;
        }
        _number.gameObject.SetActive(true);
        _number.text = Top.Damage.ToString();
    }

    private void OnMouseEnter()
    {
        if (Time.timeScale <= 0 || (EventSystem.current && EventSystem.current.IsPointerOverGameObject())) return;
        if (_cell.GlacierIndex == 0 && Top == null) return;
        _hint = ForgeHint.Open(transform, "DangerHint", ForgeHint.Anchor.Ground);
        if (_cell.GlacierIndex > 0)
        {
            _hint.Describe(DataBook.Text("Boss.Glacier", "Ледяная глыба"),
                BossAtlas.Current["rock" + (_cell.GlacierIndex - 1)].Sprite,
                DataBook.Text("Boss.GlacierHint", "Преграждает путь. Если Ярл врежется в глыбу, он разобьёт её и потеряет броню или здоровье."));
        }
        else if (Top.Clip == "trail")
        {
            _hint.Describe(DataBook.Text("Boss.Trail", "Огненный след"), BossAtlas.Current["Fire/Crack"].Sprite,
                DataBook.Text("Boss.TrailHint", "Клетка безопасна, пока на ней нет предупреждения об ударе."));
        }
        else
        {
            _hint.Describe(DataBook.Text("Boss.Warning", "Угроза"), BossAtlas.Current["Target"].Sprite,
                DataBook.Format("Boss.WarningHint", $"Урон на этой клетке после хода героя — {Top.Damage}."),
                effectText: Top.Owner.Title);
        }
    }

    private void OnMouseExit()
    {
        if (_hint) _hint.Hide();
        _hint = null;
    }

    private void OnDisable() => OnMouseExit();
}
