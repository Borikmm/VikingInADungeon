using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Continues the introduction on the real board. Only one tip owns input at a time.
public sealed class RunGuidance : MonoBehaviour
{
    private Map _map;
    private Player _player;
    private Transform _canvas;
    private RectTransform _page;
    private TMP_Text _className;
    private Image _pathFace;
    private TMP_Text _rewardHeading;
    private RectTransform _lessonCards;
    private Vector3 _cardScale;
    private EventSystem _events;
    private bool _navigation;
    private readonly Queue<EnemyType> _encounters = new();
    public bool HasPendingEncounter => _encounters.Count > 0;
    private bool _firstWarrior;
    private bool _watchExit;
    private bool _closing;
    private bool _onBoard;
    private bool _pendingPath;
    private bool _pendingRange;
    private bool _armorExplained;
    private string _key;
    private Image _trial;
    private bool _deepPending;

    private static GameInfoManager Profile => BootStrap.GameInfoManager;
    private string ClassKey => PathGuide.Key(_player.Build.Path, _player is PlayerArcher);

    public void Init(Map map, Player player, Image portrait)
    {
        _map = map;
        _player = player;
        _armorExplained = Profile.HasRead("Armor");
        _canvas = portrait.canvas.transform;
        portrait.raycastTarget = true;
        var face = portrait.gameObject.AddComponent<Button>();
        face.targetGraphic = portrait;
        face.onClick.AddListener(OpenClass);

        var name = ForgeHud.Button(_canvas, "ClassName", "frame/enamel", OpenClass);
        PlaceClassName(name.transform);
        _pathFace = (Image)name.targetGraphic;
        ForgeHud.Part(name.transform, "path/helmet", 40, 35, 45, 45);
        _className = ForgeHud.Label(name.transform, "", 137, 35, 140, 58, 32);
        AddTreeButton(_canvas, OpenTree);
        var help = ForgeHud.Button(_canvas, "Help", "frame/enamel", OpenLessons);
        SagaHud.Place(help.transform, 1, 1, 108, 94, -324, -57);
        ForgeHud.Part(help.transform, "buttons/question", 54, 45, 59.52f, 81.84f);
        ForgeHud.Part(help.transform, "frame/spark", 18, 16, 14.52f, 17.16f);
        _trial = SagaHud.Image(_canvas, "TrialBadge", null);
        SagaHud.Place(_trial.transform, .5f, 1, 53, 53, -83, -59);
        _trial.gameObject.SetActive(false);
        HubUi.Bind(_trial.rectTransform, () =>
        {
            if (!CanReadTalent || _map.Deep == null) return;
            Begin("Lessons", true);
            DeepGuide.Trial(_page, _map.Deep.State.Trial, Close);
        });
        RefreshClass();
        if (Campaign.InProgress && Profile.HasRead("Arrival")) return;
        ShowArrival();
    }

    internal void ShowArrival()
    {
        Begin("Arrival", true);
        LessonBook.Arrival(_page, Close);
    }

    internal static void PlaceClassName(Transform label)
    {
        SagaHud.Place(label, 0, 1, 228, 70, 129, -185);
    }

    internal static Button AddTreeButton(Transform parent, UnityEngine.Events.UnityAction click, bool inspection = false)
    {
        // The transparent inspection layer also intercepts presses on the two buttons underneath.
        var target = SagaHud.Image(parent, inspection ? "InspectTree" : "OpenTree", null);
        // Прозрачный прямоугольник с нулевой альфой Unity может исключить из проверки нажатий.
        target.color = new Color(0, 0, 0, .01f);
        target.raycastTarget = true;
        SagaHud.Place(target.transform, 0, 1, 80, 80, 287, -185);
        var button = target.gameObject.AddComponent<Button>();
        button.onClick.AddListener(click);
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.targetGraphic = target;
        if (!inspection)
        {
            ForgeHud.Part(target.transform, "path/tree-shadow", 40, 40);
            ForgeHud.Part(target.transform, "path/tree-rim", 40, 40);
            button.targetGraphic = ForgeHud.Part(target.transform, "path/tree-face", 40, 40);
            ForgeHud.Part(target.transform, "path/tree-rune", 40, 40);
            ForgeHud.Part(target.transform, "path/gem-blue", 21, 33);
            ForgeHud.Part(target.transform, "path/gem-green", 59, 33);
            ForgeHud.Part(target.transform, "path/gem-red", 40, 21);
        }
        return button;
    }

