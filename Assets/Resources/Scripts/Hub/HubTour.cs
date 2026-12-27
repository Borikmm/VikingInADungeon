using System;
using UnityEngine;
using UnityEngine.UI;

internal sealed class HubTour
{
    private static readonly (int, int)[] Doors = { (9, 3), (3, 3), (4, 1), (8, 1) };
    private static readonly string[] Samples = { "skin2", "axe2", "bomb" };
    private readonly Action _back;
    private readonly Action _finish;
    private int _step;
    private int Stop => _step / 4;
    internal bool IsPreview => _step % 4 == 3;
    internal (int, int)? Entrance => _step % 4 == 0 ? Doors[Stop] : null;

    internal HubTour(Action back, Action finish)
    {
        _back = back;
        _finish = finish;
    }

    internal void Next()
    {
        _step++;
    }

    internal void TryBuy()
    {
        if (IsPreview)
        {
            Next();
            _back();
        }
    }

    internal void Draw(RectTransform page)
    {
        bool gate = Stop == HubGround.Gate;
        var target = (_step % 4) switch
        {
            0 => page.Find($"Tile-{Doors[Stop].Item1}-{Doors[Stop].Item2}"),
            1 => page.Find(HubGround.Names[Stop]),
            2 => page.Find("Item-" + Samples[Stop]),
            _ => page.Find("Details/Buy-" + Samples[Stop])
        };

        // Reading the durability rules never advances the tour or changes the highlighted purchase.
        var entrance = Entrance.HasValue ? page.Find(HubGround.Names[Stop]) : null;
        foreach (var button in page.GetComponentsInChildren<Button>())
        {
            button.enabled = _step != 13 && (button.transform == target || button.transform == entrance ||
                button.name == HubShop.LifeHelp);
        }

        var shade = Shade(page, "TourShade", 173);
        if (_step % 4 < 2)
        {
            page.Find(HubGround.Names[Stop]).SetAsLastSibling();
            if (_step % 4 == 0)
            {
                shade.color = new Color32(7, 8, 15, 137);
                var tile = target.GetComponent<Image>();
                tile.color = new Color32(91, 255, 166, 255);
                var mark = target.Find("Mark");
                mark.gameObject.SetActive(true);
                mark.localScale = Vector3.one * 1.65f;
            }
            page.Find("Traveler").SetAsLastSibling();
        }
        else
        {
            page.Find("Details").SetAsLastSibling();
        }
        target.SetAsLastSibling();
        // Buildings already have a live border around the sign once the player is adjacent.
        if (_step % 4 != 1)
        {
            SagaFocus.Create(target);
        }

        var tip = HubUi.Plate(page, "Tour", 4, 786, 945, 1438, 207);
        HubUi.Text(tip, "Title", $"{Stop + 1}/4     {HubGround.Title(Stop)}", 35,
            718, 52, 1180, 60, SagaMenu.Gold);
        HubUi.Text(tip, "Instruction", Instruction(), 36, 718, 119, 1240, 95, HubUi.Pale, false, true);
        if (gate && _step == 13)
        {
            HubUi.Action(page, "TourOK", 0, DataBook.Text("HubTour.01", "Понятно"), 1700, 945, 313, 122, Finish);
        }
        else
        {
            HubUi.Action(page, "SkipTour", 7, DataBook.Text("HubTour.02", "Пропустить"), 1700, 945, 324, 122,
                () => Confirm(page));
        }
    }

    private string Instruction() => _step switch
    {
        0 => DataBook.Text("HubTour.03", "Это хаб. Здесь можно строить лавки за золото. Для начала подойди к синему щиту."),
        1 => DataBook.Text("HubTour.04", "Нажми на синий щит. Во время экскурсии можно заглянуть в будущую лавку бесплатно."),
        2 => DataBook.Text("HubTour.05", "Доспехи добавят красные сердца. Примерь второй комплект в списке."),
        3 => DataBook.Text("HubTour.06", "Нажми «Купить» для пробы. Золото останется у тебя, доспехи — в лавке."),
        4 => DataBook.Text("HubTour.07", "Кузница будет слева. Подойди к вывеске с молотом или нажми на клетку рядом."),
        5 => DataBook.Text("HubTour.08", "Нажми на вывеску кузницы."),
        6 => DataBook.Text("HubTour.09", "Новое оружие усилит твои атаки. Выбери второе оружие в списке."),
        7 => DataBook.Text("HubTour.10", "Проверь цену и прочность. Нажми «Купить» для пробы. Золото не спишется."),
        8 => DataBook.Text("HubTour.11", "Припасы продаются в лавке с зельем. Нажми на неё или на клетку рядом."),
        9 => DataBook.Text("HubTour.12", "Нажми на вывеску с зельем, чтобы посмотреть припасы."),
        10 => DataBook.Text("HubTour.13", "Зелья и бомбы можно брать в бой. Выбери бомбу в списке."),
        11 => DataBook.Text("HubTour.14", "Обычно покупка попадает в свободный слот рюкзака. Нажми «Купить» для пробы."),
        12 => DataBook.Text("HubTour.15", "После экскурсии можно построить лавки и храм. Сейчас подойди к пещере."),
        _ => DataBook.Text("HubTour.16", "У пещеры можно подтвердить начало похода. Пиво из бочки в углу хаба даст два синих сердца.")
    };

    private static Image Shade(Transform parent, string name, byte alpha)
    {
        var shade = HubUi.Art(parent, name, null, 960, 540, 1920, 1080);
        shade.color = new Color32(7, 8, 15, alpha);
        shade.raycastTarget = true;
        return shade;
    }

    private void Confirm(RectTransform page)
    {
        if (page.Find("ConfirmTour"))
        {
            return;
        }
        var shade = Shade(page, "ConfirmTour", 196);
        var dialog = HubUi.Plate(shade.transform, "Panel", 4, 960, 540, 904, 446);
        HubUi.Text(dialog, "Question", DataBook.Text("HubTour.17", "Вы уверены, что хотите пропустить обучение?"),
            47, 452, 152, 720, 144, SagaMenu.Cream, false, true);
        HubUi.Action(dialog, "ConfirmSkip", 7, DataBook.Text("HubTour.18", "Да"), 274, 302, 307, 116, Finish);
        HubUi.Action(dialog, "CancelSkip", 0, DataBook.Text("HubTour.19", "Продолжить"), 622, 302, 350, 116, () =>
        {
            shade.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(shade.gameObject);
        });
    }

    private void Finish()
    {
        BootStrap.GameInfoManager.MarkRead("ShopLesson");
        BootStrap.GameInfoManager.MarkRead("HubTour");
        _finish();
    }
}
