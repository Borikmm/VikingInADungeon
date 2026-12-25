using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SagaMenu;

public class AchievementUIItem : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Transform rewardsIconsGrid;
    [SerializeField] private GameObject rewardIconPrefub;
    [SerializeField] private Sprite hiddenSprite;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private GameObject overlay;

    private Image _fill;
    private AchievementData _task;
    private float _amount;

    internal void Bind(RectTransform page)
    {
        // This item is reused across tabs and profiles. A ScrollRect drag cancels the button click.
        var tap = Place(Create(transform, "InspectTask"));
        var image = Art(tap, null, true);
        image.color = Color.clear;
        var button = tap.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => TaskDetails.Open(page, _task, _amount));
        var clue = Place(Create(tap, "DetailHint"), .727f, .708f, .9f, .85f);
        Art(clue, SagaArt.Frame(3)).preserveAspect = true;
        var mark = Label(Place(Create(clue, "Hint")), "?", 34, Gold);
        mark.font = SagaHud.Readable;
        mark.fontStyle = FontStyles.Bold;
        tap.gameObject.AddComponent<TaskHover>().Target = clue;
    }

    public void Setup(AchievementData achievement, float currentProgress)
    {
        _task = achievement;
        _amount = currentProgress;
        descriptionText.text = achievement.description;
        icon.sprite = Emblem(achievement.id);
        if (!_fill)
        {
            ConfigureCard(achievement);
        }

        bool complete = currentProgress >= achievement.maxProgress;
        progressText.text = complete ? DataBook.Text("AchievementUIItem.01", "Выполнено") : $"{currentProgress:0} / {achievement.maxProgress:0}";
        progressText.color = complete ? new Color32(101, 240, 191, 255) : Gold;
        _fill.color = progressText.color;
        progressBar.value = currentProgress / achievement.maxProgress;
    }

    private void ConfigureCard(AchievementData achievement)
    {
        overlay.SetActive(false);
        rewardsIconsGrid.gameObject.SetActive(false);
        transform.Find("RewardText").gameObject.SetActive(false);

        Art(Place(transform.Find("BG")), SagaArt.Card(true));
        Art(Place(icon.transform, .28f, .59f, .72f, .87f), Emblem(achievement.id)).preserveAspect = true;
        icon.useSpriteMesh = achievement.id == "GuardianShield";
        Label(Place(descriptionText.transform, .084f, .307f, .916f, .577f), achievement.description, 42, Cream);
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descriptionText.lineSpacing = -9;
        Label(Place(progressText.transform, .125f, .172f, .875f, .296f), "", 43, Gold);

        var track = Place(progressBar.transform, .149f, .124f, .851f, .153f);
        progressBar.transition = Selectable.Transition.None;
        progressBar.interactable = false;
        progressBar.handleRect.parent.gameObject.SetActive(false);
        progressBar.handleRect = null;
        progressBar.minValue = 0;
        progressBar.maxValue = 1;
        progressBar.wholeNumbers = false;
        Art(Place(track.Find("Background")), null).color = new Color32(69, 89, 73, 255);
        Place(progressBar.fillRect.parent);
        _fill = Art(Place(progressBar.fillRect), null);
        progressBar.fillRect.anchorMax = new Vector2(progressBar.normalizedValue, 1);
    }

    private static Sprite BossEmblem() => BootStrap.GameInfoManager.HasEncountered(EnemyType.Boss)
        ? SagaArt.Actor(5) : SagaArt.Item(7);

    internal static Sprite Emblem(string id) => id switch
    {
        "Training" => SagaArt.Actor(0),
        "RewardScroll" => SagaArt.Item(7),
        "FirstBlood" or "BerserkerAxe" => SagaArt.Item(3),
        "DoubleStrike" => SagaArt.Action(1),
        "GuardianBlock" => SagaArt.VikingPortrait(HeroPath.Guardian),
        "GuardianShield" => GuardianShield.Icon,
        "ThrowerHit" => SagaArt.Action(2),
        "ThrowerReturn" => SagaArt.Action(3),
        "SniperAim" => SagaArt.Item(4),
        "SniperShot" or "ScoutShot" => SagaArt.ArcherAction(0),
        "ScoutArrow" => SagaArt.Item(6),
        "BerserkerKills" => SagaArt.VikingPortrait(HeroPath.Berserker),
        "GuardianKills" => SagaArt.VikingPortrait(HeroPath.Guardian),
        "ThrowerKills" => SagaArt.VikingPortrait(HeroPath.Thrower),
        "SniperKills" or "ScoutKills" => SagaArt.Portrait(1),
        "BerserkerTalent" or "GuardianTalent" or "ThrowerTalent" or "SniperTalent" or "ScoutTalent" => SagaArt.Item(7),
        "BerserkerBoss" or "GuardianBoss" or "ThrowerBoss" or "SniperBoss" or "ScoutBoss" => BossEmblem(),
        "BreakCrate" or "Break10Crates" => SagaArt.Landscape(0),
        "Power5" => SagaArt.Landscape(1),
        "Shield5" => SagaArt.Landscape(2),
        "FirstLoot" => SagaArt.Landscape(3),
        "Stage4" => SagaArt.Item(3),
        "Stage5" => SagaArt.Item(1),
        "Stage10" => BootStrap.GameInfoManager.HasEncountered(EnemyType.mag) ? SagaArt.Actor(4) : SagaArt.Item(7),
        "Stage15" => SagaArt.Item(2),
        "FieldBarrel" => FieldArt.Barrel,
        "FieldIce" => FieldArt.Ice,
        "FieldChandelier" => FieldArt.Chandelier,
        "FieldHorn" => FieldArt.Horn,
        "FieldForge" => FieldArt.Forge,
        "Stage20" or "Finall" => BossEmblem(),
        "Kill10Range" => SagaArt.Item(4),
        "HubGold" => SagaArt.Insignia(1),
        "Kill25Archers" => BootStrap.GameInfoManager.HasEncountered(EnemyType.archer) ? SagaArt.Actor(3) : SagaArt.Item(4),
        "Kill50Range" => SagaArt.Item(4),
        "ArcherKnife" => SagaArt.ArcherAction(1),
        "Get50Damage" => SagaArt.Item(5),
        "Get100Damage" => SagaArt.Item(8),
        _ => SagaArt.Actor(2)
    };
}
