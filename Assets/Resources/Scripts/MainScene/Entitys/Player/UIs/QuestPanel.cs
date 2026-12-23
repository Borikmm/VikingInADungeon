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
    private TMP_Text _ammo;
    private TMP_Text _power;
    private TMP_Text _shield;
    private TMP_Text _stance;
    private TMP_Text _talent;
    private int _floor;
    private HeroPath _path;
    private bool _refresh = true;

    public void Init(Player player)
    {
        _player = player;
        _game = FindAnyObjectByType<MSManager>();
        _progress = AchievementsManager.Instance;
        _progress.ProgressChanged += OnProgressChanged;
        _panel = SagaHud.Image(transform, "Goals", SagaArt.Card(true));
        SagaHud.Place(_panel.transform, 1, .5f, 355, 705, -185, 0);
        var title = SagaHud.Text(_panel.transform, "Задачи", 43);
        title.color = SagaMenu.Gold;
        SagaHud.Place(title.transform, .5f, 1, 200, 74, 0, -102);
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i] = new GoalRow(_panel.transform, i);
        }

        _armor = Badge("Armor", GuardianShield.Icon);
        _ammo = Badge("Quiver", SagaArt.Item(6));
        _power = Badge("Power", SagaArt.Landscape(1));
        _shield = Badge("Shield", SagaArt.Landscape(2));
        _stance = Badge("Stance", SagaArt.Item(5));
        _talent = Badge("Talent", SagaArt.Action(0));
        Refresh();
    }

    private TMP_Text Badge(string id, Sprite icon)
    {
        var badge = SagaHud.Image(transform, id, SagaArt.Frame(1));
        var art = SagaHud.Image(badge.transform, "Icon", icon);
        art.preserveAspect = true;
        art.useSpriteMesh = id == "Armor";
        SagaHud.Place(art.transform, .5f, .5f, 64, 64, -66);
        var label = SagaHud.Text(badge.transform, "", 37);
        label.alignment = TextAlignmentOptions.Midline;
        label.enableAutoSizing = true;
        label.fontSizeMin = 27;
        label.fontSizeMax = 37;
        SagaHud.Place(label.transform, .5f, .5f, 129, 68, 34);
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
            SagaHud.Place(_panel.transform, 1, .5f, 355, 180 + goals.Count * 175, -185);
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].Show(i < goals.Count ? goals[i] : default);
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
                SagaHud.Place(badge, 0, 1, 290, 92, 161, -505 - 93 * index++);
            }
        }

        string block = build.ArmorPoints == 0 ? "Подбери" : $"Блок {build.ArmorPoints}/{build.MaxArmor}";
        Set(_armor, build.Path == HeroPath.Guardian ? block : null);
        if (build.Path == HeroPath.Guardian)
        {
            _armor.color = build.ArmorPoints == 0 ? new Color32(197, 189, 164, 255) : new Color32(110, 233, 255, 255);
            _armor.transform.parent.GetChild(0).GetComponent<Image>().color = build.ArmorPoints > 0
                ? Color.white : new Color(.46f, .46f, .46f);
        }
        Set(_ammo, _player is PlayerArcher ? $"{build.Arrows}/{RunBuild.Capacity}" : null);
        Set(_power, build.StrikeRunes > 0 ? $"Сила ×{build.StrikeRunes}" : null);
        Set(_shield, build.ShieldRunes > 0 ? $"Щит ×{build.ShieldRunes}" : null);
        string stance = build.IsAiming ? (build.AimedShots > 1 ? "Прицел ×2" : "Прицел") :
            build.Path == HeroPath.Scout ? $"{build.Steps}/2" : null;
        if (stance != null)
        {
            _stance.transform.parent.GetChild(0).GetComponent<Image>().sprite = build.IsAiming ? SagaArt.Item(4) : SagaArt.Action(0);
        }
        Set(_stance, stance);
        string talent = build.FreeSteps > 0 ? $"Шаг ×{build.FreeSteps}" :
            build.Guard > 0 ? $"Броня {build.Guard}" : build.Fury > 0 ? $"Ярость +{build.Fury}" : null;
        if (talent != null)
        {
            _talent.transform.parent.GetChild(0).GetComponent<Image>().sprite = build.Guard > 0 ? SagaArt.Item(5) :
                build.Fury > 0 ? SagaArt.Item(3) : SagaArt.Action(0);
        }
        Set(_talent, talent);
    }

    private sealed class GoalRow
    {
        private readonly RectTransform _root;
        private readonly TMP_Text _title;
        private readonly TMP_Text _count;
        private readonly Image _icon;
        private readonly Image _fill;

        public GoalRow(Transform parent, int index)
        {
            _root = SagaMenu.Create(parent, "Task" + (index + 1));
            SagaHud.Place(_root, .5f, 1, 304, 171, 0, -212 - index * 175);
            _icon = SagaHud.Image(_root, "Emblem", null);
            _icon.preserveAspect = true;
            _title = SagaHud.Text(_root, "", 36);
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 29;
            _title.fontSizeMax = 36;
            _title.lineSpacing = -14;
            _title.textWrappingMode = TextWrappingModes.Normal;
            SagaHud.Place(_title.transform, .5f, .5f, 294, 93, 0, -27);
            _count = SagaHud.Text(_root, "", 36);
            _count.color = SagaMenu.Gold;
            _count.alignment = TextAlignmentOptions.Midline;
            SagaHud.Place(_count.transform, .5f, .5f, 112, 62, 42, 48);
            var track = SagaHud.Image(_root, "Track", null);
            track.color = new Color32(168, 130, 73, 193);
            _fill = SagaHud.Image(track.transform, "Progress", null);
            _fill.color = new Color32(93, 234, 183, 255);
        }

        public void Show(AchievementGoal goal)
        {
            _root.gameObject.SetActive(goal.Id != null);
            if (goal.Id == null)
            {
                return;
            }
            _title.text = goal.Title;
            _icon.sprite = AchievementUIItem.Emblem(goal.Id);
            _icon.useSpriteMesh = goal.Id == "GuardianShield";
            bool counter = goal.Target > 1;
            _count.text = counter ? $"{goal.Current}/{goal.Target}" : "";
            SagaHud.Place(_icon.transform, .5f, .5f, 69, 70, counter ? -55 : 0, 47);
            SagaHud.Place(_fill.transform.parent, .5f, .5f, 225, counter ? 6 : 2, 0, -80);
            SagaMenu.Place(_fill.transform, 0, 0, (float)goal.Current / goal.Target, 1);
        }
    }
}
