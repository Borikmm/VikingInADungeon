using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SagaMenu
{
    internal static readonly Color Cream = new Color32(255, 236, 195, 255);
    internal static readonly Color Gold = new Color32(255, 189, 74, 255);

    public static void Apply(PlayerClassSelectManager selection, UnityEngine.Events.UnityAction openHub)
    {
        var canvas = selection.transform.parent;
        var background = Place(canvas.Find("BG"));
        Art(background, SagaArt.Background(true));
        canvas.Find("Text (TMP)").gameObject.SetActive(false);
        var title = Place(Create(background, "Title"), .315f, .52f, .685f, .96f);
        Art(title, Resources.Load<Sprite>("Saga/Title")).preserveAspect = true;

        var buttons = Place(canvas.Find("Buttons"));
        buttons.Find("Tavern").gameObject.SetActive(false);
        var settings = buttons.Find("Settings");
        ConfigureSettings(canvas, settings);
        Action(Place(buttons.Find("Start"), .35f, .416f, .65f, .526f), DataBook.Text("SagaMenu.01", "Играть"), 0);
        Action(Place(buttons.Find("Arhives"), .36f, .216f, .64f, .312f), DataBook.Text("SagaMenu.02", "Достижения"), 1);
        var almanac = Place(Create(buttons, "Almanac"), .36f, .117f, .64f, .213f);
        Action(almanac, DataBook.Text("SagaMenu.03", "Альманах"), 1);
        almanac.GetComponent<Button>().onClick.AddListener(() => EnemyAlmanac.Show(buttons));
        Action(Place(settings, .36f, .018f, .64f, .114f), DataBook.Text("SagaMenu.04", "Настройки"), 1);
        var hub = Place(Create(buttons, "OpenHub"), .36f, .315f, .64f, .411f);
        Action(hub, DataBook.Text("SagaMenu.05", "Хаб"), 2);
        hub.GetComponent<Button>().onClick.AddListener(openHub);
        ConfigureHeroes(selection.transform);
    }

    private static void ConfigureSettings(Transform canvas, Transform settings)
    {
        // Keep the scene's existing callbacks, but take the screens out of the parent button.
        var panel = settings.Find("Panel");
        var confirm = settings.Find("SurePanel");
        panel.SetParent(canvas, false);
        confirm.SetParent(canvas, false);
        Place(panel);
        var page = Place(panel.Find("BG"));
        Art(page, SagaArt.Background(false), true);
        Label(Place(Create(page, "Heading"), .2f, .71f, .8f, .9f), DataBook.Text("SagaMenu.06", "Настройки"), 104, Gold);
        var audio = Place(Create(page, "Sound"), .307f, .50f, .693f, .655f);
        bool audible = PlayerPrefs.GetFloat("SoundVolume", 1) > 0;
        var state = Action(audio, SoundLabel(audible), 0, false);
        audio.GetComponent<Button>().onClick.AddListener(() =>
        {
            audible = !audible;
            BootStrap.MusicManager.SetVolume(audible ? 1f : 0f);
            PlayClick();
            state.text = SoundLabel(audible);
        });
        Action(Place(page.Find("ResetProgress"), .307f, .328f, .693f, .483f), DataBook.Text("SagaMenu.07", "Сбросить прогресс"), 2);
        BackButton(page);
        if (DeveloperMode.Available)
        {
            DeveloperPanel.Install(page);
        }

        Art(Place(confirm), SagaArt.Background(false), true);
        Label(Place(Create(confirm, "Heading"), .14f, .64f, .86f, .82f), DataBook.Text("SagaMenu.08", "Сбросить прогресс?"), 92, Gold);
        Label(Place(confirm.Find("Text (TMP)"), .19f, .43f, .81f, .62f),
            DataBook.Text("SagaMenu.09", "Достижения, умения и записи в альманахе исчезнут.\nИгра начнётся с обучения."), 49, Cream);
        Action(Place(confirm.Find("No"), .21f, .205f, .49f, .34f), DataBook.Text("SagaMenu.10", "Отмена"), 0);
        Action(Place(confirm.Find("Yes"), .51f, .205f, .79f, .34f), DataBook.Text("SagaMenu.11", "Сбросить"), 2);
    }

    private static string SoundLabel(bool audible) => audible ? DataBook.Text("SagaMenu.12", "Звук включён") : DataBook.Text("SagaMenu.13", "Звук выключен");

    private static void ConfigureHeroes(Transform selection)
    {
        Place(selection);
        var page = Place(selection.Find("BG"));
        Art(page, SagaArt.Background(false), true);
        Label(Place(page.Find("UpText"), .2f, .825f, .8f, .98f), DataBook.Text("SagaMenu.14", "Выбери героя"), 92, Gold);
        var cards = Place(page.Find("Cards"), .173f, .209f, .827f, .805f);
        cards.Find("Test").gameObject.SetActive(false);
        Hero(cards.Find("Viking"), 0, DataBook.Text("SagaMenu.15", "Викинг"),
            DataBook.Text("SagaMenu.16", "Бей вблизи или бросай топор.\nПодбирай топор после броска."),
            DataBook.Text("SagaMenu.17", "Берсерк, Страж, Метатель"));
        Hero(cards.Find("Archer"), 1, DataBook.Text("SagaMenu.18", "Лучник"),
            DataBook.Text("SagaMenu.19", "Стреляй на 1–2 клетки. Нажми «Ждать», чтобы вернуть стрелу."),
            DataBook.Text("SagaMenu.20", "Снайпер, Следопыт"));

        var arrows = Place(page.Find("Buttons"));
        SwitchButton(Place(arrows.Find("Left"), .044f, .42f, .165f, .566f), true);
        SwitchButton(Place(arrows.Find("Right"), .835f, .42f, .956f, .566f), false);
        BackButton(selection);
    }

    private static void Hero(Transform card, int index, string name, string description, string paths)
    {
        Place(card);
        card.Find("BGCard").gameObject.SetActive(false);
        card.Find("Unic").gameObject.SetActive(false);
        card.Find("UnicText").gameObject.SetActive(false);

        var portrait = Place(card.Find("BGImage"), .03f, .075f, .41f, .945f);
        portrait.GetComponent<Image>().enabled = false;
        var actor = Place(portrait.Find("Image"));
        var sprite = SagaArt.Actor(index);
        Art(actor, sprite);
        var aspect = actor.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = sprite.rect.width / sprite.rect.height;
        if (index == 0)
        {
            var axe = Place(Create(actor, "Axe"), .804f, .245f, 1.17f, .84f);
            Art(axe, SagaArt.Item(3)).preserveAspect = true;
        }

        Label(Place(card.Find("Name"), .48f, .80f, 1f, 1f), name, 76, Cream);
        Label(Place(card.Find("Description"), .48f, .51f, 1f, .79f), description, 41, Cream);
        Label(Place(card.Find("Classes"), .48f, .39f, 1f, .5f), DataBook.Text("SagaMenu.21", "Пути развития"), 40, Gold);
        Label(Place(card.Find("ClassesText"), .48f, .27f, 1f, .40f), paths, 43, Cream);
        Action(Place(card.Find("Play"), .516f, .02f, .964f, .235f), DataBook.Text("SagaMenu.22", "В бой"), 0);
    }

    private static void SwitchButton(RectTransform button, bool left)
    {
        Art(button, SagaArt.Frame(3), true);
        button.GetComponent<Button>().onClick.AddListener(PlayClick);
        var arrow = Place(Create(button, "Arrow"), .21f, .22f, .79f, .78f);
        Art(arrow, SagaArt.Item(6)).preserveAspect = true;
        if (left)
        {
            arrow.localScale = new Vector3(-1, 1, 1);
        }
    }

    private static void BackButton(Transform page)
    {
        var close = Place(page.Find("Close"), .388f, .047f, .612f, .162f);
        close.Find("Image").gameObject.SetActive(false);
        close.Find("Image (1)").gameObject.SetActive(false);
        Action(Place(close.Find("Button")), DataBook.Text("SagaMenu.23", "Назад"), 1);
    }

    internal static void Padlock(Transform area)
    {
        // The padlock atlas stores the shackle and the body on separate rows.
        var sheet = Resources.Load<Texture2D>("Saga/Lock");
        var steel = SagaMenu.Place(SagaMenu.Create(area, "Shackle"), .169f, .38f, .831f, 1f)
            .gameObject.AddComponent<RawImage>();
        steel.raycastTarget = false;
        steel.texture = sheet;
        steel.uvRect = new Rect(.20f, .53f, .59f, .47f);
        var gold = SagaMenu.Place(SagaMenu.Create(area, "Gold"), 0, 0, 1, .531f)
            .gameObject.AddComponent<RawImage>();
        gold.raycastTarget = false;
        gold.texture = sheet;
        gold.uvRect = new Rect(.06f, 0, .88f, .46f);
    }

    private static void PlayClick()
    {
        BootStrap.MusicManager.PlaySound("Button");
    }

    internal static TMP_Text Action(RectTransform rect, string caption, int frame, bool sound = true)
    {
        Image image = Art(rect, SagaArt.Frame(frame), true);
        if (!rect.TryGetComponent<Button>(out var button))
        {
            button = rect.gameObject.AddComponent<Button>();
        }
        button.targetGraphic = image;
        if (sound)
        {
            button.onClick.AddListener(PlayClick);
        }
        var text = rect.Find("Text (TMP)") ?? Create(rect, "Caption");
        return Label(Place(text, .14f, .083f, .86f, .917f), caption, 62, Cream);
    }

    internal static Image Art(RectTransform rect, Sprite sprite, bool interactive = false)
    {
        if (!rect.TryGetComponent<Image>(out var image))
        {
            image = rect.gameObject.AddComponent<Image>();
        }
        if (rect.TryGetComponent<Outline>(out var outline))
        {
            outline.enabled = false;
        }
        image.sprite = sprite;
        image.material = null;
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.raycastTarget = interactive;
        return image;
    }

    internal static TMP_Text Label(RectTransform rect, string value, float size, Color color)
    {
        if (!rect.TryGetComponent<TMP_Text>(out var text))
        {
            text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        }
        text.font = SagaHud.Font;
        text.fontStyle = FontStyles.Normal;
        text.alignment = TextAlignmentOptions.Center;
        text.margin = Vector4.zero;
        text.color = color;
        text.enableAutoSizing = true;
        text.fontSizeMin = 24;
        text.fontSizeMax = size;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    internal static RectTransform Create(Transform parent, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        child.transform.SetParent(parent, false);
        return (RectTransform)child.transform;
    }

    internal static RectTransform Place(Transform item, float left = 0, float bottom = 0, float right = 1, float top = 1)
    {
        var rect = (RectTransform)item;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        rect.pivot = Vector2.one * .5f;
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.anchoredPosition3D = Vector3.zero;
        rect.sizeDelta = Vector2.zero;
        return rect;
    }
}
