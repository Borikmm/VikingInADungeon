using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal static class HallGate
{
    internal static Button Show(Map map, Transform canvas, UnityAction enter)
    {
        var stairs = map.Model.StairPosition;
        var cell = map.MapCells.SelectMany(row => row)
            .Where(c => c.CanHeroEnter && !c.Pickup && !c.HasAlly && !c.DroppedShield &&
                c.ContainsObjects.Count == 0 && (c.X, c.Y) != stairs && c != map.GetPlayerCell())
            .OrderBy(c => Mathf.Abs(c.X - 5) + Mathf.Abs(c.Y - 3) +
                (FlatHexGrid.Distance(stairs, (c.X, c.Y)) < 3 ? 10 : 0)).FirstOrDefault();
        if (!cell)
        {
            return null;
        }
        var point = Camera.main.WorldToViewportPoint(cell.transform.position);
        var gate = SagaHud.Image(canvas, "HallGate", HubArt.Stall(3));
        gate.raycastTarget = true;
        gate.preserveAspect = true;
        SagaHud.Place(gate.transform, point.x, point.y, 150, 139, 0, 27);
        var ribbon = SagaHud.Image(gate.transform, "ToHall", SagaArt.Plate(0));
        SagaHud.Place(ribbon.transform, .5f, .5f, 157, 56, 0, -53);
        var label = SagaHud.Text(ribbon.transform, DataBook.Text("HallGate.01", "В хаб"), 30);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        SagaHud.Place(label.transform, .5f, .5f, 122, 54);
        gate.transform.DOScale(1.09f, .73f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetLink(gate.gameObject);
        var button = gate.gameObject.AddComponent<Button>();
        button.targetGraphic = gate;
        button.onClick.AddListener(enter);
        return button;
    }
}
