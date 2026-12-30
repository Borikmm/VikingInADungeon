using TMPro;
using UnityEngine;

// The centre never depends on which neighbouring panels are visible.
internal sealed class ForgeFloor
{
    private readonly TMP_Text _word;
    private readonly TMP_Text _number;
    private readonly RectTransform _boss;

    internal ForgeFloor(TMP_Text objective)
    {
        var canvas = objective.transform.parent.parent;
        var plate = SagaMenu.Create(canvas, "Floor");
        SagaHud.Place(plate, .5f, 1, 264, 95, 0, -59.5f);
        plate.SetAsFirstSibling();
        ForgeHud.Plate(plate, "frame/steel");
        _word = ForgeHud.Label(plate, "", 132, 62.5f, 120, 60, 36);
        _word.name = "FloorLabel";
        _number = ForgeHud.Label(plate, "", 132, 62.5f, 136, 70, 48);
        _number.enableAutoSizing = true;
        _number.fontSizeMin = 16;
        _number.fontSizeMax = 48;
        _number.textWrappingMode = TextWrappingModes.NoWrap;
        _number.name = "FloorNumber";
        _number.color = new Color32(255, 207, 81, 255);
        _word.alignment = _number.alignment = TextAlignmentOptions.Baseline;
        _word.enableAutoSizing = true;
        _word.fontSizeMax = 36;
        _word.fontSizeMin = 14;

        // Boss arenas have no random encounters. Use the same slot for the objective and HP.
        _boss = Report(canvas, "BossReport");
        objective.transform.SetParent(_boss, false);
        SagaHud.Place(objective.transform, .5f, .5f, 176, 38, 0, 15);
        objective.font = _word.font;
        objective.fontSharedMaterial = _word.fontSharedMaterial;
        objective.enableAutoSizing = true;
        objective.fontSizeMin = 14;
        objective.fontSizeMax = 25;
        objective.alignment = TextAlignmentOptions.Midline;
        objective.textWrappingMode = TextWrappingModes.NoWrap;
        objective.color = _number.color;
        objective.raycastTarget = false;
    }

    internal static RectTransform Report(Transform canvas, string name)
    {
        var plate = SagaMenu.Create(canvas, name);
        SagaHud.Place(plate, .5f, 1, 204, 95, -257, -59.5f);
        plate.SetAsFirstSibling();
        ForgeHud.Plate(plate, "frame/steel");
        return plate;
    }

    internal void Display(int floor, bool boss)
    {
        _boss.gameObject.SetActive(boss);
        _number.text = floor.ToString();
        _word.text = DataBook.Text("ScoreManager.01", "Этаж");
        // Значок испытания остаётся внутри той же рамки даже при активном двойном ходе.
        bool trial = DeepRules.Trial(floor) != DeepTrial.None;
        float reserved = trial ? 58 : 0;
        float center = 132 + reserved * .5f;
        _number.rectTransform.sizeDelta = new Vector2(trial ? 100 : 136, 70);
        // Account for different glyph bearings, e.g. 1 versus 100, at the same baseline.
        _number.ForceMeshUpdate(true);
        var digits = _number.textBounds;
        const float gap = 12;
        _word.rectTransform.sizeDelta = new Vector2(220 - reserved - gap - digits.size.x, 60);
        _word.ForceMeshUpdate(true);
        var word = _word.textBounds;
        _word.rectTransform.anchoredPosition = new Vector2(center - (gap + digits.size.x) / 2 - word.center.x, -62.5f);
        _number.rectTransform.anchoredPosition = new Vector2(center + (gap + word.size.x) / 2 - digits.center.x, -62.5f);
    }
}
