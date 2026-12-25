using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A read-only view of the next hit, before the target's own defenses.
internal sealed class DamageMedallion
{
    private readonly TMP_Text _amount;
    private readonly Image _weapon;
    private readonly Image _flight;
    internal static Sprite Fist => SagaArt.Slice("Fist", 0, new Rect(0, 0, 256, 256), 256, 256);

    public DamageMedallion(Transform parent)
    {
        var disc = SagaHud.Image(parent, "DamageMedallion", SagaArt.Plate(5)).transform;
        SagaHud.Place(disc, 0, 1, 309, 119, 171, -284);
        _weapon = SagaHud.Image(disc, "HeldWeapon", null);
        _weapon.preserveAspect = true;
        SagaHud.Place(_weapon.transform, .5f, .5f, 90, 90, -93);
        _flight = SagaHud.Image(disc, "ThrowPreview", SagaArt.Item(6));
        _flight.preserveAspect = true;
        SagaHud.Place(_flight.transform, .5f, .5f, 88, 39, -92, -30);
        Caption(disc, DataBook.Text("DamageMedallion.01", "Урон"), 35, 3, 0, 100).color = Color.white;
        _amount = Caption(disc, "", 55, 87, 0, 72);
        _amount.name = "DamageValue";
        _amount.fontSizeMin = 38;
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
        Sprite weapon;
        bool throwing = player.HasAxe && player.ModeNow is PlayerVikingRangeAttackMode;
        int tier = Expedition.Axe?.Tier ?? 0;
        int damage;
        bool useKnife = knifeUnlocked && (player.ModeNow is PlayerAttackMode || !build.CanShoot);
        if (player is PlayerArcher && !useKnife)
        {
            weapon = HubArt.Weapon(tier, true);
            damage = build.ShotDamage;
        }
        else if (throwing)
        {
            weapon = HubArt.Weapon(tier);
            damage = build.PreviewThrow(player.ThrowPower);
        }
        else
        {
            weapon = player is PlayerArcher ? SagaArt.Symbol(6) :
                player.HasAxe ? HubArt.Weapon(tier) : Fist;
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
        _flight.enabled = throwing;
        _weapon.sprite = weapon;
        _weapon.rectTransform.anchoredPosition = throwing ? new Vector2(-85, 11) : new Vector2(-93, 0);
        _weapon.rectTransform.sizeDelta = Vector2.one * (throwing ? 72 : 90);
        _amount.text = damage > 0 ? damage.ToString() : "—";
        _amount.color = damage == 0 ? Color.gray : new Color32(255, 182, 115, 255);
    }
}
