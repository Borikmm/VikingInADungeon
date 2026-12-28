using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class GiantProgress
{
    private readonly Transform _canvas;
    private readonly RectTransform _plate;
    private readonly TMP_Text _left;
    private readonly TMP_Text _gain;
    private readonly Image _heart;
    private readonly Image[] _ticks = new Image[10];

    internal GiantProgress(Transform canvas)
    {
        _canvas = canvas;
        _plate = ForgeFloor.Report(canvas, "GiantProgress");
        _plate.Find("frame_steel").GetComponent<Image>().color = new Color32(255, 158, 177, 255);
        _left = ForgeHud.Label(_plate, "", 102, 27, 159, 32, 24);
        _gain = ForgeHud.Label(_plate, "", 86, 51, 74, 34, 29);
        _gain.color = SagaMenu.Gold;
        _heart = SagaHud.Image(_plate, "Heart", SagaArt.Item(8));
        for (int i = 0; i < _ticks.Length; i++)
        {
            _ticks[i] = SagaHud.Image(_plate, "Progress", null);
        }
    }

    internal void Display(RunSkills skills)
    {
        int left = skills.UntilHeart;
        _plate.gameObject.SetActive(left > 0);
        if (left == 0) return;

        int rank = skills.Rank(Feat.Giant);
        int step = Feats.Step(Feat.Giant, rank);
        int gain = Mathf.Min(skills.Power(Feat.Giant), Feats.Cap(Feat.Giant, rank) - skills.GiantHealth);
        bool compact = Visible("BossReport") || Visible("FieldReport");
        string count = left % 10 == 1 && left % 100 != 11 ? DataBook.Format("Giant.One", $"{left} враг") :
            left % 10 is >= 2 and <= 4 && left % 100 is not (>= 12 and <= 14) ? DataBook.Format("Giant.Few", $"{left} врага") :
            DataBook.Format("Giant.Many", $"{left} врагов");
        _left.text = compact ? count : DataBook.Format("Giant.Remaining", $"Ещё {count}");
        _gain.text = "+" + gain;
        SagaHud.Place(_plate, .5f, 1, 204, compact ? 48 : 95, -257, compact ? -135 : -59.5f);
        SagaHud.Place(_left.transform, .5f, .5f, compact ? 91 : 159, 32, compact ? -38 : 0, compact ? 0 : 20);
        SagaHud.Place(_gain.transform, .5f, .5f, compact ? 45 : 74, 34, compact ? 31 : -16, compact ? 0 : -5);
        SagaHud.Place(_heart.transform, .5f, .5f, 25, 25, compact ? 69 : 23, compact ? 0 : -4);
        int bars = Mathf.Min(step, _ticks.Length);
        float pitch = 154f / bars;
        for (int i = 0; i < _ticks.Length; i++)
        {
            var tick = _ticks[i];
            tick.gameObject.SetActive(!compact && i < bars);
            if (compact || i >= bars) continue;
            tick.color = i < (step - left) * bars / step ? SagaMenu.Gold : new Color32(88, 65, 81, 255);
            SagaHud.Place(tick.transform, .5f, .5f, pitch - 3, 7, (i - (bars - 1) * .5f) * pitch, -27);
        }
    }

    private bool Visible(string name)
    {
        var report = _canvas.Find(name);
        return report && report.gameObject.activeSelf;
    }
}
