using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class DoubleTurnBadge
{
    private readonly RectTransform _plate;
    private readonly Image _rim;
    private readonly Image _background;
    private readonly Image _coin;
    private readonly Image _face;
    private readonly Image _symbol;
    private readonly RectTransform _waiting;
    private readonly RectTransform _active;
    private readonly TMP_Text _count;
    private readonly TMP_Text _action;
    private int _shown = -1;
    private RectTransform _announcement;
    private Sequence _pulse;

    public DoubleTurnBadge(Transform canvas)
    {
        _plate = SagaMenu.Create(canvas, "DoubleTurn");
        SagaHud.Place(_plate, .5f, 1, 377, 104, 355.5f, -63);
        _plate.SetAsFirstSibling();
        _background = ForgeHud.Plate(_plate, "frame/enamel", false);
        _rim = _plate.Find("frame_rim-gold").GetComponent<Image>();
        ForgeHud.Part(_plate, "turn/shadow", 56, 51);
        _coin = ForgeHud.Part(_plate, "turn/rim-gold", 56, 51);
        _face = ForgeHud.Part(_plate, "turn/face-waiting", 56, 51);
        ForgeHud.Part(_plate, "turn/gloss", 56, 51);
        _symbol = ForgeHud.Part(_plate, "turn/hourglass", 56, 50);

        _waiting = SagaMenu.Place(SagaMenu.Create(_plate, "Countdown"));
        ForgeHud.Label(_waiting, DataBook.Text("VikingRewardsManager.68", "Двойной ход"),
            231, 34, 249, 40, 31);
        var remaining = ForgeHud.Label(_waiting, DataBook.Text("DoubleTurnBadge.03", "Осталось ходов"),
            208, 69, 194, 31, 21);
        remaining.name = "Remaining";
        remaining.color = new Color32(255, 227, 147, 255);
        ForgeHud.Part(_waiting, "turn/counter", 338, 68);
        _count = ForgeHud.Label(_waiting, "", 338, 68, 29, 42, 29);
        _count.name = "TurnLeft";
        _count.color = new Color32(69, 26, 15, 255);
        _count.fontSharedMaterial = _count.font.material;

        _active = SagaMenu.Place(SagaMenu.Create(_plate, "Action"));
        _action = ForgeHud.Label(_active, "", 231, 50, 251, 60, 41);
        _action.color = new Color32(34, 20, 23, 255);
        _action.textWrappingMode = TextWrappingModes.NoWrap;
        _action.alignment = TextAlignmentOptions.Baseline;
        _action.fontSharedMaterial = _action.font.material;
        ForgeHud.Part(_active, "turn/rule", 231, 81);
        ForgeHud.Part(_active, "turn/diamond", 231, 81);
        ForgeHud.Part(_active, "frame/spark", 28, 22);
        ForgeHud.Part(_active, "frame/spark", 359, 16, 15.4f, 18.2f);
    }

    // Called only on granting a full bonus action. Refresh also runs on load and on damage.
    internal void Announce()
    {
        if (!_announcement)
        {
            _announcement = SagaMenu.Create(_plate.parent, "DoubleTurnAnnouncement");
            SagaHud.Place(_announcement, .5f, .5f, 478, 114);
            _announcement.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            ForgeHud.Plate(_announcement, "frame/enamel", false);
            ForgeHud.Part(_announcement, "turn/shadow", 61, 57);
            ForgeHud.Part(_announcement, "turn/rim-gold", 61, 57);
            ForgeHud.Part(_announcement, "turn/face-waiting", 61, 57);
            ForgeHud.Part(_announcement, "turn/hourglass", 61, 57);
            ForgeHud.Part(_announcement, "frame/spark", 29, 21);
            ForgeHud.Part(_announcement, "frame/spark", 454, 84);
            ForgeHud.Label(_announcement, DataBook.Text("VikingRewardsManager.68", "Двойной ход"),
                276, 56, 326, 77, 48).color = new Color32(255, 227, 147, 255);
        }
        _pulse?.Kill();
        _announcement.gameObject.SetActive(true);
        _announcement.SetAsLastSibling();
        _announcement.localScale = Vector3.zero;
        _pulse = DOTween.Sequence().SetLink(_announcement.gameObject)
            .Append(_announcement.DOScale(1, .2f).SetEase(Ease.OutBack))
            .AppendInterval(.32f)
            .Append(_announcement.DOScale(0, .18f).SetEase(Ease.InQuad))
            .OnKill(() =>
            {
                if (_announcement) _announcement.gameObject.SetActive(false);
                _pulse = null;
            });
    }

    public void Refresh(SpeedManager speed)
    {
        bool bonus = speed.BonusTurn;
        int remaining = speed.Remaining;
        bool visible = !MSManager.MapHollow && (bonus || remaining > 0);
        _plate.gameObject.SetActive(visible);
        // Zero only represents the extra turn. Ordinary counts are strictly positive.
        int shown = bonus ? 0 : remaining;
        if (!visible || shown == _shown)
        {
            return;
        }

        bool waiting = shown > 1;
        _count.text = shown.ToString();
        if (!waiting || _shown <= 1)
        {
            _waiting.gameObject.SetActive(waiting);
            _active.gameObject.SetActive(!waiting);
            _rim.sprite = ForgeHud.Get(bonus ? "frame/rim-cyan" : "frame/rim-gold");
            _background.sprite = ForgeHud.Get(waiting ? "frame/enamel" : bonus ? "turn/mint" : "turn/gold");
            _coin.sprite = ForgeHud.Get(bonus ? "turn/rim-cyan" : "turn/rim-gold");
            _face.sprite = ForgeHud.Get(waiting ? "turn/face-waiting" : bonus ? "turn/face-bonus" : "turn/face-ready");
            _symbol.sprite = ForgeHud.Get(waiting ? "turn/hourglass" : bonus ? "turn/plus-one" : "turn/times-two");
            _symbol.rectTransform.sizeDelta = waiting ? new Vector2(68, 68) : new Vector2(70, 58);
            _action.rectTransform.anchoredPosition = new Vector2(231, bonus ? -65.35f : -62.9f);
            _action.fontSizeMax = bonus ? 41 : 34;
            _action.text = bonus ? DataBook.Text("DoubleTurnBadge.01", "Ещё ход!") :
                DataBook.Text("DoubleTurnBadge.02", "Ходи дважды!");
        }
        _shown = shown;
    }
}
