using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class QuestPanel : MonoBehaviour
{
    private readonly GoalRow[] _rows = new GoalRow[3];
    private AchievementsManager _progress;
    private MSManager _game;
    private Player _player;
    private Image _panel;
    private Image _rail;
    private Image _arrows;
    private TMP_Text _armor;
    private GuardianCharges _charges;
    private TMP_Text _ammo;
    private TMP_Text _power;
    private TMP_Text _shield;
    private TMP_Text _stance;
    private TalentBar _talents;
    private TMP_Text _strike;
    private TMP_Text _dash;
    private TMP_Text _protected;
    private TMP_Text _empowered;
    private TMP_Text _push;
    private TMP_Text _thor;
    private TMP_Text _cry;
    private readonly TMP_Text[] _visible = new TMP_Text[13];
    private int _floor;
    private HeroPath _path;
    private bool _refresh = true;

    public void Init(Player player)
    {
        _player = player;
        _game = FindAnyObjectByType<MSManager>();
        _progress = AchievementsManager.Instance;
        _progress.ProgressChanged += OnProgressChanged;
        _panel = SagaHud.Image(transform, "Goals", null);
        _panel.color = new Color(0, 0, 0, .01f);
        foreach (string part in new[] { "shadow", "rim", "body", "keyline" })
        {
            ForgeHud.Layer(_panel.transform, "quest/" + part);
        }
        _rail = ForgeHud.Part(_panel.transform, "quest/rail", 167.5f, 108, 279, 8);
        var tab = HubUi.Box(_panel.transform, "TaskHeader", 167.5f, 56, 300, 78);
        var enamel = ForgeHud.Plate(tab, "frame/enamel");
        ForgeHud.Part(tab, "buttons/scroll", 51, 39, 63, 58);
        ForgeHud.Label(tab, DataBook.Text("QuestPanel.01", "Квесты"), 158, 38, 148, 60, 38);

        // Only the chevrons fold the tracker. Everything else still opens the full quest book.
        var toggle = SagaHud.Image(tab, "ToggleQuests", null);
        SagaHud.Place(toggle.transform, 1, .5f, 77, 78, -38.5f);
        toggle.color = _panel.color;
        toggle.raycastTarget = true;
        _arrows = ForgeHud.Part(toggle.transform, "buttons/arrows", 34, 39, 33.12f, 24.84f);
        var fold = toggle.gameObject.AddComponent<Button>();
        fold.targetGraphic = _arrows;
        fold.navigation = new Navigation { mode = Navigation.Mode.None };
        fold.onClick.AddListener(ToggleQuests);
        _panel.raycastTarget = true;
        var inspect = _panel.gameObject.AddComponent<Button>();
        inspect.targetGraphic = enamel;
        inspect.navigation = new Navigation { mode = Navigation.Mode.None };
        inspect.onClick.AddListener(() =>
        {
            if (!CanUseQuests)
            {
                return;
            }
            BootStrap.MusicManager.PlaySound("Button");
            BootStrap.EventBus.Raise(new CanNotAction());
            _game.OnnAchivements();
            var page = BootStrap.Achivements.transform.GetChild(0);
            if (!page.TryGetComponent<TaskReturn>(out var resume))
            {
                resume = page.gameObject.AddComponent<TaskReturn>();
            }
            resume.Hero = _player;
        });
        _panel.gameObject.AddComponent<TaskHover>().Target = tab;
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i] = new GoalRow(_panel.transform, i);
        }

        _armor = Badge("Armor", GuardianShield.Icon);
        _armor.color = SagaMenu.Cream;
        _armor.transform.parent.GetChild(0).GetComponent<Image>().color = new Color(.68f, .68f, .68f);
        _ammo = Badge("Quiver", SagaArt.Item(6));
        _power = Badge("Power", HubArt.Rune(1));
        _shield = Badge("Shield", HubArt.Rune(2));
        BattleHint.Rune(_power.transform.parent.GetComponent<Image>(), true, player);
        BattleHint.Rune(_shield.transform.parent.GetComponent<Image>(), false, player);
        _stance = Badge("Stance", SagaArt.Item(5));
        _strike = Badge("OpeningStrike", TalentArt.Get("strike"));
        _protected = Badge("Invulnerable", HubArt.Icon(Expedition.Item("immunity")));
        _empowered = Badge("Empowered", HubArt.Icon(Expedition.Item("power")));
        _dash = Badge("Dash", TalentArt.Get("dash"));
        var back = _dash.transform.parent.GetComponent<Image>();
        back.raycastTarget = true;
        var dash = back.gameObject.AddComponent<Button>();
        dash.targetGraphic = back;
        dash.navigation = new Navigation { mode = Navigation.Mode.None };
        dash.onClick.AddListener(_player.ToggleDash);
        SagaFocus.Create(back.transform);
        _push = ActiveBadge("Push", FieldArt.Push, () => _player.Map.Events?.Aim(Feat.Push));
        _thor = ActiveBadge("Thor", Feats.Icon(Feat.Thor), () => _player.Map.Events?.Aim(Feat.Thor));
        _cry = ActiveBadge("BattleCry", TalentArt.Get("fury"), () => _player.BattleCryAsync().Forget());
        BattleHint.Status(_cry, (tip, icon) =>
        {
            var card = VikingRewardsManager.TalentInfo(HeroPath.Berserker, PathTalent.Attack, _player.Build.AttackRank);
            tip.Describe(card.Name, icon, card.Description, effectText: card.Effect);
        });
        BindStatusHints();
        _talents = new TalentBar(transform, _player);
        Refresh();
    }

    private void BindStatusHints()
    {
        BattleHint.Status(_ammo, (tip, icon) =>
        {
            var build = _player.Build;
            int refill = RunBuild.WaitArrows + (build.Path == HeroPath.Sniper ? build.SupportRank : 0);
            tip.Describe(DataBook.Text("VikingRewardsManager.48", "Колчан"), icon,
                DataBook.Text("PathGuide.43", "Каждый выстрел тратит стрелу."),
                DataBook.Format("BattleHint.Arrows", $"В колчане — {build.Arrows} из {RunBuild.Capacity}"),
                DataBook.Format("VikingRewardsManager.49", $"Стрел за «Ждать» — {refill}"));
        });
        BattleHint.Status(_stance, (tip, icon) =>
        {
            var build = _player.Build;
            bool aim = build.IsAiming;
            tip.Describe(aim ? DataBook.Text("PathGuide.28", "Прицел") : DataBook.Text("PathGuide.35", "Стрелы на ходу"),
                icon, TalentText.Emphasize(aim
                    ? DataBook.Format("PathGuide.30", $"Следующий выстрел станет сильнее на {RunBuild.AimDamage}.")
                    : DataBook.Format("PathGuide.36", $"Каждые {RunBuild.ScoutSteps} шага в бою дают стрелу.")),
                aim ? DataBook.Format("BattleHint.Shots", $"Усиленных выстрелов — {build.AimedShots}")
                    : DataBook.Format("BattleHint.Steps", $"Шагов до стрелы — {RunBuild.ScoutSteps - build.Steps}"));
        });
        BattleHint.Status(_strike, (tip, icon) => tip.Describe(DataBook.Text("VikingRewardsManager.81", "Натиск"),
            icon, TalentText.Emphasize(DataBook.Format("VikingRewardsManager.83",
                $"Первое убийство врага восстановит тебе {RunBuild.StrikeHeal} ед. здоровья.")),
            effectText: DataBook.Format("VikingRewardsManager.82", $"+{RunBuild.StrikeDamage} к первой атаке")));
        BattleHint.Status(_protected, (tip, icon) => tip.Describe(Expedition.Item("immunity").Name, icon,
            DataBook.Text("BattleHint.Safe", "Герой не получает урона."),
            Turns(_player.Build.ProtectedTurns), mark: "status_cycle"));
        BattleHint.Status(_empowered, (tip, icon) => tip.Describe(DataBook.Text("Damage.Potion", "Зелье силы"), icon,
            TalentText.Emphasize(DataBook.Format("BattleHint.Power",
                $"Оружие наносит на {_player.Build.ExtraDamage} урона больше.")),
            Turns(_player.Build.EmpoweredTurns), mark: "status_cycle"));
        BattleHint.Status(_dash, (tip, icon) => tip.Describe(DataBook.Text("VikingRewardsManager.78", "Рывок"), icon,
            DataBook.Text("VikingRewardsManager.80", "Нажми «Рывок» слева, когда захочешь пройти дважды."),
            _player.Build.DashReady ? DataBook.Text("Talents.Ready", "Усиление готово") : null,
            DataBook.Text("VikingRewardsManager.79", "Два шага подряд"), mark: "status_ready"));
        BattleHint.Status(_push, (tip, icon) => tip.Talent(TalentLesson.ForFeat(_player.Build.Skills, Feat.Push)));
        BattleHint.Status(_thor, (tip, icon) => tip.Talent(TalentLesson.ForFeat(_player.Build.Skills, Feat.Thor)));

        static string Turns(int count) => DataBook.Format("BattleHint.Turns", $"Осталось ходов — {count}");
    }

    private TMP_Text ActiveBadge(string id, Sprite icon, UnityEngine.Events.UnityAction click)
    {
        var label = Badge(id, icon);
        var back = label.transform.parent.GetComponent<Image>();
        back.raycastTarget = true;
        var button = back.gameObject.AddComponent<Button>();
        button.targetGraphic = back;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(click);
        SagaFocus.Create(back.transform).rectTransform.sizeDelta = new Vector2(-14, -15);
        return label;
    }

    private TMP_Text Badge(string id, Sprite icon)
    {
        int style = id switch
        {
            "Armor" or "Shield" => 6,
            "Power" or "OpeningStrike" or "Empowered" => 5,
            "Quiver" or "Dash" or "Push" or "Thor" or "BattleCry" => 7,
            "Invulnerable" => 6,
            _ => 4
        };
        var badge = SagaHud.Image(transform, id, SagaArt.Plate(style));
        var art = SagaHud.Image(badge.transform, "Icon", icon);
        art.preserveAspect = true;
        art.useSpriteMesh = id == "Armor";
        SagaHud.Place(art.transform, .5f, .5f, 87, 87, -103);
        var label = SagaHud.Text(badge.transform, "", 37);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Midline;
        label.color = id switch
        {
            "Power" => new Color32(255, 186, 128, 255),
            "Shield" => new Color32(170, 223, 255, 255),
            _ => Color.white
        };
        label.enableAutoSizing = true;
        label.fontSizeMin = 27;
        label.fontSizeMax = 37;
        SagaHud.Place(label.transform, .5f, .5f, 171, 75, 38);
        return label;
    }

    private void OnDestroy()
    {
        if (_progress)
        {
            _progress.ProgressChanged -= OnProgressChanged;
        }
    }

    private bool CanUseQuests => _player && _player.CanAction && !_player.IsBusy &&
        !_progress.IsRevealing && Time.timeScale > 0 && !_player.Map.Presenter.ReadingStory;

    private void ToggleQuests()
    {
        if (!CanUseQuests) return;
        var journey = BootStrap.GameInfoManager.Pack.Journey;
        journey.QuestsCollapsed = !journey.QuestsCollapsed;
        BootStrap.MusicManager.PlaySound("Button");
        RefreshQuests();
        RunCheckpoint.DeferSave();
    }

    private void RefreshQuests()
    {
        var goals = _progress.GetRecommended(_player, _floor);
        bool show = _floor >= 2 && goals.Count > 0;
        _panel.gameObject.SetActive(show);
        if (!show) return;

        bool folded = BootStrap.GameInfoManager.Pack.Journey.QuestsCollapsed;
        float height = folded ? 112 : 136 + goals.Count * 216;
        // Shrink the actual input target as well, so the exposed cells remain playable.
        SagaHud.Place(_panel.transform, 1, 1, 335, height, -186.5f, -145 - height / 2);
        _rail.gameObject.SetActive(!folded);
        _arrows.rectTransform.localRotation = Quaternion.Euler(0, 0, folded ? -90 : 0);
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].Show(!folded && i < goals.Count ? goals[i] : default, _floor);
        }
    }

    private void OnProgressChanged()
    {
        // Several counters can advance during one hit.
        _refresh = true;
    }

    private void LateUpdate()
    {
        if (_player && _game && (_refresh || _floor != _game.Floor || _path != _player.Build.Path))
        {
            Refresh();
        }
    }

    public void Refresh()
    {
        if (!_player || !_game)
        {
            return;
        }
        var build = _player.Build;
        if (_refresh || _floor != _game.Floor || _path != build.Path)
        {
            _refresh = false;
            _floor = _game.Floor;
            _path = build.Path;
            RefreshQuests();
        }

        int index = 0;
        void Set(TMP_Text label, string value)
        {
            var badge = label.transform.parent;
            badge.gameObject.SetActive(value != null);
            if (value != null)
            {
                if (label.text != value)
                {
                    label.text = value;
                    if (badge.TryGetComponent<BattleHint>(out var hint)) hint.Refresh();
                }
                _visible[index++] = label;
            }
        }

        void Skill(TMP_Text label, Feat feat, string name)
        {
            bool selected = _player.Map && _player.Map.Events?.Selected == feat;
            int left = build.Skills.Remaining(feat);
            bool ready = left > 0;
            if (feat == Feat.Thor) left = build.Skills.ThorLeft;
            label.color = selected ? new Color32(255, 215, 72, 255) : ready ? Color.white : Color.gray;
            label.fontSizeMin = 22;
            var badge = label.transform.parent;
            badge.GetComponent<Button>().interactable = ready;
            badge.GetComponentInChildren<SagaFocus>(true).enabled = ready;
            string title = left == int.MaxValue ? name : name + " ×" + left;
            Set(label, build.Skills.Rank(feat) == 0 ? null : selected ? DataBook.Text("Field.Cancel", "Отмена") : title);
        }
        Set(_cry, build.CanCry ? DataBook.Text("VikingRewardsManager.24", "Боевой клич") : null);
        Skill(_push, Feat.Push, DataBook.Text("Field.Push", "Толкнуть"));
        Skill(_thor, Feat.Thor, Feats.Name(Feat.Thor));
        Set(_dash, build.Bonus == FloorBonus.FreeStep ? (build.DashReady ? DataBook.Text("QuestPanel.02", "Иди ×2") : DataBook.Text("QuestPanel.03", "Рывок")) : null);
        _dash.color = build.DashReady ? new Color32(94, 255, 195, 255) : SagaMenu.Cream;
        bool guardian = build.Path == HeroPath.Guardian;
        _armor.transform.parent.gameObject.SetActive(guardian);
        if (guardian)
        {
            _charges ??= new GuardianCharges(_armor);
            _charges.Display(build, 86);
        }
        Set(_ammo, _player is PlayerArcher ? $"{build.Arrows}/{RunBuild.Capacity}" : null);
        Set(_power, build.StrikeRunes > 0 ? DataBook.Format("QuestPanel.06", $"Сила ×{build.StrikeRunes}") : null);
        Set(_shield, build.ShieldRunes > 0 ? DataBook.Format("QuestPanel.07", $"Щит ×{build.ShieldRunes}") : null);
        string stance = build.IsAiming ? (build.AimedShots > 1 ? DataBook.Format("QuestPanel.08", $"Прицел ×{build.AimedShots}") : DataBook.Text("QuestPanel.09", "Прицел")) :
            build.Path == HeroPath.Scout ? $"{build.Steps}/{RunBuild.ScoutSteps}" : null;
        if (stance != null)
        {
            var icon = _stance.transform.parent.GetChild(0).GetComponent<Image>();
            SagaSampling.SetIcon(icon, build.IsAiming ? SagaArt.Item(4) : SagaArt.Action(0));
        }
        Set(_stance, stance);
        Set(_strike, build.Bonus == FloorBonus.Strike ? DataBook.Format("QuestPanel.13", $"Атака +{RunBuild.StrikeDamage}") : null);
        Set(_protected, build.ProtectedTurns > 0 ? DataBook.Format("QuestPanel.14", $"Неуязв. ×{build.ProtectedTurns}") : null);
        Set(_empowered, build.EmpoweredTurns > 0 ? DataBook.Format("QuestPanel.15", $"+{build.ExtraDamage} ×{build.EmpoweredTurns} х.") : null);

        float top = guardian ? 446 : 350;
        float available = 798 - top;
        float statusSpace = Mathf.Min(available * .58f, index * 75);
        float reserved = _talents.Refresh(available - statusSpace, top);
        float stride = Mathf.Min(106, (available - reserved) / Mathf.Max(index, 1));
        // The corners and gold bevel occupy a fixed inset. Keep a gap around the
        // rune or potion even when a shelf of talents shortens every row.
        float size = Mathf.Min(72, stride * .68f);
        const float innerHalfWidth = 120;
        const float gap = 8;
        float labelWidth = 2 * innerHalfWidth - size - gap;
        for (int i = 0; i < index; i++)
        {
            var badge = _visible[i].transform.parent;
            SagaHud.Place(badge, 0, 1, 309, stride - 4, 171, -top - reserved - (i + .5f) * stride);
            badge.GetComponent<Image>().pixelsPerUnitMultiplier = Mathf.Max(1, 86 / stride);
            SagaHud.Place(badge.GetChild(0), .5f, .5f, size, size, -innerHalfWidth + size / 2);
            _visible[i].fontSizeMin = Mathf.Min(_visible[i] == _push || _visible[i] == _thor || _visible[i] == _cry ? 22 : 27, stride * .52f);
            SagaHud.Place(_visible[i].transform, .5f, .5f, labelWidth, stride - 6, (size + gap) / 2);
        }
    }

    private sealed class GoalRow
    {
        private readonly RectTransform _root;
        private readonly TMP_Text _title;
        private readonly TMP_Text _count;
        private readonly TMP_Text _prize;
        private readonly Image _icon;
        private readonly Image _fill;
        private readonly Image _token;
        private readonly Image _lock;
        private readonly Image _extraScroll;
        private readonly TMP_Text _extraQuest;
        private string _previous;
        private int _amount;

        public GoalRow(Transform parent, int index)
        {
            string tone = index switch { 0 => "jade", 1 => "azure", _ => "ember" };
            _root = HubUi.Box(parent, "Task" + (index + 1), 167.5f, 222.5f + index * 216, 302, 203);
            ForgeHud.Layer(_root, "quest/card-shadow");
            ForgeHud.Layer(_root, "quest/card-face");
            ForgeHud.Layer(_root, "quest/card-" + tone);
            ForgeHud.Part(_root, "quest/corner", 28, 28);
            ForgeHud.Part(_root, "quest/corner", 274, 28).transform.localScale = new Vector3(-1, 1, 1);
            ForgeHud.Part(_root, "quest/slot-" + tone, 57, 56);
            _icon = SagaHud.Image(_root, "Emblem", null);
            _icon.preserveAspect = true;
            SagaHud.Place(_icon.transform, 0, 1, 76, 76, 57, -56);

            _title = ForgeHud.Label(_root, "", 196, 55, 182, 94, 27.5f);
            _title.name = "Objective";
            _title.textWrappingMode = TextWrappingModes.Normal;
            _title.lineSpacing = -28;
            _count = ForgeHud.Label(_root, "", 63, 122, 92, 48, 32);
            _count.name = "Count";
            _count.color = index switch
            {
                1 => new Color32(123, 203, 255, 255),
                2 => new Color32(255, 141, 100, 255),
                _ => new Color32(89, 226, 185, 255)
            };
            ForgeHud.Part(_root, "quest/track", 199.5f, 122, 159, 22);
            var clip = HubUi.Box(_root, "Track", 124, 122, 151, 12);
            clip.pivot = new Vector2(0, .5f);
            clip.gameObject.AddComponent<RectMask2D>();
            _fill = ForgeHud.Part(clip, "quest/fill-" + tone, 75.5f, 6, 151, 12);
            _fill.name = "Progress";
            ForgeHud.Part(_root, "quest/reward", 151, 167, 256, 40);
            _lock = ForgeHud.Part(_root, "quest/lock", 62, 166, 25.5f, 30);
            _lock.name = "Locked";
            _extraScroll = ForgeHud.Part(_root, "buttons/scroll", 53, 166, 33, 30);
            _extraQuest = ForgeHud.Label(_root, TaskDetails.QuestLabel, 102, 166, 63, 38, 22);
            _extraQuest.name = "NextQuest";
            _extraQuest.color = new Color32(255, 206, 87, 255);
            _token = SagaHud.Image(_root, "Unlock", null);
            _token.preserveAspect = true;
            SagaHud.Place(_token.transform, 0, 1, 36, 40, 100, -166);
            _prize = ForgeHud.Label(_root, "", 187, 166, 122, 38, 24);
            _prize.name = "Prize";
            _prize.color = new Color32(255, 206, 87, 255);
        }

        public void Show(AchievementGoal goal, int floor)
        {
            _root.gameObject.SetActive(goal.Id != null);
            if (goal.Id == null)
            {
                _previous = null;
                return;
            }

            var (current, total) = AchievementGoal.Count(goal.Id, goal.Current, goal.Target, floor);
            _title.text = AchievementGoal.QuestTitle(goal.Id, goal.Title);
            SagaSampling.SetIcon(_icon, goal.Id switch
            {
                "GuardianBlock" => SagaArt.Symbol(5),
                "Stage4" or "ThrowerHit" => SagaArt.Symbol(2),
                "DoubleStrike" or "BerserkerAxe" or "FirstBlood" => ForgeHud.Get("quest/axe"),
                "GuardianTalent" or "BerserkerTalent" or "ThrowerTalent" or "ScoutTalent" or "SniperTalent"
                    => ForgeHud.Get("buttons/scroll"),
                "ThrowerReturn" => SagaArt.Symbol(3),
                _ => AchievementUIItem.Emblem(goal.Id)
            });
            _icon.useSpriteMesh = goal.Id == "GuardianShield";
            bool mixed = goal.Task.OpensQuest && goal.Task.unlockPages?.Length > 0;
            _lock.enabled = !mixed && !goal.Task.OpensQuest && goal.Task.GoldReward == 0;
            _extraScroll.enabled = mixed;
            _extraQuest.enabled = mixed;
            bool single = !mixed && !_lock.enabled;
            SagaHud.Place(_token.transform, 0, 1, 36, 40, mixed ? 163 : single ? 79 : 100, -166);
            SagaHud.Place(_prize.transform, 0, 1, mixed ? 88 : single ? 148 : 122, 38,
                mixed ? 227 : single ? 175 : 187, -166);
            var (description, token) = Prize(goal.Task);
            _prize.text = description;
            SagaSampling.SetIcon(_token, token);

            _count.text = $"{current}/{total}";
            float progress = total > 0 ? Mathf.Clamp01((float)current / total) : 0;
            _fill.gameObject.SetActive(progress > 0);
            ((RectTransform)_fill.transform.parent).sizeDelta = new Vector2(151 * progress, 12);
            if (_previous == goal.Id && current > _amount)
            {
                _icon.transform.DOKill();
                _icon.transform.localScale = Vector3.one;
                _icon.transform.DOPunchScale(Vector3.one * .21f, .36f, 1).SetLink(_root.gameObject);
            }
            _previous = goal.Id;
            _amount = current;
        }

        private static (string label, Sprite icon) Prize(AchievementData task)
        {
            if (task.GoldReward > 0)
            {
                return (TaskDetails.GoldLabel(task.GoldReward), HubArt.Coin);
            }
            if (task.OpensQuest && !(task.unlockPages?.Length > 0))
            {
                return (TaskDetails.QuestLabel, TaskDetails.Scroll);
            }
            return task.id switch
            {
                "BreakCrate" => (DataBook.Text("QuestPanel.24", "Руны"), HubArt.Rune(1)),
                "FirstLoot" => (DataBook.Text("QuestPanel.25", "Скалы"), SagaArt.Landscape(3)),
                "FirstBlood" => (DataBook.Text("QuestPanel.26", "Ожидание"), SagaArt.Symbol(3)),
                "ArcherKnife" => (DataBook.Text("QuestPanel.27", "Нож"), SagaArt.Symbol(6)),
                "Stage4" => (DataBook.Text("QuestPanel.29", "Бросок"), SagaArt.Symbol(2)),
                "RewardScroll" => (DataBook.Text("QuestPanel.30", "Выбор пути"), SagaArt.Item(7)),
                "Stage5" or "Stage10" => (DataBook.Text("QuestPanel.31", "+1 Викингу"), SagaArt.Item(8)),
                "Stage15" => (DataBook.Text("QuestPanel.32", "Ущелья"), SagaArt.Item(1)),
                "Stage20" => (DataBook.Text("QuestPanel.33", "Новый враг"), SagaArt.Item(7)),
                _ when task.unlockPages?.Length > 0 => (task.unlockPages[0].title, task.unlockPages[0].Icon ?? SagaArt.Item(7)),
                _ => (task.GoalTitle, AchievementUIItem.Emblem(task.id))
            };
        }
    }
}
