using TMPro;
using UnityEngine;

// A read-only view of the next hit, before the target's own defenses.
internal sealed class DamageMedallion
{
    private readonly TMP_Text _amount;
    private readonly TMP_Text _action;

    public DamageMedallion(Transform parent)
    {
        var disc = SagaHud.Image(parent, "DamageMedallion", SagaArt.Plate(5)).transform;
        SagaHud.Place(disc, 0, 1, 309, 119, 171, -284);
        var sword = SagaHud.Image(disc, "Sword", SagaArt.Symbol(4));
        sword.preserveAspect = true;
        SagaHud.Place(sword.transform, .5f, .5f, 85, 84, -102);
        Caption(disc, DataBook.Text("DamageMedallion.01", "Урон"), 35, -4, 17, 107).color = Color.white;
        _amount = Caption(disc, "", 55, 87, 0, 72);
        _amount.name = "DamageValue";
        _amount.fontSizeMin = 38;
        _action = Caption(disc, "", 23, -4, -22, 107);
        _action.name = "DamageAction";
        _action.color = SagaMenu.Gold;
    }

    private static TMP_Text Caption(Transform parent, string title, float size, float x, float y, float width)
    {
        var label = SagaHud.Text(parent, title, size);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Midline;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .8f;
        label.fontSizeMax = size;
        SagaHud.Place(label.transform, .5f, .5f, width, size * 1.45f, x, y);
        return label;
    }

    public void Refresh(Player player, bool knifeUnlocked)
    {
        var build = player.Build;
        string action;
        int damage;
        bool useKnife = knifeUnlocked && (player.ModeNow is PlayerAttackMode || !build.CanShoot);
        if (player is PlayerArcher && !useKnife)
        {
            action = DataBook.Text("DamageMedallion.02", "Выстрел");
            damage = build.ShotDamage;
        }
        else if (player.HasAxe && player.ModeNow is PlayerVikingRangeAttackMode)
        {
            action = DataBook.Text("DamageMedallion.03", "Бросок");
            damage = build.PreviewThrow(player.ThrowPower);
        }
        else
        {
            action = player is PlayerArcher ? DataBook.Text("DamageMedallion.04", "Нож") : player.HasAxe ? DataBook.Text("DamageMedallion.05", "Удар") : DataBook.Text("DamageMedallion.06", "Кулак");
            damage = build.PreviewAttack(player.MeleePower, player.HasAxe);
        }

        // Only include bonuses that do not depend on which enemy is picked.
        if (damage > 0 && (player.HasAxe || player is PlayerArcher) && build.Skills.Charged)
        {
            damage += build.Skills.Power(Feat.Charge);
        }
        if (player.HasAxe && player.ModeNow is not PlayerVikingRangeAttackMode && build.Skills.Grit)
        {
            damage += build.Skills.Power(Feat.Grit);
        }
        _action.text = action;
        _amount.text = damage > 0 ? damage.ToString() : "—";
        _amount.color = damage == 0 ? Color.gray : new Color32(255, 182, 115, 255);
    }
}
