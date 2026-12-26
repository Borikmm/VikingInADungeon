using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SagaHud
{
    private static readonly Color Ink = new Color32(255, 232, 184, 255);
    public static TMP_FontAsset Font => Resources.Load<TMP_FontAsset>("Fonts/Ponomr/Ponomar-Regular SDF");

    public static TMP_FontAsset Readable => Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

    public static void Place(Transform target, float x, float y, float width, float height, float dx = 0, float dy = 0)
    {
        var rect = (RectTransform)target;
        rect.anchorMin = rect.anchorMax = new Vector2(x, y);
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(dx, dy);
        rect.localScale = Vector3.one;
    }

    internal static void GoldBorder(RectTransform panel)
    {
        foreach (float side in new[] { 0f, 1f })
        {
            var horizontal = Image(panel, "GoldRail", null);
            var vertical = Image(panel, "GoldRail", null);
            horizontal.color = vertical.color = new Color32(255, 202, 71, 255);
            Place(horizontal.transform, .5f, side, panel.rect.width, 4, 0, side == 0 ? 2 : -2);
            Place(vertical.transform, side, .5f, 4, panel.rect.height, side == 0 ? 2 : -2);
        }
    }

    public static Image Image(Transform parent, string name, Sprite sprite)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        SagaArt.Style(image);
        image.raycastTarget = false;
        return image;
    }

    public static TMP_Text Text(Transform parent, string title, float size)
    {
        var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.text = title;
        label.font = Font;
        label.fontSize = size;
        label.color = Ink;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    public static Button Button(Transform parent, string name, string title, int frame, UnityEngine.Events.UnityAction click)
    {
        var image = Image(parent, name, SagaArt.Frame(frame));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(click);
        var label = Text(image.transform, title, 44);
        Place(label.transform, 0.5f, 0.5f, 480, 80);
        return button;
    }

    public static void Board(Map map)
    {
        var camera = Camera.main;
        var corner = map.GetCellWithXY(map.X - 1, map.Y - 1);
        var centre = (map.GetCellWithXY(0, 0).transform.position + corner.transform.position) * 0.5f;
        float halfHeight = map.Y == 6 ? 4.45f : 5.55f;
        camera.orthographicSize = halfHeight;
        camera.transform.position = new Vector3(centre.x, centre.y + 0.04f, camera.transform.position.z);
        var bg = GameObject.Find("CanvasBG").GetComponentInChildren<Image>();
        bg.sprite = SagaArt.Background(false);
        bg.color = Color.white;
        bg.raycastTarget = false;
        bg.rectTransform.anchorMin = Vector2.zero;
        bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
    }

    public static void Game(MSManager game, Player player, GameObject result)
    {
        var canvas = GameObject.Find("Canvas").transform;
        var stage = canvas.Find("Statistic/Stage");
        var plate = Image(canvas, "Floor", SagaArt.Plate(4));
        Place(plate.transform, 0.5f, 1, 318, 114, 0, -58);
        plate.transform.SetAsFirstSibling();
        stage.SetParent(plate.transform, false);
        Place(stage, 0.5f, 0.5f, 290, 86);
        var label = stage.GetComponent<TMP_Text>();
        label.font = Font;
        label.fontSize = 56;
        label.enableAutoSizing = true;
        label.fontSizeMin = 31;
        label.fontSizeMax = 56;
        label.color = Ink;
        label.alignment = TextAlignmentOptions.Midline;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        canvas.Find("Settings").gameObject.SetActive(false);
        var menu = Image(canvas, "PausePanel", null);
        menu.color = new Color32(2, 14, 14, 228);
        menu.rectTransform.anchorMin = Vector2.zero;
        menu.rectTransform.anchorMax = Vector2.one;
        menu.rectTransform.sizeDelta = Vector2.zero;
        menu.raycastTarget = true;
        menu.gameObject.SetActive(false);
        var settings = Button(canvas, "Pause", DataBook.Text("SagaHud.01", "Меню"), 1, () =>
        {
            if (player.IsBusy || !player.CanAction)
            {
                return;
            }
            BootStrap.EventBus.Raise(new CanNotAction());
            menu.transform.SetAsLastSibling();
            menu.gameObject.SetActive(true);
        });
        settings.image.sprite = SagaArt.Plate(4);
        var menuTitle = settings.GetComponentInChildren<TMP_Text>();
        menuTitle.font = Readable;
        menuTitle.fontStyle = FontStyles.Bold;
        menuTitle.fontSize = 36;
        Place(settings.transform, 1, 1, 219, 100, -134, -57);
        Place(Button(menu.transform, "Continue", DataBook.Text("SagaHud.02", "Продолжить"), 0, () =>
        {
            menu.gameObject.SetActive(false);
            BootStrap.EventBus.Raise(new CanAction());
        }).transform, 0.5f, 0.5f, 540, 122, 0, 406);
        Place(Button(menu.transform, "Achievements", DataBook.Text("SagaHud.03", "Квесты"), 1, game.OnnAchivements).transform,
            0.5f, 0.5f, 540, 122, 0, 272);
        Place(Button(menu.transform, "Almanac", DataBook.Text("SagaHud.04", "Альманах"), 1, () =>
        {
            BootStrap.MusicManager.PlaySound("Button");
            EnemyAlmanac.Show(menu.transform);
        }).transform, .5f, .5f, 540, 122, 0, 138);
        Place(Button(menu.transform, "RunSettings", DataBook.Text("SagaMenu.06", "Настройки"), 1,
            () => SoundSettings.InRun(menu.transform)).transform, .5f, .5f, 540, 122, 0, 4);
        Place(Button(menu.transform, "Restart", DataBook.Text("SagaHud.05", "Начать заново"), 1, game.ReloadLevel).transform,
            0.5f, 0.5f, 540, 122, 0, -130);
        Place(Button(menu.transform, "Leave", DataBook.Text("SagaHud.06", "В главное меню"), 2, game.ExitInMenu).transform,
            0.5f, 0.5f, 540, 122, 0, -264);

        if (DeveloperMode.Enabled)
        {
            var clear = Button(menu.transform, "DevClearFloor", DataBook.Text("SagaHud.DevClear", "Зачистить этаж"), 0, () =>
            {
                menu.gameObject.SetActive(false);
                BootStrap.EventBus.Raise(new CanAction());
                DeveloperMode.ClearFloor(player.Map);
            });
            Place(clear.transform, .5f, .5f, 540, 122, 0, -398);
        }
        var panel = result.transform;
        var shade = panel.Find("Overlay");
        shade.SetAsFirstSibling();
        var backdrop = panel.Find("BG").GetComponent<Image>();
        backdrop.sprite = SagaArt.Card(true);
        SagaArt.Style(backdrop);
        backdrop.color = Color.white;
        Place(backdrop.transform, .5f, .5f, 1170, 985);
        var again = panel.Find("Button");
        var againImage = again.GetComponent<Image>();
        againImage.sprite = SagaArt.Frame(0);
        SagaArt.Style(againImage);
        againImage.color = Color.white;
        var againText = again.GetComponentInChildren<TMP_Text>();
        againText.text = DataBook.Text("SagaHud.07", "Ещё раз");
        foreach (var text in result.GetComponentsInChildren<TMP_Text>(true))
        {
            text.font = Font;
            text.color = Ink;
            text.enableAutoSizing = false;
            text.fontSize = 48;
            text.alignment = TextAlignmentOptions.Midline;
            if (text == againText)
            {
                continue;
            }
            if (text.name == "Score")
            {
                text.fontSize = 51;
                text.color = SagaMenu.Gold;
                Place(text.transform, .5f, .5f, 540, 62, 0, 209);
            }
            else if (text.text.Contains("счет"))
            {
                // ScoreManager now sets the floor name and number on the same baseline.
                text.gameObject.SetActive(false);
            }
            else
            {
                text.name = "ResultTitle";
                text.text = DataBook.Text("SagaHud.09", "Вылазка окончена");
                text.fontSize = 59;
                Place(text.transform, .5f, .5f, 780, 78, 0, 274);
            }
        }
        var skull = Image(panel, "DefeatSkull", SagaArt.Slice("DefeatSkull", 0,
            new Rect(0, 0, 256, 256), 256, 256));
        Place(skull.transform, .5f, .5f, 115, 115, 0, 359);
        Button(panel, "Return", DataBook.Text("SagaHud.10", "В меню"), 1, game.ExitInMenu);
        Button(panel, "VisitHub", DataBook.Text("ExpeditionBar.01", "В хаб"), 0, game.VisitHub);
    }

    public static Image Health(XPBar health, Player player)
    {
        var canvas = health.transform.parent;
        bool compact = player.IsTutor;
        var plate = Image(canvas, "Health", SagaArt.Plate(4));
        float width = compact ? 427 : 510;
        Place(plate.transform, 0, 1, width, 144, 68 + width * .5f, -75);
        if (compact)
        {
            plate.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
        }
        plate.transform.SetAsFirstSibling();

        var face = compact ? SagaArt.Portrait(0)
            : HubArt.Portrait(player.Build.Path, player is PlayerArcher, Expedition.Skin?.Tier ?? 0);
        var portrait = Image(plate.transform, "Hero", face);
        Place(portrait.transform, 0, .5f, 145, 145, 11);

        TMP_Text count = null;
        if (!compact)
        {
            count = Text(plate.transform, "", 60);
            count.font = Readable;
            count.fontStyle = FontStyles.Bold;
            Place(count.transform, 0, .5f, 100, 84, 438);
            count.alignment = TextAlignmentOptions.Midline;
            count.enableAutoSizing = true;
            count.fontSizeMin = 36;
            count.fontSizeMax = 44;
        }

        health.transform.SetParent(plate.transform, false);
        Place(health.transform, 0, .5f, compact ? 266 : 295, 102, compact ? 223 : 240);
        health.BindHud(count);
        return portrait;
    }
}
