using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Chronicle;

internal sealed class LegendTemple : MonoBehaviour
{
    private RectTransform _board;
    private LegendPage _data;
    private int _tab;
    private bool _gold;
    private RectTransform _metrics;
    private float _deadline;

    private static Sprite Illustration => SagaArt.Slice("LegendTemple", 0, new Rect(0, 0, 1536, 1024), 1536, 1024);
    private static string Title => DataBook.Text("Legends.Title", "Храм Легенд");

    internal static void Entrance(RectTransform page)
    {
        var gate = Frame(page, "Legends", 1395, 68, 182, 112, "frame/enamel");
        // The compressed texture is square. Both views restore the source's 3:2 proportions.
        var art = HubUi.Art(gate, "Temple", Illustration, 91, 42, 102, 68, false);
        Text(gate, "Title", Title, 22, 91, 89, 166, HubBanners.Gold);
        if (!Campaign.LegendsOpen)
        {
            SagaMenu.Padlock(HubUi.Box(gate, "Lock", 143, 49, 39, 43));
        }
        else HubUi.Glint(gate, 145, 33);
        HubUi.Bind(gate, () => Show(page)).targetGraphic = art;
    }

    private static void Show(RectTransform page)
    {
        if (page.Find("LegendsHall")) return;
        var panel = Open(page, "LegendsHall", Title, YandexGameBridge.CloseLegends);
        if (!Campaign.LegendsOpen)
        {
            var sky = SagaArt.Slice("LegendSky", 0, new Rect(0, 0, 1672, 941), 1672, 941);
            HubUi.Art(panel, "Aurora", sky, 815, 478, 1604, 928, false).transform.SetSiblingIndex(3);
            Artwork(panel, 815, 431, 792);
            var seal = Frame(panel, "Locked", 815, 711, 340, 82, "frame/enamel");
            SagaMenu.Padlock(HubUi.Box(seal, "Lock", 65, 40, 46, 52));
            Text(seal, "Status", DataBook.Text("Legends.Locked", "Закрыто"), 38, 200, 39, 199,
                new Color32(255, 108, 100, 255));
            var message = HubUi.Text(panel, "HowToUnlock", DataBook.Text("Legends.Unlock",
                "Храм откроется после победы над Владыкой подземелья на 100-м этаже."),
                31, 815, 835, 1520, 142, HubBanners.Cream, wrap: true);
            message.lineSpacing = -6;
            return;
        }

        Artwork(panel, 361, 334, 466);
        var best = Frame(panel, "PersonalBest", 361, 618, 602, 186, "frame/enamel");
        HubUi.Art(best, "Cup", HubArt.Trophy, 80, 90, 92, 92);
        Text(best, "Title", DataBook.Text("Legends.Record", "Твой рекорд"), 30, 345, 43, 402, HubBanners.Cream);
        var pack = BootStrap.GameInfoManager.Pack;
        int score = Math.Max(Campaign.Last, pack.Journey.BestFloor);
        Text(best, "BestFloor", DataBook.Format("Voyage16.Floor", $"Этаж {score}"),
            40, 345, 91, 402, HubBanners.Gold);
        Text(best, "Earned", DataBook.Format("Legends.Total", $"Заработано золота — {pack.Stats.Gold}"),
            29, 345, 137, 426, HubUi.Mint);
        HubUi.Text(panel, "Meaning", DataBook.Text("Legends.About",
            "Выбери рейтинг. Считаем зачищенные этажи или всё заработанное золото. Расходы не вычитаем."),
            26, 361, 858, 575, 102, HubUi.Frost, wrap: true);
        panel.gameObject.AddComponent<LegendTemple>().Load(false);
    }

    private static void Artwork(Transform parent, float x, float y, float width)
    {
        float height = width * 2 / 3;
        var mount = Frame(parent, "Illustration", x, y, width + 32, height + 32, "frame/enamel");
        HubUi.Art(mount, "Art", Illustration, width / 2 + 16, height / 2 + 16, width, height, false);
        HubUi.Glint(mount, 20, 20);
        HubUi.Glint(mount, width + 12, height + 12);
    }

