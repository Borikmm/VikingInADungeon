using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A read-only view of the next hit, before the target's own defenses.
internal sealed class DamageMedallion
{
    private readonly TMP_Text _amount;
    private readonly Image _weapon;
    private readonly Image _flight;
    private readonly DamageHint _hint;
    internal static Sprite Fist => SagaArt.Slice("Fist", 0, new Rect(0, 0, 256, 256), 256, 256);

    public DamageMedallion(Transform parent)
    {
        // UI-01 «Кузница». The frame and socket are fixed. Weapon, label and value remain independent.
        var plate = SagaArt.Slice("ForgePanel", 0, new Rect(0, 0, 2042, 770), 2042, 770);
        var disc = SagaHud.Image(parent, "DamageMedallion", plate).transform;
        SagaHud.Place(disc, 0, 1, 309, 119, 171, -284);
        _weapon = SagaHud.Image(disc, "HeldWeapon", null);
        _weapon.preserveAspect = true;
        _flight = SagaHud.Image(disc, "ThrowPreview", SagaArt.Item(6));
        _flight.preserveAspect = true;
        SagaHud.Place(_flight.transform, .5f, .5f, 45, 14, -87.6f, -23.5f);
        Caption(disc, DataBook.Text("DamageMedallion.01", "Атака"), 43, 9, 2, 104).color = Color.white;
        _amount = Caption(disc, "", 83, 103, 2, 55);
        _amount.name = "DamageValue";
        _amount.fontSizeMin = 23;
        _amount.color = Color.black;
        _amount.rectTransform.sizeDelta = new Vector2(55, 86);
        _amount.raycastTarget = true;
        _hint = _amount.gameObject.AddComponent<DamageHint>();
        _hint.AddSocket((RectTransform)disc);
    }

    private static TMP_Text Caption(Transform parent, string title, float size, float x, float y, float width)
    {
        var label = SagaHud.Text(parent, title, size);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Midline;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .8f;
        label.fontSizeMax = size;
        SagaHud.Place(label.transform, .5f, .5f, width, size * 1.45f, x, y);
        return label;
    }

    private static Sprite Axe(int tier) => tier == 0
        ? SagaArt.Slice("ForgeAxe", 0, new Rect(0, 0, 366, 431), 366, 431)
        : HubArt.Weapon(tier);

    public void Refresh(Player player, bool knifeUnlocked)
    {
        var build = player.Build;
        Sprite weapon;
        bool throwing = player.HasAxe && player.ModeNow is PlayerVikingRangeAttackMode;
        int tier = Expedition.Axe?.Tier ?? 0;
        HitPower hit;
        bool useKnife = knifeUnlocked && (player.ModeNow is PlayerAttackMode || !build.CanShoot);
        if (player is PlayerArcher && !useKnife)
        {
            weapon = HubArt.Weapon(tier, true);
            hit = build.ShotPreview;
        }
        else if (throwing)
        {
            weapon = Axe(tier);
            hit = build.ThrowPreview(player.ThrowPower);
        }
        else
        {
            weapon = player is PlayerArcher ? SagaArt.Symbol(6) :
                player.HasAxe ? Axe(tier) : Fist;
            hit = build.MeleePreview(player.MeleePower, player.HasAxe);
        }

        int damage = hit.Total;
        _flight.enabled = throwing;
        _weapon.sprite = weapon;
        float size = throwing ? 48 : 66;
        SagaHud.Place(_weapon.transform, .5f, .5f, size, size, -87.6f, throwing ? 9.6f : 2);
        _amount.text = damage > 0 ? damage.ToString() : "—";
        _amount.rectTransform.anchoredPosition = new Vector2(damage >= 10 ? 105 : 103, 2);
        _amount.fontSizeMax = damage >= 10 ? 53 : 83;
        _hint.Display(hit, weapon);
    }
}

