using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class HealthHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Player _hero;
    private ForgeHint _sheet;
    private (int Xp, int Max, int Ward) _shown;

    internal static void Bind(Image health, Player player)
    {
        // Keep the portrait dedicated to the path guide. Hearts and the fraction share a hit area.
        var area = SagaHud.Image(health.transform, "HealthValue", null);
        area.color = Color.clear;
        area.canvasRenderer.cullTransparentMesh = false;
        area.raycastTarget = true;
        SagaHud.Place(area.transform, 0, .5f, 408, 128, 293);
        area.gameObject.AddComponent<HealthHint>()._hero = player;
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (!_sheet && _hero) Show();
    }

    public void OnPointerExit(PointerEventData data) => OnDisable();

    private void OnDisable()
    {
        if (_sheet) _sheet.Hide();
    }

    private void LateUpdate()
    {
        if (_sheet && _hero && _shown != (_hero.XP, _hero.MaxHealth, _hero.Build.Ward))
        {
            Show();
        }
    }

    private void Show()
    {
        var build = _hero.Build;
        _shown = (_hero.XP, _hero.MaxHealth, build.Ward);
        _sheet = ForgeHint.Open(transform, "HealthBreakdown", ForgeHint.Anchor.Health);
        _sheet.Closed += () => _sheet = null;

        // A newly earned permanent quest reward starts on the next expedition.
        // Derive its *applied* bonus from the current max, including a resumed save.
        int path = build.Path switch
        {
            HeroPath.Guardian => RunBuild.GuardianHealth,
            HeroPath.Berserker => RunBuild.BerserkerHealth,
            _ => 0
        };
        int initial = _shown.Max - build.HealthUpgrades - build.Skills.GiantHealth - path - Expedition.ExtraHealth;
        int basis = Mathf.Min(initial, DataBook.Int(build.IsArcher ? "archer.health" : "viking.health", initial));
        var heart = SagaArt.Item(8);
        var rows = new List<(string, string, int, Sprite)>
        {
            ("Base", PathGuide.PathName(HeroPath.None, build.IsArcher), basis, heart),
            ("Quests", DataBook.Text("QuestPanel.01", "Квесты"), initial - basis, ForgeHud.Get("buttons/scroll")),
            ("Armor", Expedition.Skin?.Name, Expedition.ExtraHealth, ForgeHint.Art("combat_helm")),
            ("Path", PathGuide.Title(_hero), path, ForgeHud.Get("path/helmet")),
            ("Giant", Feats.Name(Feat.Giant), build.Skills.GiantHealth, Feats.Icon(Feat.Giant)),
            ("Temper", DataBook.Text("VikingRewardsManager.61", "Закалка"), build.HealthUpgrades, heart)
        };
        string ward = _shown.Ward == 0 ? null : DataBook.Format("BattleHint.Ward",
            $"Синие сердца — {_shown.Ward}. Они принимают урон первыми.");
        _sheet.Breakdown(DataBook.Text("BattleHint.Health", "Здоровье"), heart, rows,
            DataBook.Text("BattleHint.Now", "Сейчас"), $"{_shown.Xp}/{_shown.Max}", ward, false);
    }
}