    private void Load(bool login)
    {
        _data = null;
        _deadline = Time.unscaledTime + 15;
        Draw();
        YandexGameBridge.ReadLegends(data =>
        {
            if (!this || !isActiveAndEnabled) return;
            _deadline = 0;
            _data = data;
            Draw();
        }, login, _gold);
    }

    private void Update()
    {
        if (_deadline <= 0 || Time.unscaledTime < _deadline) return;
        _deadline = 0;
        YandexGameBridge.CloseLegends();
        _data = new LegendPage { status = "error" };
        Draw();
    }

    private void Draw()
    {
        if (_board)
        {
            _board.gameObject.SetActive(false);
            Destroy(_board.gameObject);
        }
        if (_metrics)
        {
            _metrics.gameObject.SetActive(false);
            Destroy(_metrics.gameObject);
        }
        _metrics = HubUi.Box(transform, "Metrics", 361, 760, 580, 95);
        string floors = DataBook.Text("Legends.Floors", "Этажи");
        string gold = DataBook.Text("Legends.Gold", "Золото");
        foreach (bool byGold in new[] { false, true })
        {
            bool active = _gold == byGold;
            var button = HubBanners.Panel(_metrics, byGold ? "ByGold" : "ByFloor",
                active ? BannerArt.Selected : BannerArt.Tab, byGold ? 435 : 145, 47);
            Text(button, "Name", byGold ? gold : floors, 34, 138, 44, 226, active ? HubBanners.Ink : HubBanners.Cream);
            HubUi.Bind(button, () =>
            {
                if (_gold == byGold) return;
                _gold = byGold;
                Load(false);
            });
        }
        _board = HubUi.Box(transform, "Ranks", 1132, 535, 878, 750);
        var tabs = new[] { DataBook.Text("Legends.Top10", "Топ-10"), DataBook.Text("Legends.Top20", "Топ-20"),
            DataBook.Text("Legends.Nearby", "Моё место") };
        for (int i = 0; i < tabs.Length; i++)
        {
            int tab = i;
            var button = HubBanners.Panel(_board, "Tab" + i, _tab == i ? BannerArt.Selected : BannerArt.Tab, 149 + i * 290, 51);
            Text(button, "Name", tabs[i], 34, 138, 44, 226, _tab == i ? HubBanners.Ink : HubBanners.Cream);
            HubUi.Bind(button, () =>
            {
                if (_tab == tab) return;
                _tab = tab;
                Draw();
            });
        }
        if (_data == null)
        {
            Message(DataBook.Text("Legends.Load", "Загрузка рейтинга…"));
            return;
        }
        if (_data.status == "offline")
        {
            Message(DataBook.Text("Legends.Offline", "Рейтинг доступен в Яндекс Играх. Твой рекорд сохранён на устройстве."));
            return;
        }
        if (_data.status == "error" || _tab == 2 && _data.status == "retry")
        {
            Message(DataBook.Text("Legends.Error", "Не удалось обновить рейтинг. Твой рекорд сохранён на устройстве."));
            HubUi.Action(_board, "RetryBoard", 0, DataBook.Text("Legends.Retry", "Повторить"),
                439, 558, 468, 105, () => Load(false));
            return;
        }
        if (_tab == 2 && _data.status == "guest")
        {
            Message(DataBook.Text("Legends.Guest", "Для участия в рейтинге нужен вход в Яндекс Игры."));
            HubUi.Action(_board, "SignIn", 0, DataBook.Text("Legends.Login", "Войти"),
                439, 558, 468, 105, () => Load(true));
            return;
        }
        var entries = (_data.entries ?? Array.Empty<LegendPage.Entry>()).Where(e => _tab == 2
            ? _data.rank > 0 && Math.Abs(e.rank - _data.rank) <= 10
            : e.rank <= (_tab == 0 ? 10 : 20)).ToArray();
        int current = Array.FindIndex(entries, e => e.rank == _data.rank);
        if (_tab == 2 && current < 0 || entries.Length == 0)
        {
            Message(DataBook.Text("Legends.Empty", "Пока нет записей. Рейтинг обновится после обработки результатов."));
            HubUi.Action(_board, "RetryBoard", 0, DataBook.Text("Legends.Retry", "Повторить"),
                439, 558, 468, 105, () => Load(false));
            return;
        }
        Text(_board, "Rank", DataBook.Text("Legends.Rank", "Место"), 25, 82, 133, 129, HubUi.Frost);
        Text(_board, "Name", DataBook.Text("Legends.Name", "Игрок"), 25, 357, 133, 220,
            HubUi.Frost, TextAlignmentOptions.MidlineLeft);
        Text(_board, "Metric", _gold ? gold : DataBook.Text("SagaHud.08", "Этаж"), 25, 746, 133, 164, HubUi.Frost);
        DrawRows(entries, current);
    }

