using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Keep the central floor panel and the pause button in their existing slots.
internal static class FireReport
{
    private static RectTransform _group;
    private static CanvasGroup _ordinary;
    private static RectTransform _floor;
    private static Vector2 _floorPosition;
    private static Vector3 _floorScale;
    private static Gauge _lord, _axe, _crown;
    private static TMP_Text _phase;

    internal static void Clear()
    {
        if (_ordinary) _ordinary.alpha = 1;
        if (_floor)
        {
            _floor.anchoredPosition = _floorPosition;
            _floor.localScale = _floorScale;
            _floor = null;
        }
        if (_group)
        {
            _group.gameObject.SetActive(false);
            Object.Destroy(_group.gameObject);
        }
        _group = null;
        _lord = _axe = _crown = null;
    }

    private static void Create()
    {
        if (_group) return;
        var canvas = GameObject.Find("Canvas").transform;
        _floor = canvas.Find("Floor") as RectTransform;
        if (_floor)
        {
            // Leave the throne and its chain anchors visible directly below the floor number.
            _floorPosition = _floor.anchoredPosition;
            _floorScale = _floor.localScale;
            _floor.localScale *= .61f;
            _floor.anchoredPosition = new Vector2(_floorPosition.x, -34);
        }
        var report = canvas.Find("BossReport");
        if (report)
        {
            if (!report.TryGetComponent(out _ordinary)) _ordinary = report.gameObject.AddComponent<CanvasGroup>();
            _ordinary.alpha = 0;
        }
        _group = SagaMenu.Create(canvas, "FireReport");
        _group.SetAsFirstSibling();
        SagaHud.Place(_group, .5f, 1, 458, 194, -257, -59.5f);
        _group.localScale = Vector3.one * .47f;
    }

    internal static void Lord(int hp, int phase)
    {
        Create();
        if (_lord == null)
        {
            _lord = new Gauge("Lord", DataBook.Text("DungeonBoss.02", "Владыка пламени"), 0);
            var plate = Piece(_group, "Phase", 405, 61, 69, 72);
            _phase = ForgeHud.Label(plate.transform, "", 34.5f, 36, 61, 64, 42);
            _phase.color = ForgeHint.Gold;
        }
        _phase.text = phase switch { 1 => "I", 2 => "II", _ => "III" };
        _lord.Show(hp, DungeonBoss.MaxHealth);
    }

    internal static void Split(int axeHp, int crownHp)
    {
        if (!_group || _axe == null)
        {
            Clear();
            Create();
            _axe = new Gauge("Axe", DataBook.Text("Boss.Axe", "Секира"), 51);
            _crown = new Gauge("Crown", DataBook.Text("Boss.Crown", "Корона"), -51);
        }
        int limit = Mathf.Max(1, DataBook.Int("fire.split", 60) / 2);
        _axe.Show(axeHp, limit);
        _crown.Show(crownHp, limit);
    }

    private static Image Piece(Transform parent, string name, float x, float y, float width, float height)
    {
        var image = SagaHud.Image(parent, name, BossAtlas.Current[name].Sprite);
        SagaHud.Place(image.transform, 0, 1, width, height, x, -y);
        return image;
    }

    private sealed class Gauge
    {
        private readonly Image _base, _track, _socket, _fill, _icon;
        private readonly TMP_Text _amount, _name;
        private readonly string _style;

        internal Gauge(string id, string name, float y)
        {
            _style = id == "Crown" ? "Amber" : "Gold";
            bool lord = id == "Lord";
            _base = Piece(_group, _style + "Base", 229, 97 - y, 464, lord ? 194 : 96);
            _base.name = id;
            var panel = _base.transform;
            float socketSize = lord ? 95 : 78;
            _socket = Piece(panel, _style + "Socket", lord ? 65 : 49, lord ? 61 : 48, socketSize, socketSize);
            _icon = Piece(panel, "Icon" + id, lord ? 65 : 49, lord ? 61 : 48, socketSize - 2, socketSize - 2);
            float cx = lord ? 232 : 272;
            float cy = lord ? 146 : 66;
            float width = lord ? 422 : 350;
            float height = lord ? 59 : 38;
            _track = Piece(panel, _style + "Track", cx, cy, width, height);
            _fill = Piece(panel, _style + "Fill", cx, cy, width - 7, height - 7);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillOrigin = 0;
            _name = ForgeHud.Label(panel, name, lord ? 238 : 272, lord ? 61 : 28,
                lord ? 245 : 339, lord ? 96 : 44, lord ? 46 : 39);
            _name.enableAutoSizing = true;
            _name.fontSizeMax = lord ? 46 : 39;
            _name.textWrappingMode = lord ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            _amount = ForgeHud.Label(panel, "", cx, cy, 330, lord ? 60 : 42, lord ? 48 : 36);
            _amount.enableAutoSizing = false;
        }

        internal void Show(int hp, int max)
        {
            string key = hp > 0 ? _style : "Spent";
            _base.sprite = BossAtlas.Current[key + "Base"].Sprite;
            _socket.sprite = BossAtlas.Current[key + "Socket"].Sprite;
            _track.sprite = BossAtlas.Current[key + "Track"].Sprite;
            _icon.color = hp > 0 ? Color.white : Color.gray;
            _name.color = hp > 0 ? ForgeHint.Gold : Color.gray;
            _fill.fillAmount = max > 0 ? (float)hp / max : 0;
            _amount.text = hp + " / " + max;
        }
    }
}
