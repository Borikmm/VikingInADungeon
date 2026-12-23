using DG.Tweening;
using UnityEngine;

internal static class HallWelcome
{
    internal static void Show(Transform hub)
    {
        var journey = BootStrap.GameInfoManager.Pack.Journey;
        int boss = journey.LastBoss;
        if (!hub || boss == 0)
        {
            return;
        }

        string title = boss switch
        {
            20 => DataBook.Text("HallWelcome.01", "Страж повержен! Хаб открыт"),
            50 => DataBook.Text("HallWelcome.02", "Ледяной ярл повержен!"),
            _ => DataBook.Text("HallWelcome.03", "Победа! Все 100 этажей пройдены")
        };
        bool bone = boss == 50 && journey.Bone;
        string detail = bone
            ? DataBook.Text("HallWelcome.04", "Легендарная кость босса!\nВозьми её на встречу с Роджером.")
            : boss == 100
                ? DataBook.Text("HallWelcome.05", "Владыка пламени пал.\nТаверна встречает победителя!")
                : DataBook.Format("HallWelcome.06", $"Здоровье восстановлено.\nВпереди этаж {Campaign.NextFloor}.");
        var shade = HubUi.Art(hub, "BossVictory", null, 960, 540, 1920, 1080);
        shade.color = new Color32(2, 10, 14, 247);
        shade.raycastTarget = true;
        var card = HubUi.Box(shade.transform, "VictoryCard", 960, 540, 1200, 940);
        var badge = HubUi.Art(card, "Trophy", bone ? HubArt.BossBone : HubArt.Trophy, 600, 192, 340, 302);
        badge.color = Color.white;
        badge.transform.DOLocalRotate(new Vector3(0, 0, 12), 1.3f).SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine).SetLink(shade.gameObject);
        HubUi.Art(card, "Heading", SagaArt.Trim(1), 600, 397, 1316, 185, false);
        HubUi.Text(card, "Victory", title, 61, 600, 398, 791, 113, SagaMenu.Gold, true);
        HubUi.Text(card, "Reward", detail, 50, 600, 596, 1160, 190, SagaMenu.Cream, wrap: true);
        HubUi.Action(card, "EnterHall", 0, DataBook.Text("HallWelcome.07", "Войти в хаб"),
            600, 814, 619, 136, () =>
            {
                journey.LastBoss = 0;
                Expedition.Save();
                Object.Destroy(shade.gameObject);
            });
        card.DOScale(1, .32f).From(.5f).SetEase(Ease.OutBack).SetLink(shade.gameObject);
    }
}
