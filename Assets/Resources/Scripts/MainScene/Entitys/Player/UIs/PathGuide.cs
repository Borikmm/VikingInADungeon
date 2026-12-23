using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PathGuide : MonoBehaviour
{
    public static string Title(Player player) => player.Build.Path switch
    {
        HeroPath.Berserker => "Берсерк",
        HeroPath.Guardian => "Страж",
        HeroPath.Thrower => "Метатель",
        HeroPath.Sniper => "Снайпер",
        HeroPath.Scout => "Следопыт",
        _ => player is PlayerArcher ? "Лучник" : "Викинг"
    };

    public void Show(Player player, System.Action close)
    {
        var shade = SagaMenu.Art(SagaMenu.Place(transform), null, true);
        shade.color = new Color(0, .04f, .045f, 0);
        var card = SagaHud.Image(transform, "GuideCard", SagaArt.Card(true)).rectTransform;
        SagaHud.Place(card, .5f, .5f, 1140, 966);
        Line(card, "GuideTitle", Title(player), 354, 84, SagaMenu.Gold, 554);
        GuideIllustration.Draw(card, player);
        var (action, effect, tip) = Instructions(player);
        Line(card, "Action", action, -82, 54, new Color32(114, 255, 202, 255));
        Line(card, "Effect", effect, -155, 48, SagaMenu.Cream);
        Line(card, "Tip", tip, -218, 48, player.Build.Path == HeroPath.Berserker
            ? new Color32(255, 115, 104, 255) : SagaMenu.Cream);

        Button accept = null;
        accept = SagaHud.Button(card, "GuideOK", "Понятно", 0, Confirm);
        SagaHud.Place(accept.transform, .5f, .5f, 460, 117, 0, -335);
        accept.GetComponentInChildren<TMP_Text>().fontSize = 52;
        accept.navigation = new Navigation { mode = Navigation.Mode.None };
        accept.interactable = false;
        card.localScale = Vector3.one * .52f;
        DOTween.Sequence().SetLink(gameObject)
            .Append(shade.DOFade(.963f, .21f))
            .Join(card.DOScale(1, .32f).SetEase(Ease.OutBack, 1.1f))
            .OnComplete(() => accept.interactable = true);

        void Confirm()
        {
            if (!accept.IsInteractable())
            {
                return;
            }
            accept.interactable = false;
            BootStrap.MusicManager.PlaySound("Button");
            DOTween.Sequence().SetLink(gameObject)
                .Append(card.DOScale(.01f, .14f).SetEase(Ease.InQuad))
                .Join(shade.DOFade(0, .14f))
                .OnComplete(() => close());
        }
    }

    private static void Line(Transform card, string name, string text, float y, float size, Color color,
        float width = 972)
    {
        var label = SagaHud.Text(card, text, size);
        label.name = name;
        label.color = color;
        label.alignment = TextAlignmentOptions.Midline;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .82f;
        label.fontSizeMax = size;
        SagaHud.Place(label.transform, .5f, .5f, width, size * 1.7f, 0, y);
    }

    private static (string action, string effect, string tip) Instructions(Player player) => player.Build.Path switch
    {
        HeroPath.Berserker => ("Вблизи топор бьёт сразу двоих.",
            "Победи обоих за удар и верни 2 сердца.",
            "Урон по игроку УДВОЕН."),
        HeroPath.Guardian => (player.Build.MaxArmor == 1 ? "Щит спасает одно сердце и падает." :
            $"Два блока. Каждый снизит урон на {player.Build.BlockPower}.",
            "Подбери щит, чтобы вернуть защиту.",
            $"При ранении ты сам ударишь в ответ на {player.Build.Reflection}."),
        HeroPath.Thrower => ("Бросай на 1–3 клетки. Топор сильнее на 1.",
            "Нажми «Ждать», чтобы вернуть топор.",
            "Пока ты ждёшь, враги сделают ход."),
        HeroPath.Sniper => ("Нажми «Ждать», чтобы прицелиться.",
            "Прицел усилит следующий выстрел на 4.",
            player.Build.SupportRank == 0 ? "За ожидание получишь ещё одну стрелу." :
                $"За ожидание получишь {1 + player.Build.SupportRank} стрелы."),
        HeroPath.Scout => ("Два шага в бою дают стрелу.",
            "Лук сильнее на 1. Стреляй и отходи.",
            "После победы шаги не считаются."),
        _ when player is PlayerArcher => ("Стреляй на 1–2 клетки.",
            "Нажми «Ждать», чтобы вернуть 1 стрелу.",
            $"Спуск даёт 3 стрелы. В колчане до {RunBuild.Capacity} стрел."),
        _ => ("Бей топором врага рядом.",
            "Брось топор во врага или ящик.",
            "Кулак бьёт на 1. Подбери топор у цели.")
    };
}