    private void OpenTree()
    {
        if (!CanOpen || _map.Presenter.ReadingStory || Time.timeScale <= 0)
        {
            return;
        }

        BootStrap.MusicManager.PlaySound("Button");
        Begin("TalentTree", true);
        TreeView.Show(_page, _player, Close);
    }

    internal bool CanReadTalent => CanOpen && !_map.Presenter.ReadingStory && Time.timeScale > 0;

    internal void OpenTalent(TalentLesson lesson)
    {
        if (!CanReadTalent)
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Button");
        Begin("Talent", true);
        lesson.Show(_page, Close);
    }

    private void OpenLessons()
    {
        if (!CanOpen || _map.Presenter.ReadingStory)
        {
            return;
        }
        Begin("Lessons", true);
        LessonBook.Show(_page, _player, Close);
    }

    public async UniTask TeachThrowAsync()
    {
        if (Profile.HasRead("AxeThrow"))
        {
            return;
        }
        // Floor entry owns the input lock until both the discovery and lesson close.
        Begin("AxeThrow", false);
        LessonCard.Show(_page, new[] { TacticsLesson.Throw }, Close);
        await UniTask.WaitUntil(() => !_page, cancellationToken: destroyCancellationToken);
    }

    private void TeachRange()
    {
        Begin("Danger", true);
        LessonCard.Show(_page, new[] { TacticsLesson.Danger }, Close);
    }

    private static bool NeedsLesson(string key)
    {
        return !Profile.HasRead("SkipBasics") && !Profile.HasRead(key);
    }

    private bool CanOpen => !_page && _player && _player.CanAction && !_player.IsBusy &&
        _player.XP > 0 && !AchievementsManager.Instance.IsRevealing;

    public void RefreshClass()
    {
        _className.text = PathGuide.Title(_player);
        _pathFace.sprite = ForgeHud.Get(_player.Build.Path switch
        {
            HeroPath.Berserker => "path/berserker",
            HeroPath.Guardian => "path/guardian",
            HeroPath.Thrower => "path/thrower",
            _ => "frame/enamel"
        });
    }

    public void EnteredFloor(int floor)
    {
        RefreshClass();
        _player.RefreshStatus();
        var trial = _map.Deep?.State.Trial ?? DeepTrial.None;
        _trial.gameObject.SetActive(trial != DeepTrial.None);
        if (trial != DeepTrial.None) _trial.sprite = DeepRules.Icon(trial);
        _deepPending = floor > Campaign.Last && Campaign.LegendsOpen;
#if UNITY_EDITOR || VIKING_PLAYTEST
        bool direct = DeveloperMode.TakeDirectStart();
#else
        bool direct = false;
#endif
        _pendingRange = false;
        foreach (var actor in _map.entitiesOnMap)
        {
            if (actor is Enemy enemy)
            {
                var type = enemy is DungeonBoss ? EnemyType.Boss : enemy.Type;
                if (type == EnemyType.Boss && floor is 50 or 100)
                {
                    Profile.RecordSpecial(floor == 50 ? "frost" : "fire");
                    continue;
                }
                // An interrupted introduction can leave an almanac record without the range lesson.
                if (!direct && type == EnemyType.archer && NeedsLesson("Danger"))
                {
                    _pendingRange = true;
                }
                if (Profile.HasEncountered(type)) continue;
                Profile.RecordEncounter(type);
                if (direct) continue;
                if (type == EnemyType.warrior && floor == 1)
                {
                    _firstWarrior = true;
                }
                else
                {
                    _encounters.Enqueue(type);
                }
            }
        }
        if (direct)
        {
            _armorExplained = true;
            if (_deepPending) TryEncounter();
            return;
        }
        _watchExit = floor == 1 && NeedsLesson("Exit");
        if (floor == 2 && NeedsLesson("Tasks"))
        {
            var goals = GameObject.Find("Goals");
            if (goals)
            {
                var panel = (RectTransform)goals.transform;
                Explain("Tasks", DataBook.Text("RunGuidance.01", "Твои квесты"), DataBook.Text("RunGuidance.02", "Выполняй их, чтобы открывать награды."),
                    panel, panel.rect.size + new Vector2(8, 16));
                return;
            }
        }
        // The basic Viking already has a playable introduction. His card remains
        // available from the portrait, and opens automatically on explicit selection.
        bool chosenHero = floor == 1 && (_player is PlayerArcher ||
            AchievementsManager.Instance.CheckReward("PlayerArcher"));
        if (_watchExit && !chosenHero && AchievementsManager.Instance.CheckAchievement("Training") &&
            ShowEnemyLesson())
        {
            return;
        }
        _pendingPath = (chosenHero || floor == 5 && _player.Build.Path != HeroPath.None) &&
            !Profile.HasRead(ClassKey);
        TryEncounter();
    }

