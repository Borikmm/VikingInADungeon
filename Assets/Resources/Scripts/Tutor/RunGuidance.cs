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
    private TMP_Text _rewardHeading;
    private EventSystem _events;
    private bool _navigation;
    private bool _watchExit;
    private bool _closing;
    private bool _onBoard;
    private string _key;

    private static GameInfoManager Profile => BootStrap.GameInfoManager;
    private string ClassKey => _player.Build.Path != HeroPath.None
        ? _player.Build.Path.ToString() : _player is PlayerArcher ? "Archer" : "Viking";

    public void Init(Map map, Player player, Image portrait)
    {
        _map = map;
        _player = player;
        _canvas = portrait.canvas.transform;
        portrait.raycastTarget = true;
        var face = portrait.gameObject.AddComponent<Button>();
        face.targetGraphic = portrait;
        face.onClick.AddListener(OpenClass);

        var name = SagaHud.Button(_canvas, "ClassName", "", 0, OpenClass);
        SagaHud.Place(name.transform, 0, 1, 295, 88, 158, -188);
        _className = name.GetComponentInChildren<TMP_Text>();
        _className.fontSize = 39;
        _className.alignment = TextAlignmentOptions.Midline;
        SagaHud.Place(_className.transform, .5f, .5f, 228, 70);
        EnteredFloor(1);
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
    }

    public void EnteredFloor(int floor)
    {
        RefreshClass();
        _watchExit = floor == 1 && NeedsLesson("Exit");
        if (floor == 2 && NeedsLesson("Tasks"))
        {
            _player.RefreshStatus();
            var goals = GameObject.Find("Goals");
            if (goals)
            {
                var panel = (RectTransform)goals.transform;
                Explain("Tasks", "Это твои задачи", "Выполняй их, чтобы открывать новое.",
                    panel, panel.rect.size + new Vector2(8, 16));
            }
        }
        // The basic Viking already has a playable introduction. His card remains
        // available from the portrait, and opens automatically on explicit selection.
        bool chosenHero = floor == 1 && (_player is PlayerArcher ||
            AchievementsManager.Instance.CheckReward("PlayerArcher"));
        if ((chosenHero || floor == 4 && _player.Build.Path != HeroPath.None) && !Profile.HasRead(ClassKey))
        {
            OpenClass();
        }
    }

    private void LateUpdate()
    {
        if (!_watchExit || !MSManager.MapHollow || !CanOpen)
        {
            return;
        }

        // Wait for the first victory's unlock to finish before highlighting the stair.
        _watchExit = false;
        var (x, y) = _map.Model.StairPosition;
        Explain("Exit", "Это лестница", "Нажми на неё, чтобы спуститься ниже.",
            _map.GetCellWithXY(x, y).transform, Vector2.zero);
    }

    public void ShowRewards(BaseRewardsManager rewards, int floor)
    {
        if (floor != 1 || !NeedsLesson("Reward"))
        {
            return;
        }
        _rewardHeading = rewards.Heading;
        _rewardHeading.enabled = false;
        Explain("Reward", "За каждый этаж — награда!", "Выбери одну из трёх карт.",
            rewards.Cards, new Vector2(1470, 636));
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

        var caption = SagaHud.Image(_page, "Lesson", SagaArt.Frame(1));
        bool reward = key == "Reward";
        SagaHud.Place(caption.transform, .5f, reward ? 1 : .5f, 1170, 181, 0, reward ? -109 : -45);
        var heading = SagaHud.Text(caption.transform, title, 53);
        heading.color = SagaMenu.Gold;
        SagaHud.Place(heading.transform, .5f, .5f, 950, 75, 0, 29);
        var prompt = SagaHud.Text(caption.transform, line, 44);
        SagaHud.Place(prompt.transform, .5f, .5f, 955, 73, 0, -29);
        var next = SagaHud.Button(_page, "LessonOK", "Понятно", 0, () =>
        {
            if (_closing)
            {
                return;
            }
            _closing = true;
            BootStrap.MusicManager.PlaySound("Button");
            _page.GetComponent<CanvasGroup>().DOFade(0, .14f).OnComplete(Close).SetLink(_page.gameObject);
        });
        SagaHud.Place(next.transform, .5f, reward ? 0 : .5f, 438, 116, 0, reward ? 93 : -226);
        var group = _page.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        next.interactable = false;
        caption.transform.localScale = Vector3.one * .78f;
        caption.transform.DOScale(1, .34f).SetEase(Ease.OutBack).SetLink(_page.gameObject);
        group.DOFade(1, .35f).OnComplete(() => next.interactable = true).SetLink(_page.gameObject);
    }

    private void Close()
    {
        if (!_page)
        {
            return;
        }
        Profile.MarkRead(_key);
        _page.gameObject.SetActive(false);
        Destroy(_page.gameObject);
        _page = null;
        if (_rewardHeading)
        {
            _rewardHeading.enabled = true;
            _rewardHeading = null;
        }
        _map.Presenter.ReadingStory = false;
        if (_events)
        {
            _events.sendNavigationEvents = _navigation;
        }
        if (_onBoard)
        {
            BootStrap.EventBus.Raise(new CanAction());
        }
    }
}
