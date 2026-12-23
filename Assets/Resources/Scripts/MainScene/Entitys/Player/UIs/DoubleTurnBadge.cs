using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class DoubleTurnBadge
{
    private readonly Image _plate;
    private readonly TMP_Text _label;

    public DoubleTurnBadge(Transform canvas)
    {
        _plate = SagaHud.Image(canvas, "DoubleTurn", SagaArt.Frame(1));
        SagaHud.Place(_plate.transform, 0.5f, 1, 318, 100, 362, -54);
        _plate.transform.SetAsFirstSibling();
        _label = SagaHud.Text(_plate.transform, string.Empty, 33);
        _label.alignment = TextAlignmentOptions.Midline;
        SagaHud.Place(_label.transform, 0.5f, 0.5f, 268, 82);
    }

    public void Refresh(SpeedManager speed)
    {
        bool visible = speed.Speed > 0 && !MSManager.MapHollow;
        _plate.gameObject.SetActive(visible);
        if (!visible)
        {
            return;
        }
        bool ready = speed.BonusTurn || speed.Remaining == 1;
        _plate.sprite = SagaArt.Frame(ready ? 0 : 1);
        _label.color = ready ? Color.white : new Color32(255, 232, 184, 255);
        _label.text = speed.BonusTurn ? DataBook.Text("DoubleTurnBadge.01", "Ещё ход!") : ready ? DataBook.Text("DoubleTurnBadge.02", "Этот ход ×2") :
            DataBook.Format("DoubleTurnBadge.03", $"Двойной ход\n<color=#FFD66E>через {speed.Remaining} хода</color>");
    }
}