// During reward inspection a transparent UI copy catches the same hovers, without sending
// clicks through the reward overlay to the player. The amount and weapon have separate targets.
internal sealed class DamageHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private HitPower _hit;
    private Sprite _weapon;
    private bool _socket;
    private DamageHint _other;
    private ForgeHint _sheet;

    internal void AddSocket(RectTransform disc)
    {
        _other = HoverArea(disc, "WeaponSocket");
        _other._socket = true;
        SagaHud.Place(_other.transform, .5f, .5f, 90, 90, -87.6f, 2);
    }

    private static DamageHint HoverArea(Transform parent, string id)
    {
        var area = SagaHud.Image(parent, id, null);
        area.color = Color.clear;
        area.canvasRenderer.cullTransparentMesh = false;
        area.raycastTarget = true;
        return area.gameObject.AddComponent<DamageHint>();
    }

    internal static DamageHint Inspect(Transform panel)
    {
        var source = panel.parent.GetComponentInChildren<DamageHint>();
        if (!source) return null;
        var hint = Copy(panel, source, "InspectDamage");
        hint._other = Copy(hint.transform, source._other, "InspectWeapon");
        hint.Display(source._hit, source._weapon);
        return hint;

        static DamageHint Copy(Transform host, DamageHint original, string id)
        {
            var copy = HoverArea(host, id);
            copy._socket = original._socket;
            ((RectTransform)copy.transform).sizeDelta = ((RectTransform)original.transform).rect.size;
            copy.transform.position = original.transform.position;
            return copy;
        }
    }

    internal void Display(HitPower hit, Sprite weapon)
    {
        if (_other) _other.Display(hit, weapon);
        bool refresh = _sheet && _sheet.isActiveAndEnabled && (_weapon != weapon || !_hit.Equals(hit));
        _hit = hit;
        _weapon = weapon;
        if (refresh)
        {
            Hide();
            Show();
        }
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (!_sheet || !_sheet.isActiveAndEnabled) Show();
    }

    public void OnPointerExit(PointerEventData data) => Hide();

    private void OnDisable() => Hide();

    private void Hide()
    {
        if (_sheet)
        {
            _sheet.Hide();
            _sheet = null;
        }
    }

    private string WeaponName() => _hit.Kind switch
    {
        HitKind.Fist => DataBook.Text("Damage.Unarmed", "Кулак"),
        HitKind.Knife => DataBook.Text("QuestPanel.27", "Нож"),
        HitKind.Shot => Expedition.Axe?.Name ?? DataBook.Text("HubShop.40", "Простой лук"),
        _ => Expedition.Axe?.Name ?? DataBook.Text("HubShop.41", "Простой топор")
    };

    private void Show()
    {
        if (_socket)
        {
            _sheet = ForgeHint.Open(transform, "WeaponHint");
            _sheet.Frame(488, 108, WeaponName(), _weapon);
            return;
        }
        _sheet = ForgeHint.Open(transform, "DamageBreakdown");
        (string action, string key) = _hit.Kind switch
        {
            HitKind.Throw => (DataBook.Text("TacticsLesson.01", "Бросок топора"), "combat_throw"),
            HitKind.Shot => (DataBook.Text("PathGuide.41", "Выстрел"), "combat_bow"),
            HitKind.Fist => (DataBook.Text("Damage.Fist", "Удар кулаком"), "combat_fist"),
            HitKind.Knife => (DataBook.Text("QuestPanel.27", "Нож"), "combat_knife"),
            _ => (DataBook.Text("Damage.Axe", "Удар топором"), "combat_axe")
        };
        var icon = ForgeHint.Art(key);
        float w = 488;
        if (_hit.Total <= 0)
        {
            _sheet.Frame(w, 190, action, icon, true);
            var empty = _sheet.Text("Empty", DataBook.Text("Damage.Empty", "Нет стрел"), 29,
                ForgeHint.Muted, TextAlignmentOptions.Midline);
            ForgeHint.Put(empty, 20, 135, w - 40, 55);
            return;
        }

        var rows = new List<(TMP_Text Label, TMP_Text Number, Sprite Icon, float ValueWidth)>(13);
        Row("Base", DataBook.Text("Damage.Base", "Базовый урон"), _hit.Base, icon);
        Row("Weapon", DataBook.Text("HubShop.43", "Оружие"), _hit.Weapon, _weapon);
        Row("Edge", DataBook.Text("VikingRewardsManager.57", "Заточка"), _hit.Edge, ForgeHint.Art("combat_blade"));
        Row("Path", PathGuide.PathName(_hit.Path, _hit.Kind == HitKind.Shot), _hit.PathBonus, ForgeHint.Art("combat_helm"));
        Row("Fury", DataBook.Text("VikingRewardsManager.24", "Ярость"), _hit.Fury, ForgeHint.Art("talents_fury"));
        Row("Swing", DataBook.Text("VikingRewardsManager.30", "Размах"), _hit.Swing, ForgeHint.Art("talents_swing"));
        Row("Aim", _hit.Ambush ? DataBook.Text("VikingRewardsManager.33", "Засада") :
            DataBook.Text("PathGuide.28", "Прицел"), _hit.Aim, ForgeHint.Art(_hit.Ambush ? "talents_ambush" : "combat_bow"));
        Row("MovingShot", DataBook.Text("VikingRewardsManager.37", "На бегу"), _hit.MovingShot, ForgeHint.Art("talents_movingShot"));
        Row("Charge", Feats.Name(Feat.Charge), _hit.Charge, ForgeHint.Art("talents_Charge"));
        Row("Grit", Feats.Name(Feat.Grit), _hit.Grit, ForgeHint.Art("talents_Grit"));
        Row("Rune", DataBook.Text("Damage.Rune", "Руна удара"), _hit.Rune, ForgeHint.Art("combat_rune"));
        Row("Strike", DataBook.Text("VikingRewardsManager.81", "Натиск"), _hit.Strike, ForgeHint.Art("talents_strike"));
        Row("Potion", DataBook.Text("Damage.Potion", "Зелье силы"), _hit.Potion, ForgeHint.Art("combat_potion"));

        var note = _sheet.Text("Note", DataBook.Text("Damage.Foot", "До защиты врага и бонусов по цели"),
            22, ForgeHint.Muted, TextAlignmentOptions.Midline);
        int pitch, height, lines;
        while (true)
        {
            int count = 0;
            foreach (var row in rows)
            {
                count += ForgeHint.Wrap(row.Label, w - 132 - row.ValueWidth, 38);
            }
            lines = ForgeHint.Wrap(note, w - 65, 26);
            int fixedHeight = 214 + 26 * lines;
            pitch = Mathf.Clamp((760 - fixedHeight) / count, 38, 43);
            height = fixedHeight + count * pitch;
            if (height <= 760 || w >= 760) break;
            w = Mathf.Min(w + 68, 760);
        }

        _sheet.Frame(w, height, action, icon, true);
        float y = 106;
        foreach (var row in rows)
        {
            float block = row.Label.textInfo.lineCount * pitch;
            float center = y + Mathf.Floor(block / 2);
            ForgeHint.Icon(_sheet.transform, row.Icon, row.Label.name + "Icon", 51, center, 36);
            ForgeHint.Put(row.Label, 80, center, w - 132 - row.ValueWidth, block);
            ForgeHint.Put(row.Number, w - 38 - row.ValueWidth, center, row.ValueWidth, 43);
            float start = Mathf.Ceil(92 + row.Label.renderedWidth);
            float end = Mathf.Min(w - 98, w - 52 - row.ValueWidth);
            if (end - start >= 5)
            {
                _sheet.Piece("damage_dots", start, center + 3, end - start, 4).type = Image.Type.Tiled;
            }
            y += block;
        }

        y += 9;
        var total = _sheet.Text("TotalValue", _hit.Total.ToString(), 44, new Color32(23, 14, 10, 255),
            TextAlignmentOptions.Midline);
        float extra = Mathf.Max(0, ForgeHint.Width(total) - 78);
        _sheet.Piece("damage_total", 24, y - 2, w - 48, 65);
        _sheet.Piece("damage_value", w - 155 - extra, y - 1, 130 + extra, 63);
        var caption = _sheet.Text("Total", DataBook.Text("Damage.Total", "Итого"), 32, ForgeHint.Gold);
        caption.enableAutoSizing = true;
        ForgeHint.Put(caption, 48, y + 31, w - 215 - extra, 58);
        total.transform.SetAsLastSibling();
        ForgeHint.Put(total, w - 129 - extra, y + 31, 86 + extra, 62);
        ForgeHint.Put(note, 32.5f, y + 87 + (lines - 1) * 13, w - 65, lines * 26 + 6);

        void Row(string id, string name, int amount, Sprite symbol)
        {
            bool bonus = id != "Base";
            if (bonus && amount == 0) return;
            var label = _sheet.Text(id, name, 28, ForgeHint.Ink);
            string number = bonus && amount > 0 ? "+" + amount : amount.ToString();
            var value = _sheet.Text(id + "Value", number, 30, bonus ? ForgeHint.Bonus : ForgeHint.Ink,
                TextAlignmentOptions.MidlineRight);
            rows.Add((label, value, symbol, ForgeHint.Width(value) + 2));
        }
    }
}
