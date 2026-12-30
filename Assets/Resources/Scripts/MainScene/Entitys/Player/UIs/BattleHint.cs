using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class BattleHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private ForgeHint.Anchor _anchor = ForgeHint.Anchor.Status;
    private string _id;
    private Action<ForgeHint> _draw;
    private ForgeHint _sheet;
    private GearItem _item;
    private bool _wallet;
    private int _shownGems;
    private bool _hovered;

    internal static BattleHint Attach(Image source)
    {
        source.raycastTarget = true;
        var hint = source.gameObject.AddComponent<BattleHint>();
        hint._id = source.name + "Hint";
        return hint;
    }

    internal static void Wallet(Image plate)
    {
        // A separate hit area keeps slots under the wallet from also opening the gem count.
        var area = SagaHud.Image(plate.transform, "Wallet", null);
        area.color = Color.clear;
        area.canvasRenderer.cullTransparentMesh = false;
        SagaHud.Place(area.transform, .5f, .5f, plate.rectTransform.rect.width, plate.rectTransform.rect.height);
        var hint = Attach(area);
        hint._anchor = ForgeHint.Anchor.Sidebar;
        hint._wallet = true;
    }

    internal static void Rune(Image source, bool power, Player player = null)
    {
        var hint = Attach(source);
        hint._anchor = player ? ForgeHint.Anchor.Status : ForgeHint.Anchor.Choice;
        hint._draw = tip => DescribeRune(tip, power, player ? player.Build : null);
    }

    internal static BattleHint ShowGroundRune(FloorPickup source) =>
        Ground(source, "GroundRuneHint", tip => DescribeRune(tip, source.Kind == FloorObject.Power, null, source));

    internal static BattleHint ShowGroundShield(GuardianShield source) =>
        Ground(source, "GroundShieldHint", tip => tip.Describe(ShieldHint.Title, GuardianShield.Icon,
            DataBook.Text("PathGuide.11", "Шагни на щит, чтобы снова защищаться.")));

    internal static BattleHint ShowDeep(MapCell cell)
    {
        var trial = cell.DeepTrial;
        if (trial != DeepTrial.None)
            return Ground(cell, "DeepTrialHint", tip => tip.Describe(DeepGuide.Name(trial), DeepRules.Icon(trial),
                DeepGuide.Rule(trial), DeepGuide.Hint(trial)));
        var hero = cell.GetComponentInParent<Map>()?.Model.Player;
        var talent = TalentLesson.ForFeat(hero ? hero.Build.Skills : null, cell.DeepTalent.Value);
        return Ground(cell, "DeepTalentHint", tip => tip.Talent(talent));
    }

    private static BattleHint Ground(Component source, string id, Action<ForgeHint> describe)
    {
        if (!source.TryGetComponent<BattleHint>(out var hint))
        {
            hint = source.gameObject.AddComponent<BattleHint>();
            hint._id = id;
            hint._anchor = ForgeHint.Anchor.Ground;
        }
        hint._draw = describe;
        hint.Show();
        return hint;
    }

    private static void DescribeRune(ForgeHint tip, bool power, RunBuild build, FloorPickup pickup = null)
    {
        string title = power ? DataBook.Text("Damage.Rune", "Руна удара") : DataBook.Text("Rune.Shield", "Руна щита");
        string details = power
            ? DataBook.Format("Rune.PowerHint", $"Следующая атака оружием нанесёт на {RunBuild.RuneDamage} урона больше. За атаку тратится одна руна.")
            : DataBook.Format("Rune.ShieldHint", $"Следующий удар нанесёт на {RunBuild.RuneShield} урона меньше. Если щит Стража отобьёт весь удар, руна сохранится.");
        string status = null;
        bool full = pickup && !pickup.Available;
        if (build != null)
        {
            int amount = power ? build.StrikeRunes : build.ShieldRunes;
            status = DataBook.Format("BattleHint.Runes", $"В запасе — {amount} из {RunBuild.RuneCapacity}");
        }
        else if (full)
        {
            status = DataBook.Text("FloorPickup.01", "Запас полон");
        }
        else if (pickup && pickup.Linked)
        {
            status = DataBook.Text("BattleHint.Twin", "Вторая руна погаснет");
        }
        tip.Describe(title, HubArt.Rune(power ? 1 : 2), TalentText.Emphasize(details), status, disabled: full);
    }

    internal static void Status(TMP_Text label, Action<ForgeHint, Sprite> draw)
    {
        var plate = label.transform.parent;
        var icon = plate.Find("Icon").GetComponent<Image>();
        Attach(plate.GetComponent<Image>())._draw = sheet => draw(sheet, icon.sprite);
    }

    internal static void Backpack(RectTransform slot, GearItem item)
    {
        var hint = Attach(slot.GetComponent<Image>());
        hint._id = "UnpackHint";
        hint._anchor = ForgeHint.Anchor.Backpack;
        hint._draw = tip => tip.Describe(item.Name, HubArt.Icon(item), TalentText.Emphasize(SupplyText(item)),
            DataBook.Text("HubShop.36", "Нажми, чтобы убрать на склад"), mark: "status_ready");
    }

    internal void Supply(GearItem item)
    {
        if (_item == item) return;
        _item = item;
        // A consumed item leaves a different item or an empty slot under the pointer.
        Refresh();
    }

    private static string SupplyText(GearItem item)
    {
        return item.Kind switch
        {
            GearKind.Bomb => DataBook.Format("Bag.Bomb", $"Бомба нанесёт {item.Bonus} урона выбранному врагу и всем врагам в радиусе {DataBook.Int("bomb.radius", 1)} кл. Бросок займёт ход."),
            GearKind.Power => DataBook.Format("Bag.Power", $"Оружие наносит на {item.Bonus} урона больше. Число ходов — {DataBook.Int("potion.power", 3)}."),
            GearKind.Armor => DataBook.Format("Bag.Armor", $"До {item.Bonus} синих сердец защитят красные. Неиспользованные сердца исчезнут в конце этажа."),
            GearKind.Immunity => DataBook.Format("Bag.Immunity", $"Герой не получает урона. Число ходов — {item.Bonus}."),
            _ => item.Description
        };
    }

    public void OnPointerEnter(PointerEventData data)
    {
        _hovered = true;
        Show();
    }

    private void OnDisable() => Leave();
    public void OnPointerExit(PointerEventData data) => Leave();

    internal void Leave()
    {
        _hovered = false;
        if (_sheet) _sheet.Hide();
    }

    internal void Refresh()
    {
        if (!_hovered) return;
        Leave();
        OnPointerEnter(null);
    }

    private void Show()
    {
        if (_sheet || (!_wallet && _item == null && _draw == null)) return;

        _sheet = ForgeHint.Open(transform, _id, _anchor);
        _sheet.Closed += OnClosed;
        if (_wallet)
        {
            _shownGems = Fellowship.Stones;
            _sheet.Wallet(_shownGems);
        }
        else if (_item != null)
        {
            _sheet.Describe(_item.Name, HubArt.Icon(_item), TalentText.Emphasize(SupplyText(_item)));
        }
        else
        {
            _draw(_sheet);
        }
    }

    private void OnClosed()
    {
        _sheet = null;
        _hovered = false;
    }

    private void LateUpdate()
    {
        if (_wallet && _sheet && _shownGems != Fellowship.Stones)
        {
            _shownGems = Fellowship.Stones;
            _sheet.UpdateWallet(_shownGems);
        }
    }
}