    private bool TryDeep()
    {
        var skills = _player.Build.Skills;
        var feat = skills.PendingLesson;
        var trial = _map.Deep?.State.Trial ?? DeepTrial.None;
        if (Feats.Unbounded(feat) && skills.Rank(feat) == 1 && !Profile.HasRead("Deep-" + feat))
        {
            Begin("Deep-" + feat, true);
            TalentLesson.ForFeat(skills, feat).Show(_page, Close);
            return true;
        }
        skills.PendingLesson = default;
        _deepPending = false;
        if (trial == DeepTrial.None || Profile.HasRead("Deep-" + trial)) return false;
        Begin("Deep-" + trial, true);
        DeepGuide.Trial(_page, trial, Close);
        return true;
    }

    private void TryEncounter()
    {
        if (!CanOpen || _map.Presenter.ReadingStory)
        {
            return;
        }
        if (_deepPending && TryDeep()) return;
        // A fifth-floor unlock may still own the foreground while a new path waits behind it.
        if (_pendingPath)
        {
            _pendingPath = false;
            OpenClass();
            return;
        }
        if (!HasPendingEncounter)
        {
            if (_pendingRange)
            {
                _pendingRange = false;
                TeachRange();
                return;
            }
            TryTeachArmor();
            return;
        }
        var type = _encounters.Dequeue();
        Begin("Encounter-" + type, true);
        EncounterGuide.Show(_page, type, _player, Close);
    }

    private void TryTeachArmor()
    {
        if (_armorExplained || !_player || _player.Build.Ward <= 0 || !CanOpen || _map.Presenter.ReadingStory)
        {
            return;
        }
        _armorExplained = true;
        Begin("Armor", true);
        LessonCard.Show(_page, new[] { ArmorLesson.Slide }, Close);
    }

