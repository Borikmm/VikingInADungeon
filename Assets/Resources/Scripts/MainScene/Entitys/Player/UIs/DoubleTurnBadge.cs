using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class DoubleTurnBadge
{
    private readonly Image _plate;
    private readonly TMP_Text _label;

    public DoubleTurnBadge(Transform canvas)
    {
        _plate = SagaHud.Image(canvas, "DoubleTurn", SagaArt.Plate(4));
        _plate.pixelsPerUnitMultiplier = 1.35f;
        SagaHud.Place(_plate.transform, 0.5f, 1, 185, 98, -270.5f, -58);
        _plate.transform.SetAsFirstSibling();
        _label = SagaHud.Text(_plate.transform, string.Empty, 33);
        _label.font = SagaHud.Readable;
        _label.fontStyle = FontStyles.Bold;
        _label.enableAutoSizing = true;
        _label.fontSizeMin = 14;
        _label.characterWidthAdjustment = 28;
        _label.fontSizeMax = 24;
        _label.alignment = TextAlignmentOptions.Midline;
        SagaHud.Place(_label.transform, 0.5f, 0.5f, 151, 76);
    }

    public void Refresh(SpeedManager speed)
    {
        bool visible = (speed.Remaining > 0 || speed.BonusTurn) && !MSManager.MapHollow;
        _plate.gameObject.SetActive(visible);
        if (!visible)
        {
            return;
        }
        bool ready = speed.BonusTurn || speed.Remaining == 1;
        _plate.sprite = SagaArt.Plate(ready ? 0 : 4);
        _label.color = ready ? Color.white : new Color32(255, 232, 184, 255);
        _label.text = speed.BonusTurn ? DataBook.Text("DoubleTurnBadge.01", "Ещё ход!") : ready ? DataBook.Text("DoubleTurnBadge.02", "Ходи дважды!") :
            DataBook.Format("DoubleTurnBadge.03", $"Двойной ход\n<color=#FFD66E>Осталось ходов — {speed.Remaining}</color>");
    }
}
