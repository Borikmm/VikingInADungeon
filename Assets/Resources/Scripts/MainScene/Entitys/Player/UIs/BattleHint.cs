using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class BattleHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private enum Placement
    {
        Status, Wallet, Choice, Ground
    }

    private const float Left = 343;
    private string _title;
    private string _description;
    private Placement _placement;
    private bool _hovered;
    private RectTransform _panel;
    private TMP_Text _gems;
    private int _shownGems;

    internal static BattleHint Attach(Image source)
    {
        source.raycastTarget = true;
        return source.gameObject.AddComponent<BattleHint>();
    }

    internal static void Wallet(Image plate)
    {
        // A separate hit area keeps slots under the wallet from also opening the gem count.
        var area = SagaHud.Image(plate.transform, "Wallet", null);
        area.color = Color.clear;
        area.canvasRenderer.cullTransparentMesh = false;
        SagaHud.Place(area.transform, .5f, .5f, plate.rectTransform.rect.width, plate.rectTransform.rect.height);
        Attach(area)._placement = Placement.Wallet;
    }

    internal static void Rune(Image source, bool power, bool choice = false)
    {
        var hint = Attach(source);
        hint._placement = choice ? Placement.Choice : Placement.Status;
        hint.DescribeRune(power);
    }

    internal static BattleHint ShowGroundRune(FloorPickup source)
    {
        if (!source.TryGetComponent<BattleHint>(out var hint))
        {
            hint = source.gameObject.AddComponent<BattleHint>();
            hint._placement = Placement.Ground;
            hint.DescribeRune(source.Kind == FloorObject.Power);
        }
        hint.Show();
        return hint;
    }

    private void DescribeRune(bool power)
    {
        if (power)
        {
            Describe(DataBook.Text("Damage.Rune", "Руна удара"),
                DataBook.Format("Rune.PowerHint", $"Следующая атака оружием нанесёт на {RunBuild.RuneDamage} урона больше. За атаку тратится одна руна."));
        }
        else
        {
            Describe(DataBook.Text("Rune.Shield", "Руна щита"),
                DataBook.Format("Rune.ShieldHint", $"Следующий удар нанесёт на {RunBuild.RuneShield} урона меньше. Если щит Стража отобьёт весь удар, руна сохранится."));
        }
    }

    private void Describe(string title, string description)
    {
        _title = title;
        _description = description;
        if (_hovered)
        {
            Hide();
            Show();
        }
    }

    internal void Supply(GearItem item)
    {
        // A consumed item leaves a different item or an empty slot under the pointer.
        if (item == null)
        {
            Describe(null, null);
            return;
        }
        string effect = item.Kind switch
        {
            GearKind.Bomb => DataBook.Format("Bag.Bomb", $"Бомба нанесёт {item.Bonus} урона выбранному врагу и всем врагам в радиусе {DataBook.Int("bomb.radius", 1)} кл. Бросок займёт ход."),
            GearKind.Power => DataBook.Format("Bag.Power", $"Оружие наносит на {item.Bonus} урона больше. Число ходов — {DataBook.Int("potion.power", 3)}."),
            GearKind.Armor => DataBook.Format("Bag.Armor", $"До {item.Bonus} синих сердец защитят красные. Неиспользованные сердца исчезнут в конце этажа."),
            GearKind.Immunity => DataBook.Format("Bag.Immunity", $"Герой не получает урона. Число ходов — {item.Bonus}."),
            GearKind.Insurance => DataBook.Text("Bag.Insurance", "При гибели припасы сохранятся, а надетые вещи потеряют по 1 ед. прочности. При нулевой прочности вещь сломается."),
            _ => item.Description
        };
        Describe(item.Name, effect);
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
        Hide();
    }

    private void Hide()
    {
        if (_panel)
        {
            _panel.gameObject.SetActive(false);
            Destroy(_panel.gameObject);
            _panel = null;
            _gems = null;
        }
    }

    private void Show()
    {
        if (_panel || (_placement != Placement.Wallet && string.IsNullOrEmpty(_title)))
        {
            return;
        }

        bool ground = _placement == Placement.Ground;
        var canvas = ground ? (RectTransform)GameObject.Find("Canvas").transform
            : (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        var panel = SagaHud.Image(canvas, ground ? "GroundRuneHint" : name + "Hint", null);
        _panel = panel.rectTransform;
        panel.color = new Color32(4, 22, 26, 251);
        if (ground)
        {
            // Reserve the left status column so that no neighboring hex is hidden.
            SagaHud.Place(_panel, 0, 1, 309, 299, 171, -615);
        }
        else if (_placement == Placement.Choice)
        {
            SagaHud.Place(_panel, .5f, 0, 837, 177, 0, 131);
        }
        else
        {
            bool wallet = _placement == Placement.Wallet;
            float w = wallet ? 233 : 500;
            float h = wallet ? 88 : 218;
            float center = canvas.InverseTransformPoint(transform.position).y - canvas.rect.yMin;
            float inset = h * .5f + 18;
            float y = Mathf.Clamp(center, inset, canvas.rect.height - inset);
            SagaHud.Place(_panel, 0, 0, w, h, Left + w * .5f, y);
        }
        SagaHud.GoldBorder(_panel);
        if (_placement == Placement.Wallet)
        {
            var gem = SagaHud.Image(_panel, "Gem", RareDrop.Gem);
            gem.preserveAspect = true;
            SagaHud.Place(gem.transform, .5f, .5f, 60, 60, -64);
            _shownGems = Fellowship.Stones;
            _gems = SagaHud.Text(_panel, _shownGems.ToString(), 41);
            LessonCard.Readable(_gems, 41);
            _gems.color = HubUi.Frost;
            SagaHud.Place(_gems.transform, .5f, .5f, 133, 60, 38);
            return;
        }

        float width = _panel.rect.width - 40;
        float height = _panel.rect.height;
        var title = SagaHud.Text(_panel, _title, 34);
        LessonCard.Readable(title, 34);
        title.color = SagaMenu.Gold;
        SagaHud.Place(title.transform, .5f, .5f, width, 46, 0, height * .5f - 36);
        var body = SagaHud.Text(_panel, TalentText.Emphasize(_description), 29);
        LessonCard.Readable(body, 29);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.color = Color.white;
        SagaHud.Place(body.transform, .5f, .5f, width, height - 79, 0, -22);
    }

    private void LateUpdate()
    {
        if (_gems && _shownGems != Fellowship.Stones)
        {
            _shownGems = Fellowship.Stones;
            _gems.text = _shownGems.ToString();
        }
    }
}