    private bool ShowEnemyLesson()
    {
        if (_map.entitiesOnMap.Count == 0 || _map.entitiesOnMap[0] is not Enemy enemy || enemy.Rank < 1)
        {
            return false;
        }
        bool damage = !NeedsLesson("EnemyHealth");
        if (damage && !NeedsLesson("EnemyDamage"))
        {
            return false;
        }
        Begin(damage ? "EnemyDamage" : "EnemyHealth", true);
        _page.gameObject.AddComponent<TutorSpotlight>().FocusStat(enemy, damage);

        // Place the lesson and its button on the opposite half from the first warrior.
        float y = enemy.transform.position.y < Camera.main.transform.position.y ? .5f : 0;
        // The warrior's two stat pages serve as his introduction, without a third modal.
        bool announce = _firstWarrior && !damage;
        if (announce)
        {
            EncounterGuide.Announce(_page);
        }
        var banner = SagaHud.Image(_page, "Lesson", SagaArt.Frame(1)).rectTransform;
        float top = announce && y > 0 ? .882f : y + .438f;
        SagaMenu.Place(banner, .108f, y + .162f, .892f, top);
        var plate = EnemyStatPlate.Create(banner, enemy.Rank, enemy.XP, enemy.Damage);
        SagaMenu.Place(plate, .135f, .31f, .376f, .69f);
        EnemyStatPlate.Highlight(plate, damage);
        var title = damage ? DataBook.Text("RunGuidance.03", "Меч — сила атаки") : DataBook.Text("RunGuidance.04", "Сердце — здоровье");
        var line = damage ? DataBook.Text("RunGuidance.05", "Столько урона скелет\nнанесёт тебе за один удар.") :
            DataBook.Text("RunGuidance.06", "Нанеси столько урона,\nчтобы победить скелета.");
        SagaMenu.Label(SagaMenu.Place(SagaMenu.Create(banner, "Meaning"), .385f, .54f, .87f, .83f),
            title, 58, SagaMenu.Gold);
        SagaMenu.Label(SagaMenu.Place(SagaMenu.Create(banner, "Hint"), .385f, .138f, .87f, .54f),
            line, 47, SagaMenu.Cream);
        var next = ShowLesson(banner, damage ? DataBook.Text("RunGuidance.07", "Понятно") : DataBook.Text("RunGuidance.08", "Дальше"));
        SagaMenu.Place(next.transform, .384f, y + .035f, .616f, y + .141f);
        return true;
    }

    private void LateUpdate()
    {
        if (_trial && _trial.gameObject.activeSelf && _map.Deep == null) _trial.gameObject.SetActive(false);
        if (_deepPending || _pendingPath || HasPendingEncounter || _pendingRange)
        {
            TryEncounter();
            return;
        }
        // A potion can grant the first blue hearts in the middle of a floor.
        TryTeachArmor();
        if (!_watchExit || !MSManager.MapHollow || !CanOpen)
        {
            return;
        }

        // Wait for the first victory's unlock to finish before highlighting the stair.
        _watchExit = false;
        var (x, y) = _map.Model.StairPosition;
        Explain("Exit", DataBook.Text("RunGuidance.09", "Нажми на лестницу"), DataBook.Text("RunGuidance.10", "Спустишься сразу, даже издалека!"),
            _map.GetCellWithXY(x, y).transform, Vector2.zero);
    }

    internal static string TalentDuration => DataBook.Text("VikingRewardsManager.23", "Таланты действуют до конца вылазки.");

    public void ShowRewards(BaseRewardsManager rewards, int floor)
    {
        if (floor != 1 || !NeedsLesson("Reward"))
        {
            return;
        }
        _rewardHeading = rewards.Heading;
        _rewardHeading.transform.parent.gameObject.SetActive(false);
        _lessonCards = rewards.Cards;
        _cardScale = _lessonCards.localScale;
        // The crest overhangs its card. Leave room inside the tutorial spotlight, then restore the grid.
        _lessonCards.localScale = Vector3.one * Mathf.Min(.85f, _cardScale.x);
        Explain("Reward", DataBook.Text("RunGuidance.11", "За каждый этаж — награда!"), DataBook.Text("RunGuidance.12", "Выбери одну карту."),
            _lessonCards, new Vector2(_lessonCards.rect.width * _lessonCards.localScale.x + 60, 704));
    }

    private void OpenClass()
    {
        if (!CanOpen || _map.Presenter.ReadingStory)
        {
            return;
        }
        Begin(ClassKey, true);
        _page.gameObject.AddComponent<PathGuide>().Show(_player, Close);
    }

    private void Begin(string key, bool onBoard)
    {
        _key = key;
        _onBoard = onBoard;
        _closing = false;
        _page = SagaMenu.Place(SagaMenu.Create(_canvas, "Guide-" + key));
        _map.Presenter.ReadingStory = true;
        if (_onBoard)
        {
            BootStrap.EventBus.Raise(new CanNotAction());
        }
        _events = EventSystem.current;
        if (_events)
        {
            _navigation = _events.sendNavigationEvents;
            _events.sendNavigationEvents = false;
        }
    }

