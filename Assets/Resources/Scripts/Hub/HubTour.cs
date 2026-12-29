using UnityEngine;

internal static class HubTour
{
    internal static void Welcome(Transform parent)
    {
        if (BootStrap.GameInfoManager.HasRead("HubTour"))
        {
            return;
        }

        Show(parent, HubLesson.Introduction(), "TourOK", () =>
        {
            BootStrap.GameInfoManager.MarkRead("ShopLesson");
            BootStrap.GameInfoManager.MarkRead("HubTour");
        });
    }

    // Only the successful, one-time construction callback can start a building lesson.
    internal static void Built(Transform parent, int plot)
    {
        Show(parent, new[] { HubLesson.Building(plot) }, "BuildingOK");
    }

    private static void Show(Transform parent, LessonSlide[] slides, string confirm, System.Action finished = null)
    {
        var page = SagaMenu.Create(parent, "Tour");
        LessonCard.Show(page, slides, () =>
        {
            page.gameObject.SetActive(false);
            Object.Destroy(page.gameObject);
            finished?.Invoke();
        }, confirm);
    }
}