    private void Message(string text) => HubUi.Text(_board, "Message", text, 39, 439, 354, 749, 252,
        HubBanners.Cream, wrap: true);

    private void DrawRows(LegendPage.Entry[] entries, int current)
    {
        const float spacing = 98;
        const float window = 581;
        float height = Math.Max(window, entries.Length * spacing);
        var view = HubUi.Box(_board, "List", 426, 453, 850, window);
        SagaMenu.Art(view, null, true).color = new Color(0, 0, 0, .02f);
        view.gameObject.AddComponent<RectMask2D>();
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view;
        var list = HubUi.Box(view, "Rows", 425, 0, 850, height);
        list.pivot = new Vector2(.5f, 1);
        scroll.content = list;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 55;
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            bool mine = i == current;
            var row = Frame(list, "Rank" + entry.rank, 423, i * spacing + 46, 828, 84,
                mine ? "path/thrower" : "frame/enamel", mine ? "cyan" : "gold");
            var medal = entry.rank switch
            {
                1 => HubBanners.Gold, 2 => HubUi.Frost, 3 => HubUi.Ember, _ => HubBanners.Cream
            };
            Text(row, "Rank", entry.rank.ToString(), 34, 70, 42, 94, medal);
            if (entry.rank <= 3) HubUi.Art(row, "Star", HubArt.Star, 102, 31, 27, 27);
            if (entry.hero >= 0) Portrait(row, 168, 42, 65, entry.hero == 1);
            else HubUi.Art(row, "Trophy", HubArt.Trophy, 168, 42, 63, 63);
            var name = string.IsNullOrWhiteSpace(entry.name) ? DataBook.Text("Legends.Hidden", "Имя скрыто") : entry.name;
            var label = Text(row, "Name", name, 32, 426, 42, 401, mine ? HubUi.Mint : HubBanners.Cream,
                TextAlignmentOptions.MidlineLeft);
            label.richText = false;
            label.parseCtrlCharacters = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            Text(row, "Score", entry.score.ToString(), 35, 712, 42, 193, HubBanners.Gold);
        }
        if (_tab == 2)
        {
            list.anchoredPosition = new Vector2(425, Mathf.Clamp((current + .5f) * spacing - window / 2, 0, height - window));
        }
        if (height <= window) return;
        var rail = HubUi.Art(_board, "Rail", null, 864, 453, 10, window);
        rail.color = new Color32(7, 17, 26, 255);
        float length = window * window / height;
        var thumb = HubUi.Art(rail.transform, "Thumb", null, 5, length / 2, 9, length);
        thumb.color = SagaMenu.Gold;
        void Follow(float value) => thumb.rectTransform.anchoredPosition =
            new Vector2(5, -length / 2 - (window - length) * Mathf.Clamp01(value));
        Follow(list.anchoredPosition.y / (height - window));
        scroll.onValueChanged.AddListener(pos => Follow(1 - pos.y));
    }
}
