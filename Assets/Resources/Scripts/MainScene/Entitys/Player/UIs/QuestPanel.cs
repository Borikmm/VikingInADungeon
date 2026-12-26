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
    private readonly TMP_Text[] _visible = new TMP_Text[12];
    private int _floor;
    private HeroPath _path;
    private bool _refresh = true;

    public void Init(Player player)
    {
        _player = player;
        _game = FindAnyObjectByType<MSManager>();
        _progress = AchievementsManager.Instance;
        _progress.ProgressChanged += OnProgressChanged;
        _panel = SagaHud.Image(transform, "Goals", SagaArt.TaskPanel);
        var tab = SagaHud.Image(_panel.transform, "TaskHeader", SagaArt.Plate(0));
        SagaHud.Place(tab.transform, .5f, 1, 299, 82, 0, -58);
        var title = SagaHud.Text(tab.transform, DataBook.Text("QuestPanel.01", "Квесты") + "  ›", 38);
        title.color = SagaMenu.Cream;
        title.font = SagaHud.Readable;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Midline;
        SagaHud.Place(title.transform, .5f, .5f, 214, 64);
        _panel.raycastTarget = true;
        var inspect = _panel.gameObject.AddComponent<Button>();
        inspect.targetGraphic = tab;
        inspect.navigation = new Navigation { mode = Navigation.Mode.None };
        inspect.onClick.AddListener(() =>
        {
            if (!_player || !_player.CanAction || _player.IsBusy || _progress.IsRevealing)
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
        _panel.gameObject.AddComponent<TaskHover>().Target = tab.rectTransform;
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
        BattleHint.Rune(_power.transform.parent.GetComponent<Image>(), true);
        BattleHint.Rune(_shield.transform.parent.GetComponent<Image>(), false);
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
        _push = ActiveBadge(Feat.Push, FieldArt.Push);
        _talents = new TalentBar(transform, _player);
        Refresh();
    }

    private TMP_Text ActiveBadge(Feat feat, Sprite icon)
    {
        var label = Badge(feat.ToString(), icon);
        var back = label.transform.parent.GetComponent<Image>();
        back.raycastTarget = true;
        var button = back.gameObject.AddComponent<Button>();
        button.targetGraphic = back;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => _player.Map.Events?.Aim(feat));
        SagaFocus.Create(back.transform).rectTransform.sizeDelta = new Vector2(-14, -15);
        return label;
    }

    private TMP_Text Badge(string id, Sprite icon)
    {
        int style = id switch
        {
            "Armor" or "Shield" => 6,
            "Power" or "OpeningStrike" or "Empowered" => 5,
            "Quiver" or "Dash" or "Push" => 7,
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
            var goals = _progress.GetRecommended(_player, _floor);
            _panel.gameObject.SetActive(_floor >= 2 && goals.Count > 0);
            SagaHud.Place(_panel.transform, 1, .5f, 335, 140 + goals.Count * 217, -187);
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].Show(i < goals.Count ? goals[i] : default, _floor);
            }
        }

        int index = 0;
        void Set(TMP_Text label, string value)
        {
            var badge = label.transform.parent;
            badge.gameObject.SetActive(value != null);
            if (value != null)
            {
                label.text = value;
                _visible[index++] = label;
            }
        }

        void Skill(TMP_Text label, Feat feat, string name)
        {
            bool selected = _player.Map && _player.Map.Events?.Selected == feat;
            int left = build.Skills.Remaining(feat);
            bool ready = left > 0;
            label.color = selected ? new Color32(255, 215, 72, 255) : ready ? Color.white : Color.gray;
            label.fontSizeMin = 22;
            var badge = label.transform.parent;
            badge.GetComponent<Button>().interactable = ready;
            badge.GetComponentInChildren<SagaFocus>(true).enabled = ready;
            string title = left == int.MaxValue ? name : name + " ×" + left;
            Set(label, build.Skills.Rank(feat) == 0 ? null : selected ? DataBook.Text("Field.Cancel", "Отмена") : title);
        }
        Skill(_push, Feat.Push, DataBook.Text("Field.Push", "Толкнуть"));
        Set(_dash, build.Bonus == FloorBonus.FreeStep ? (build.DashReady ? DataBook.Text("QuestPanel.02", "Иди ×2") : DataBook.Text("QuestPanel.03", "Рывок")) : null);
        _dash.color = build.DashReady ? new Color32(94, 255, 195, 255) : SagaMenu.Cream;
        bool guardian = build.Path == HeroPath.Guardian;
        _armor.transform.parent.gameObject.SetActive(guardian);
        if (guardian)
        {
            _charges ??= new GuardianCharges(_armor);
            _charges.Display(build.MaxArmor, build.ArmorPoints, 86);
        }
        Set(_ammo, _player is PlayerArcher ? $"{build.Arrows}/{RunBuild.Capacity}" : null);
        Set(_power, build.StrikeRunes > 0 ? DataBook.Format("QuestPanel.06", $"Сила ×{build.StrikeRunes}") : null);
        Set(_shield, build.ShieldRunes > 0 ? DataBook.Format("QuestPanel.07", $"Щит ×{build.ShieldRunes}") : null);
        string stance = build.IsAiming ? (build.AimedShots > 1 ? DataBook.Format("QuestPanel.08", $"Прицел ×{build.AimedShots}") : DataBook.Text("QuestPanel.09", "Прицел")) :
            build.Path == HeroPath.Scout ? $"{build.Steps}/{RunBuild.ScoutSteps}" : null;
        if (stance != null)
        {
            _stance.transform.parent.GetChild(0).GetComponent<Image>().sprite = build.IsAiming ? SagaArt.Item(4) : SagaArt.Action(0);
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
            _visible[i].fontSizeMin = Mathf.Min(_visible[i] == _push ? 22 : 27, stride * .52f);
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
        private string _previous;
        private int _amount;

        public GoalRow(Transform parent, int index)
        {
            _root = SagaHud.Image(parent, "Task" + (index + 1), SagaArt.TaskBanner(index)).rectTransform;
            SagaHud.Place(_root, .5f, 1, 310, 207, 0, -226 - index * 217);
            _icon = SagaHud.Image(_root, "Emblem", null);
            _icon.preserveAspect = true;
            SagaHud.Place(_icon.transform, .5f, .5f, 95, 92, -85, 48);

            _count = Text("Count", 35, 108, 47, -82, -21);
            _count.color = SagaMenu.Cream;
            var track = SagaHud.Image(_root, "Track", null);
            track.color = new Color32(2, 15, 17, 230);
            SagaHud.Place(track.transform, .5f, .5f, 125, 16, 60, -21);
            _fill = SagaHud.Image(track.transform, "Progress", null);
            _fill.color = index switch
            {
                1 => new Color32(102, 204, 255, 255),
                2 => new Color32(255, 151, 96, 255),
                _ => new Color32(96, 238, 191, 255)
            };

            _title = Text("Objective", 30, 170, 95, 48, 49);
            _title.textWrappingMode = TextWrappingModes.Normal;
            _title.lineSpacing = -9;
            var padlock = SagaHud.Image(_root, "Locked", SagaArt.Insignia(2));
            SagaHud.Place(padlock.transform, .5f, .5f, 24, 24, -107, -60);
            _token = SagaHud.Image(_root, "Unlock", null);
            _token.preserveAspect = true;
            SagaHud.Place(_token.transform, .5f, .5f, 35, 34, -74, -60);
            _prize = Text("Prize", 24, 166, 36, 32, -60);
            _prize.color = SagaMenu.Gold;
        }

        private TMP_Text Text(string name, int size, int width, int height, int x, int y)
        {
            var label = SagaHud.Text(_root, "", size);
            label.name = name;
            label.font = SagaHud.Readable;
            label.fontStyle = FontStyles.Bold;
            label.fontSizeMin = 21;
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Midline;
            label.color = Color.white;
            SagaHud.Place(label.transform, .5f, .5f, width, height, x, y);
            return label;
        }

        public void Show(AchievementGoal goal, int floor)
        {
            _root.gameObject.SetActive(goal.Id != null);
            if (goal.Id == null)
            {
                _previous = null;
                return;
            }

            var (current, total) = goal.Id switch
            {
                "Stage4" => (floor - 1, 3),
                "RewardScroll" => (floor - 1, 4),
                "Stage5" => (floor, 5),
                "Stage10" => (floor, 10),
                "Stage15" => (floor, 15),
                "Stage20" => (floor, 20),
                _ => (goal.Current, goal.Target)
            };
            _title.text = goal.Id switch
            {
                "Stage4" => DataBook.Text("QuestPanel.16", "Пройди 3 этажа"),
                "BreakCrate" => DataBook.Text("QuestPanel.17", "Разбей ящик"),
                "GuardianBlock" => DataBook.Text("QuestPanel.18", "Отбей 4 удара"),
                "ThrowerReturn" => DataBook.Text("QuestPanel.19", "Верни топор через «Ждать» 5 раз"),
                "ThrowerHit" => DataBook.Text("QuestPanel.20", "Попади 10 раз издали"),
                "ScoutShot" => DataBook.Text("QuestPanel.21", "8 выстрелов после шага"),
                "SniperAim" => DataBook.Text("QuestPanel.22", "6 выстрелов с прицелом"),
                "GuardianShield" => DataBook.Text("QuestPanel.23", "Подбери щит 2 раза"),
                _ => goal.Title
            };
            _icon.sprite = goal.Id switch
            {
                "GuardianBlock" => SagaArt.Symbol(5),
                "Stage4" or "ThrowerHit" => SagaArt.Symbol(2),
                "DoubleStrike" or "BerserkerAxe" => SagaArt.Symbol(1),
                "ThrowerReturn" => SagaArt.Symbol(3),
                _ => AchievementUIItem.Emblem(goal.Id)
            };
            _icon.useSpriteMesh = goal.Id == "GuardianShield";
            (_prize.text, _token.sprite) = goal.Id switch
            {
                "BreakCrate" => (DataBook.Text("QuestPanel.24", "Руны"), HubArt.Rune(1)),
                "FirstLoot" => (DataBook.Text("QuestPanel.25", "Скалы"), SagaArt.Landscape(3)),
                "FirstBlood" => (DataBook.Text("QuestPanel.26", "Ожидание"), SagaArt.Symbol(3)),
                "ArcherKnife" => (DataBook.Text("QuestPanel.27", "Нож"), SagaArt.Symbol(6)),
                "Kill10Range" => (DataBook.Text("QuestPanel.28", "Медаль"), SagaArt.Insignia(1)),
                "Stage4" => (DataBook.Text("QuestPanel.29", "Бросок"), SagaArt.Symbol(2)),
                "RewardScroll" => (DataBook.Text("QuestPanel.30", "Выбор пути"), SagaArt.Item(7)),
                "Stage5" or "Stage10" => (DataBook.Text("QuestPanel.31", "+1 Викингу"), SagaArt.Item(8)),
                "Stage15" => (DataBook.Text("QuestPanel.32", "Ущелья"), SagaArt.Item(1)),
                "Stage20" => (DataBook.Text("QuestPanel.33", "Новый враг"), SagaArt.Item(7)),
                _ => (DataBook.Text("QuestPanel.34", "Медаль"), SagaArt.Insignia(1))
            };

            _count.text = $"{current}/{total}";
            SagaMenu.Place(_fill.transform, 0, 0, Mathf.Clamp01((float)current / total), 1);
            if (_previous == goal.Id && current > _amount)
            {
                _icon.transform.DOKill();
                _icon.transform.localScale = Vector3.one;
                _icon.transform.DOPunchScale(Vector3.one * .21f, .36f, 1).SetLink(_root.gameObject);
            }
            _previous = goal.Id;
            _amount = current;
        }
    }
}
