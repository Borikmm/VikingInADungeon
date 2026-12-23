using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal readonly struct LessonSlide
{
    internal readonly string Heading;
    internal readonly string Action;
    internal readonly string Effect;
    internal readonly string Tip;
    internal readonly Action<RectTransform> Draw;
    internal readonly bool Danger;

    internal LessonSlide(string heading, string action, string effect, string tip, Action<RectTransform> draw,
        bool danger = false)
    {
        Heading = heading;
        Action = action;
        Effect = effect;
        Tip = tip;
        Draw = draw;
        Danger = danger;
    }
}

internal static class LessonCard
{
    internal static void Show(RectTransform page, LessonSlide[] slides, Action close, string buttonName = "LessonOK")
    {
        var shade = SagaMenu.Art(SagaMenu.Place(page), null, true);
        shade.color = new Color(0, .04f, .045f, 0);
        var card = SagaHud.Image(page, "GuideCard", SagaArt.Card(true)).rectTransform;
        SagaHud.Place(card, .5f, .5f, 1140, 966);
        var heading = Line(card, "GuideTitle", 347, 76, 528);
        heading.color = SagaMenu.Gold;
        var action = Line(card, "Action", -76, 46);
        action.color = new Color32(114, 255, 202, 255);
        var effect = Line(card, "Effect", -151, 42);
        var tip = Line(card, "Tip", -218, 42);
        int index = 0;
        Button accept = null;
        TMP_Text label = null;
        TMP_Text counter = null;
        Button previous = null;
        Button next = null;
        accept = SagaHud.Button(card, buttonName, "", 0, Confirm);
        SagaHud.Place(accept.transform, .5f, .5f, 460, 117, 0, -335);
        label = accept.GetComponentInChildren<TMP_Text>();
        label.fontSize = 52;
        accept.navigation = new Navigation { mode = Navigation.Mode.None };
        accept.interactable = false;
        if (slides.Length > 1)
        {
            previous = Arrow(card, true, () => Switch(-1));
            next = Arrow(card, false, () => Switch(1));
            counter = Line(card, "GuideCount", -338, 42, 136);
            counter.rectTransform.anchoredPosition = new Vector2(347, -338);
            counter.color = SagaMenu.Gold;
        }
        Render();
        card.localScale = Vector3.one * .52f;
        DOTween.Sequence().SetLink(page.gameObject)
            .Append(shade.DOFade(.963f, .21f))
            .Join(card.DOScale(1, .32f).SetEase(Ease.OutBack, 1.1f))
            .OnComplete(() => accept.interactable = true);

        void Confirm()
        {
            if (!accept.IsInteractable())
            {
                return;
            }
            if (index + 1 < slides.Length)
            {
                Switch(1);
                return;
            }
            accept.interactable = false;
            BootStrap.MusicManager.PlaySound("Button");
            DOTween.Sequence().SetLink(page.gameObject)
                .Append(card.DOScale(.01f, .14f).SetEase(Ease.InQuad))
                .Join(shade.DOFade(0, .14f))
                .OnComplete(() => close());
        }

        void Switch(int change)
        {
            if (!accept.IsInteractable() || index + change < 0 || index + change >= slides.Length)
            {
                return;
            }
            BootStrap.MusicManager.PlaySound("Button");
            var example = card.Find("Example");
            example.name = "Previous";
            example.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(example.gameObject);
            index += change;
            Render();
            var board = (RectTransform)card.Find("Example");
            board.DOAnchorPosX(board.anchoredPosition.x + 72 * change, .24f).From()
                .SetEase(Ease.OutCubic).SetLink(board.gameObject, LinkBehaviour.KillOnDisable);
        }

        void Render()
        {
            var slide = slides[index];
            bool last = index + 1 == slides.Length;
            accept.name = last ? buttonName : "GuideContinue";
            label.text = last ? DataBook.Text("LessonCard.01", "Понятно") : DataBook.Text("LessonCard.03", "Дальше");
            heading.text = slide.Heading;
            action.text = slide.Action;
            effect.text = slide.Effect;
            tip.text = slide.Tip;
            tip.color = slide.Danger ? new Color32(255, 119, 111, 255) : SagaMenu.Cream;
            if (counter)
            {
                counter.text = $"{index + 1} / {slides.Length}";
                previous.gameObject.SetActive(index > 0);
                next.gameObject.SetActive(!last);
            }
            slide.Draw(card);
        }
    }

    private static Button Arrow(Transform card, bool left, UnityEngine.Events.UnityAction click)
    {
        var button = SagaHud.Button(card, left ? "GuidePrevious" : "GuideNext", "", 0, click);
        button.image.sprite = SagaArt.Plate(0);
        float side = left ? -1 : 1;
        SagaHud.Place(button.transform, .5f, .5f, 212, 151, 676 * side, 30);
        var title = button.GetComponentInChildren<TMP_Text>();
        title.text = left ? DataBook.Text("LessonCard.02", "Назад") : DataBook.Text("LessonCard.03", "Дальше");
        Readable(title, 33);
        SagaHud.Place(title.transform, .5f, .5f, 162, 46, 0, -33);
        var arrow = SagaHud.Image(button.transform, "Arrow", SagaArt.Item(6));
        SagaHud.Place(arrow.transform, .5f, .5f, 124, 41, 0, 21);
        arrow.transform.localScale = new Vector3(side, 1, 1);
        arrow.rectTransform.DOAnchorPosX(12 * side, .54f).SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine).SetLink(button.gameObject);
        return button;
    }

    internal static void Readable(TMP_Text text, float size)
    {
        text.font = SagaHud.Readable;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Midline;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Min(size, 24);
        text.fontSizeMax = size;
    }

    private static TMP_Text Line(Transform card, string name, float y, float size, float width = 972)
    {
        var label = SagaHud.Text(card, "", size);
        label.name = name;
        label.color = SagaMenu.Cream;
        Readable(label, size);
        if (name == "GuideTitle")
        {
            label.font = SagaHud.Font;
            label.fontStyle = FontStyles.Normal;
        }
        SagaHud.Place(label.transform, .5f, .5f, width, size * 1.48f, 0, y);
        return label;
    }

    internal static RectTransform Example(Transform card)
    {
        var board = SagaMenu.Create(card, "Example");
        SagaHud.Place(board, .5f, .5f, 930, 326, 0, 124);
        return board;
    }

    internal static void Icon(Transform card, Sprite sprite)
    {
        var board = Example(card);
        var icon = GuideIllustration.Picture(board, "Icon", sprite, Vector2.zero, 252);
        icon.DOAnchorPosY(14, .92f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
            .SetLink(board.gameObject, LinkBehaviour.KillOnDisable);
    }
}