    private void Explain(string key, string title, string line, Transform target, Vector2 size)
    {
        Begin(key, key != "Reward");
        var shade = _page.gameObject.AddComponent<TutorSpotlight>();
        if (target is RectTransform panel)
        {
            shade.FocusPanel(panel, size);
        }
        else
        {
            shade.Focus(target, 78, true);
        }

        bool reward = key == "Reward";
        var caption = SagaHud.Image(_page, "Lesson", reward ? SagaArt.Trim(1) : SagaArt.Frame(1));
        SagaHud.Place(caption.transform, .5f, reward ? 1 : .5f, reward ? 1280 : 1170,
            reward ? 201 : 181, 0, reward ? -104 : -45);
        var heading = SagaHud.Text(caption.transform, title, 53);
        heading.color = reward ? SagaMenu.Cream : SagaMenu.Gold;
        SagaHud.Place(heading.transform, .5f, .5f, 950, 75, 0, 31);
        var prompt = SagaHud.Text(caption.transform, line, 44);
        prompt.font = SagaHud.Readable;
        prompt.fontStyle = FontStyles.Bold;
        prompt.fontSize = 37;
        if (reward)
        {
            heading.fontSize = 45;
            heading.fontSizeMax = 45;
            prompt.fontSize = 33;
            SagaHud.Place(heading.transform, .5f, .5f, 950, 56, 0, 39);
            SagaHud.Place(prompt.transform, .5f, .5f, 930, 42, 0, -3);
            var duration = SagaHud.Text(caption.transform, TalentDuration, 32);
            duration.name = "FirstTalentLesson";
            duration.font = SagaHud.Readable;
            duration.color = SagaMenu.Gold;
            SagaHud.Place(duration.transform, .5f, .5f, 1010, 39, 0, -40);
        }
        else SagaHud.Place(prompt.transform, .5f, .5f, 930, 73, 0, -36);
        var next = ShowLesson(caption.transform, DataBook.Text("RunGuidance.13", "Понятно"));
        SagaHud.Place(next.transform, .5f, reward ? 0 : .5f, 438, 116, 0, reward ? 93 : -226);
    }

    private Button ShowLesson(Transform caption, string label)
    {
        var next = SagaHud.Button(_page, "LessonOK", label, 0, () =>
        {
            if (_closing)
            {
                return;
            }
            _closing = true;
            BootStrap.MusicManager.PlaySound("Button");
            _page.GetComponent<CanvasGroup>().DOFade(0, .14f).OnComplete(Close).SetLink(_page.gameObject);
        });
        var group = _page.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        next.interactable = false;
        caption.localScale = Vector3.one * .78f;
        caption.DOScale(1, .34f).SetEase(Ease.OutBack).SetLink(_page.gameObject);
        group.DOFade(1, .35f).OnComplete(() => next.interactable = true).SetLink(_page.gameObject);
        return next;
    }

    private void Close()
    {
        if (!_page)
        {
            return;
        }
        if (_key != "Lessons" && _key != "TalentTree" && _key != "Talent" && _key != ClassKey)
        {
            Profile.MarkRead(_key);
        }
        _page.gameObject.SetActive(false);
        Destroy(_page.gameObject);
        _page = null;
        if (_rewardHeading)
        {
            if (_lessonCards) _lessonCards.localScale = _cardScale;
            _lessonCards = null;
            _rewardHeading.transform.parent.gameObject.SetActive(true);
            _rewardHeading = null;
        }
        _map.Presenter.ReadingStory = false;
        if (_events)
        {
            _events.sendNavigationEvents = _navigation;
        }
        if (_key == "EnemyHealth" && ShowEnemyLesson())
        {
            return;
        }
        if (_key == "Encounter-archer" && _pendingRange)
        {
            _pendingRange = false;
            TeachRange();
            return;
        }
        if (_onBoard)
        {
            BootStrap.EventBus.Raise(new CanAction());
            if (_key == "Arrival")
            {
                EnteredFloor(Campaign.CurrentFloor);
                return;
            }
            TryEncounter();
        }
    }
}
