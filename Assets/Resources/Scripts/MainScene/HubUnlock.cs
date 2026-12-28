using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class HubUnlock
{
    internal static void Show(Transform panel)
    {
        // This overlay sits over the completed report. Only the highlighted trip stays available.
        foreach (var button in panel.GetComponentsInChildren<Button>()) button.interactable = false;
        var shade = SagaHud.Image(panel, "HubUnlock", null);
        shade.color = new Color(.015f, .035f, .07f, .87f);
        shade.raycastTarget = true;
        SagaMenu.Place(shade.rectTransform);
        var page = SagaHud.Image(shade.transform, "Discovery", SagaArt.Card(true));
        SagaHud.Place(page.transform, .5f, .5f, 997, 703);
        page.transform.DOScale(1, .34f).From(.76f).SetEase(Ease.OutBack).SetLink(page.gameObject);
        var rays = SagaHud.Image(page.transform, "Light", DeathArt.Spark);
        SagaHud.Place(rays.transform, .5f, .5f, 288, 288, 0, 158);
        var trophy = SagaHud.Image(page.transform, "Trophy", HubArt.Trophy);
        trophy.preserveAspect = true;
        SagaHud.Place(trophy.transform, .5f, .5f, 188, 188, 0, 158);
        var title = SagaHud.Text(page.transform, DataBook.Text("HubUnlock.Title", "Хаб открыт"), 66);
        title.color = SagaMenu.Gold;
        SagaHud.Place(title.transform, .5f, .5f, 806, 94, 0, 13);
        var text = SagaHud.Text(page.transform, DataBook.Format("HubUnlock.Description",
            $"Заработано {Expedition.HubThreshold} золота. Теперь между вылазками можно возвращаться в хаб."), 34);
        LessonCard.Readable(text, 34);
        text.textWrappingMode = TextWrappingModes.Normal;
        SagaHud.Place(text.transform, .5f, .5f, 784, 127, 0, -89);
        var accept = SagaHud.Button(page.transform, "HubContinue", DataBook.Text("HubUnlock.Accept", "Дальше"), 0, Guide);
        SagaHud.Place(accept.transform, .5f, .5f, 380, 106, 0, -211);

        void Guide()
        {
            page.gameObject.SetActive(false);
            var note = SagaHud.Image(shade.transform, "HubGuide", SagaArt.Plate(4));
            SagaHud.Place(note.transform, .5f, .5f, 940, 204, 0, -90);
            var line = SagaHud.Text(note.transform, DataBook.Text("HubUnlock.Guide",
                "Вы открыли хаб. Самое время туда сходить!\nНажмите «В хаб», чтобы перейти туда."), 35);
            LessonCard.Readable(line, 35);
            line.textWrappingMode = TextWrappingModes.Normal;
            SagaHud.Place(line.transform, .5f, .5f, 822, 150);
            var visit = panel.Find("VisitHub").GetComponent<Button>();
            var frame = SagaHud.Image(shade.transform, "Focus", SagaArt.Frame(0));
            SagaHud.Place(frame.transform, .5f, .5f, 385, 135, 0, -339);
            frame.transform.DOScale(1.09f, .57f).SetLoops(-1, LoopType.Yoyo).SetLink(panel.gameObject);
            visit.transform.SetAsLastSibling();
            visit.interactable = true;
            visit.Select();
        }
    }
}
