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
        _hint.Display(hit);
    }
}

internal sealed class DamageHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float Width = 470;
    private const float LineHeight = 38;
    private HitPower _hit;
    private RectTransform _sheet;

    // The inspection overlay blocks all gameplay controls. Mirror just the amount's
    // hover area on top of it without forwarding clicks to the hero or the board.
    internal static DamageHint Inspect(Transform panel)
    {
        var source = panel.parent.GetComponentInChildren<DamageHint>();
        if (!source)
        {
            return null;
        }
        var area = SagaHud.Image(panel, "InspectDamage", null);
        area.color = new Color(0, 0, 0, .01f);
        area.raycastTarget = true;
        area.rectTransform.sizeDelta = ((RectTransform)source.transform).rect.size;
        area.transform.position = source.transform.position;
        var hint = area.gameObject.AddComponent<DamageHint>();
        hint.Display(source._hit);
        return hint;
    }

    internal void Display(HitPower hit)
    {
        _hit = hit;
        if (_sheet)
        {
            Hide();
            Show();
        }
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (!_sheet)
        {
            Show();
        }
    }

    public void OnPointerExit(PointerEventData data) => Hide();

    private void OnDisable() => Hide();

    private void Hide()
    {
        if (_sheet)
        {
            _sheet.gameObject.SetActive(false);
            Destroy(_sheet.gameObject);
            _sheet = null;
        }
    }

    private void Show()
    {
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        var paper = SagaHud.Image(canvas.transform, "DamageBreakdown", null);
        paper.color = new Color32(4, 22, 26, 251);
        _sheet = paper.rectTransform;
        string action = _hit.Kind switch
        {
            HitKind.Throw => DataBook.Text("TacticsLesson.01", "Бросок топора"),
            HitKind.Shot => DataBook.Text("PathGuide.41", "Выстрел"),
            HitKind.Fist => DataBook.Text("Damage.Fist", "Удар кулаком"),
            HitKind.Knife => DataBook.Text("QuestPanel.27", "Нож"),
            _ => DataBook.Text("Damage.Axe", "Удар топором")
        };
        Label("Action", action, 35, 0, 35, Width - 48, SagaMenu.Gold);
        float y = 89;
        if (_hit.Total > 0)
        {
            Rule(64);
            Row("Base", DataBook.Text("Damage.Base", "Базовый урон"), _hit.Base, false);
            Row("Weapon", DataBook.Text("HubShop.43", "Оружие"), _hit.Weapon);
            Row("Edge", DataBook.Text("VikingRewardsManager.57", "Заточка"), _hit.Edge);
            Row("Path", PathGuide.PathName(_hit.Path, _hit.Kind == HitKind.Shot), _hit.PathBonus);
            Row("Fury", DataBook.Text("VikingRewardsManager.24", "Ярость"), _hit.Fury);
            Row("Swing", DataBook.Text("VikingRewardsManager.30", "Размах"), _hit.Swing);
            Row("Aim", _hit.Ambush ? DataBook.Text("VikingRewardsManager.33", "Засада") :
                DataBook.Text("PathGuide.28", "Прицел"), _hit.Aim);
            Row("MovingShot", DataBook.Text("VikingRewardsManager.37", "На бегу"), _hit.MovingShot);
            Row("Charge", Feats.Name(Feat.Charge), _hit.Charge);
            Row("Grit", Feats.Name(Feat.Grit), _hit.Grit);
            Row("Rune", DataBook.Text("Damage.Rune", "Руна удара"), _hit.Rune);
            Row("Strike", DataBook.Text("VikingRewardsManager.81", "Натиск"), _hit.Strike);
            Row("Potion", DataBook.Text("Damage.Potion", "Зелье силы"), _hit.Potion);
            Rule(y - 12);
            y += 17;
            Row("Total", DataBook.Text("Damage.Total", "Итого"), _hit.Total, false);
            Label("Note", DataBook.Text("Damage.Foot", "До защиты врага и бонусов по цели"),
                22, 0, y, Width - 40, SagaMenu.Cream);
        }
        else
        {
            Label("Empty", DataBook.Text("Damage.Empty", "Нет стрел"), 29, 0, y, Width - 40, SagaMenu.Cream);
        }
        float height = y + 32;
        SagaHud.Place(_sheet, 0, 1, Width, height, 343 + Width / 2, -188 - height / 2);
        SagaHud.GoldBorder(_sheet);

        void Row(string id, string name, int amount, bool bonus = true)
        {
            if (bonus && amount == 0)
            {
                return;
            }
            bool total = id == "Total";
            Color ink = total ? SagaMenu.Gold : Color.white;
            var label = Label(id, name, total ? 32 : 28, -47, y, 318, ink);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            string number = bonus && amount > 0 ? "+" + amount : amount.ToString();
            var value = Label(id + "Value", number, total ? 34 : 30, 166, y, 80,
                bonus ? new Color32(127, 243, 217, 255) : ink);
            value.alignment = TextAlignmentOptions.MidlineRight;
            y += LineHeight;
        }
    }

    private void Rule(float y)
    {
        var line = SagaHud.Image(_sheet, "Divider", null);
        line.color = new Color32(199, 144, 59, 198);
        SagaHud.Place(line.transform, .5f, 1, Width - 50, 2, 0, -y);
    }

    private TMP_Text Label(string id, string text, float size, float x, float y, float width, Color ink)
    {
        var label = SagaHud.Text(_sheet, text, size);
        label.name = id;
        LessonCard.Readable(label, size);
        label.color = ink;
        SagaHud.Place(label.transform, .5f, 1, width, size + 11, x, -y);
        return label;
    }
}
