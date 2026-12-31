using TMPro;
using UnityEngine;

// The two counters separate on a marked cell so the boss warning keeps the lower right.
internal sealed class AllyBadge
{
    private readonly AllyUnit _unit;
    private readonly Transform _life;
    private readonly Transform _attack;
    private readonly TextMeshPro _health;
    private readonly TextMeshPro _power;
    private readonly SpriteRenderer _weapon;
    private readonly TextMeshPro _guard;
    private readonly SpriteRenderer[] _arrows;
    private int _hp = -1;
    private int _damage = -1;
    private int _armour = -1;
    private int _remaining = -1;
    private bool _knife;
    private bool _stacked;

    internal static string Rank(int level) => level switch
    {
        1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => "V"
    };

    internal AllyBadge(AllyUnit unit)
    {
        _unit = unit;
        _life = Plate("AllyHealth", -.245f, -.276f);
        Art(_life, "Heart", SagaArt.Item(8), -.133f, 0, .165f, .16f);
        _health = Label(_life, "Health", .081f, HubUi.Mint);
        _attack = Plate("AllyAttack", .245f, -.276f);
        _weapon = Art(_attack, "Weapon", unit.Id == 1 ? ForgeHint.Art("combat_bow") : SagaArt.Item(3),
            -.126f, 0, .19f, .18f);
        _power = Label(_attack, "Damage", .084f, SagaMenu.Cream);

        if (unit.Id == 0)
        {
            var armour = Plate("AllyArmour", -.385f, -.019f);
            Art(armour, "Shield", GuardianShield.Icon, -.1f, 0, .167f, .181f);
            _guard = Label(armour, "Armour", .091f, new Color32(146, 223, 255, 255));
        }
        else if (unit.Id == 1)
        {
            var quiver = Plate("Quiver", -.402f, .012f);
            _arrows = new SpriteRenderer[Fellowship.ArrowLimit];
            float spacing = Mathf.Min(.105f, .41f / _arrows.Length);
            for (int i = 0; i < _arrows.Length; i++)
            {
                float x = spacing * (i - (_arrows.Length - 1) * .5f);
                var arrow = Art(quiver, "Arrow " + i, SagaArt.Item(6), x, 0, .218f, .08f);
                arrow.transform.localRotation = Quaternion.Euler(0, 0, 90);
                _arrows[i] = arrow;
            }
        }
        else
        {
            var rank = Label(Plate("RogerRank", -.398f, -.019f), "Level", 0, SagaMenu.Gold);
            rank.text = Rank(Fellowship.Level(2));
            rank.fontSize = 2.26f;
        }
        Refresh();
    }

    internal void Refresh()
    {
        bool stacked = _unit.ThisMapSell.TryGetComponent<BossMark>(out var warning) && warning.HasDamage;
        if (_stacked != stacked)
        {
            _stacked = stacked;
            _life.localPosition = stacked ? new Vector3(-.2f, -.314f) : new Vector3(-.245f, -.276f);
            _attack.localPosition = stacked ? new Vector3(-.071f, -.069f) : new Vector3(.245f, -.276f);
        }
        SetNumber(_health, ref _hp, _unit.XP);
        if (_guard) SetNumber(_guard, ref _armour, _unit.Guard);
        bool knife = _unit.UsingKnife;
        SetNumber(_power, ref _damage, knife ? _unit.KnifeDamage : _unit.ShotDamage);
        if (_arrows == null) return;
        if (_knife != knife)
        {
            _knife = knife;
            SagaArt.Fit(_weapon, ForgeHint.Art(knife ? "combat_knife" : "combat_bow"), .19f, .18f, 68);
        }
        if (_remaining == _unit.Arrows) return;
        _remaining = _unit.Arrows;
        for (int i = 0; i < _arrows.Length; i++)
        {
            _arrows[i].color = i < _remaining ? Color.white : new Color32(137, 161, 174, 123);
        }
    }

    private Transform Plate(string name, float x, float y)
    {
        var root = new GameObject(name).transform;
        root.SetParent(_unit.transform, false);
        root.localPosition = new Vector3(x, y);
        var plate = Art(root, "Ribbon", SagaArt.Plate(7), 0, 0, .525f, .26f);
        plate.sortingOrder = 65;
        return root;
    }

    private static SpriteRenderer Art(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
    {
        var art = new GameObject(name).AddComponent<SpriteRenderer>();
        art.transform.SetParent(parent, false);
        SagaArt.Fit(art, sprite, w, h, 68);
        art.transform.localPosition = new Vector3(x, y);
        return art;
    }

    private static TextMeshPro Label(Transform parent, string name, float x, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.transform.localPosition = new Vector3(x, 0);
        text.rectTransform.sizeDelta = new Vector2(.31f, .235f);
        text.font = SagaHud.Readable;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Midline;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.sortingOrder = 69;
        text.color = color;
        return text;
    }

    private static void SetNumber(TextMeshPro label, ref int previous, int value)
    {
        if (previous == value) return;
        previous = value;
        label.text = ForgeHud.Compact(value);
        label.fontSize = Mathf.Min(2.42f, 4.27f / label.text.Length);
    }
}
