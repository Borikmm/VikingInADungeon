using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public abstract class BaseRewardsManager : MonoBehaviour, IEventReceiver<PlayerChouseReward>
{
    [SerializeField] private GameObject _rewardCardPrefub;
    [SerializeField] private GridLayoutGroup _rewardsGrid;

    protected BaseRewardsHandler _rewardsHandler;

    protected Player _player;
    protected RectTransform ChoiceActions { get; private set; }
    protected string Subtitle => _subtitle.text;


    /// <summary>
    /// Все общие награды
    /// </summary>
    public List<BaseReward> CommonRewards = new();


    protected List<BaseReward> StartCommonRewards;


    /// <summary>
    /// Получаем награды в зависимости от менеджера
    /// </summary>
    /// <returns></returns>
    protected abstract List<BaseReward> GetRewardsForSet();


    // Заспавненные сейчас карточки
    protected Queue<GameObject> _spawnedCardsList = new();

    // Доступные карточки для наград
    protected Queue<GameObject> _accessCardsList = new();

    protected abstract void InitHandlers();


    public virtual void ResetRewards()
    {
        CommonRewards = new List<BaseReward>(StartCommonRewards);
    }

    public virtual void Init(Player player)
    {
        StartCommonRewards = new List<BaseReward>(CommonRewards);

        _player = player;
        var shade = transform.Find("BG").GetComponent<Image>();
        shade.sprite = null;
        shade.color = new Color32(4, 17, 18, 252);
        shade.raycastTarget = true;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        _rewardsGrid.cellSize = new Vector2(488, 660);
        Cards.anchoredPosition = new Vector2(0, -20);
        var banner = SagaHud.Image(transform, "Heading", SagaArt.Trim(1));
        SagaHud.Place(banner.transform, .5f, .5f, 1280, 184, 0, 427);
        _heading = SagaHud.Text(banner.transform, "", 58);
        SagaHud.Place(_heading.transform, .5f, .5f, 744, 94, 0, 31);
        _subtitle = SagaHud.Text(banner.transform, "", 34);
        _subtitle.font = SagaHud.Readable;
        _subtitle.fontStyle = FontStyles.Bold;
        _subtitle.color = Color.white;
        SagaHud.Place(_subtitle.transform, .5f, .5f, 714, 48, 0, -36);
        _adButton = SagaHud.Button(transform, "HealAd", DataBook.Text("BaseRewardsManager.01", "+1 сердце за рекламу"), 0, RequestHeal);
        SagaHud.Place(_adButton.transform, 0.5f, 0.5f, 680, 122, 0, -442);
        _adButton.gameObject.SetActive(false);
        CreateInspectButtons(shade);
        ChoiceActions = SagaMenu.Create(transform, "ChoiceActions");
        SagaHud.Place(ChoiceActions, .5f, .5f, 1920, 120, 0, -442);
        InitHandlers();
        BootStrap.EventBus.Register(this as IEventReceiver<PlayerChouseReward>);
    }

    private Button _eye;
    private Button _back;
    private Button _inspectClass;
    private Button _inspectTree;
    private Image _shade;
    private Color _shadeColor;
    private RectTransform _lesson;
    private bool _canNavigate;
    private bool _hadAd;
    public bool Inspecting { get; private set; }

    private void CreateInspectButtons(Image shade)
    {
        _shade = shade;
        _shadeColor = shade.color;
        _eye = InspectButton("InspectBoard", DataBook.Text("BaseRewardsManager.02", "Осмотр"), false);
        _back = InspectButton("BackToRewards", DataBook.Text("BaseRewardsManager.03", "К наградам"), true);
        _back.gameObject.SetActive(false);

        // Only the face and the class label are live through the input shield.
        var portrait = SagaHud.Image(transform, "InspectClass", null);
        portrait.color = new Color(0, 0, 0, .01f);
        portrait.raycastTarget = true;
        SagaHud.Place(portrait.transform, 0, 1, 150, 145, 78, -74);
        var label = SagaHud.Image(portrait.transform, "Name", null);
        label.color = portrait.color;
        label.raycastTarget = true;
        RunGuidance.PlaceClassName(label.transform);
        label.rectTransform.anchoredPosition -= portrait.rectTransform.anchoredPosition;
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
        _inspectClass = portrait.gameObject.AddComponent<Button>();
        _inspectClass.transition = Selectable.Transition.None;
        _inspectClass.targetGraphic = portrait;
        _inspectClass.onClick.AddListener(InspectClass);
        _inspectClass.gameObject.SetActive(false);
        _inspectTree = RunGuidance.AddTreeButton(transform, InspectTree, true);
        _inspectTree.gameObject.SetActive(false);
    }

    private Button InspectButton(string id, string label, bool back)
    {
        var button = SagaHud.Button(transform, id, label, 0, () => SetInspection(!back));
        button.image.sprite = SagaArt.Plate(back ? 0 : 4);
        SagaHud.Place(button.transform, 1, 1, back ? 375 : 290, 115, back ? -195 : -160, -65);
        var icon = SagaHud.Image(button.transform, "Eye", RewardArt.Eye);
        SagaHud.Place(icon.transform, .5f, .5f, 91, 91, back ? -117 : -75);
        var text = button.GetComponentInChildren<TMP_Text>();
        text.font = SagaHud.Readable;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = 34;
        SagaHud.Place(text.transform, .5f, .5f, back ? 206 : 149, 70, 43);
        return button;
    }

    private void SetInspection(bool inspect)
    {
        if (_showingAd || Inspecting == inspect || _lesson || !gameObject.activeInHierarchy ||
            _player.Map.Presenter.ReadingStory)
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Button");
        if (inspect)
        {
            _hadAd = _adButton.gameObject.activeSelf;
            _canNavigate = EventSystem.current && EventSystem.current.sendNavigationEvents;
        }
        if (EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.sendNavigationEvents = !inspect && _canNavigate;
        }
        Inspecting = inspect;
        _eye.gameObject.SetActive(!inspect);
        _back.gameObject.SetActive(inspect);
        _inspectClass.gameObject.SetActive(inspect);
        _inspectTree.gameObject.SetActive(inspect);
        _shade.color = inspect ? new Color(0, 0, 0, .02f) : _shadeColor;
        _heading.transform.parent.gameObject.SetActive(!inspect);
        _rewardsGrid.gameObject.SetActive(!inspect);
        ChoiceActions.gameObject.SetActive(!inspect);
        _adButton.gameObject.SetActive(!inspect && _hadAd);
    }

    private void InspectTree()
    {
        if (!Inspecting || _lesson || Time.timeScale <= 0)
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Button");
        _lesson = SagaMenu.Place(SagaMenu.Create(transform, "InspectTalentTree"));
        TreeView.Show(_lesson, _player, CloseInspectionPage);
    }

    private void CloseInspectionPage()
    {
        if (_lesson)
        {
            _lesson.gameObject.SetActive(false);
            Destroy(_lesson.gameObject);
            _lesson = null;
        }
    }

    private void InspectClass()
    {
        if (!Inspecting || _lesson)
        {
            return;
        }
        _lesson = SagaMenu.Place(SagaMenu.Create(transform, "InspectPath"));
        _lesson.gameObject.AddComponent<PathGuide>().Show(_player, CloseInspectionPage);
    }

    private void OnDisable()
    {
        if (Inspecting && EventSystem.current)
        {
            EventSystem.current.sendNavigationEvents = _canNavigate;
        }
    }

    private Button _adButton;
    private bool _healUsed;
    private bool _showingAd;

    private void RequestHeal()
    {
        if (Inspecting || _showingAd || _healUsed || _player.XP >= _player.MaxHealth)
        {
            return;
        }

        _showingAd = true;
        SetButtons(false);
        YandexGameBridge.OfferHeal(earned =>
        {
            if (!this)
            {
                return;
            }
            _showingAd = false;
            if (earned)
            {
                _healUsed = true;
                _player.Heal(1);
                _adButton.gameObject.SetActive(false);
            }
            SetButtons(true);
        });
    }

    private void SetButtons(bool enabled)
    {
        foreach (var button in GetComponentsInChildren<Button>())
        {
            button.interactable = enabled;
        }
    }

    private TMP_Text _heading;
    private TMP_Text _subtitle;
    private Button[] _cards;
    protected int Floor { get; private set; }
    public RectTransform Cards => (RectTransform)_rewardsGrid.transform;
    public TMP_Text Heading => _heading;

    protected void SetHeading(string title, string subtitle)
    {
        _heading.text = title;
        _subtitle.text = subtitle;
    }

    public void SetRewards(int floor)
    {
        transform.SetAsLastSibling();
        Floor = floor;
        _adButton.gameObject.SetActive(!_healUsed && _player.XP < _player.MaxHealth && YandexGameBridge.CanOfferHeal);
        SetHeading(DataBook.Text("BaseRewardsManager.04", "Выбери одну награду"), DataBook.Format("BaseRewardsManager.05", $"Этаж {floor} пройден"));
        Display(GetRewardsForSet());
    }

    protected void Display(IReadOnlyList<BaseReward> rewards)
    {
        FitRow(rewards.Count);
        foreach (var previous in _accessCardsList)
        {
            previous.SetActive(false);
        }

        GameObject image;

        for (int i = 0; i < rewards.Count; i++)
        {
            // Пытаемся взять свободную карточку
            if (_accessCardsList.Count > 0)
            {
                image = _accessCardsList.Dequeue();
            }
            // Если ее нет, то создаем
            else
            {
                image = Instantiate(_rewardCardPrefub);
            }
            // Добавляем в список для дальнейшего использования
            image.SetActive(true);
            _spawnedCardsList.Enqueue(image);
            // Меняем данные на карточке
            var card = image.GetComponent<RewardCard>();
            card.SetReward(rewards[i]);
            image.transform.SetParent(_rewardsGrid.transform, false);
            image.transform.SetAsLastSibling();

        }

        foreach (var card in _spawnedCardsList)
        {
            _accessCardsList.Enqueue(card);
        }
        _spawnedCardsList.Clear();
        SetNavigation();
    }

    private void FitRow(int count)
    {
        _rewardsGrid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        _rewardsGrid.constraintCount = 1;
        _rewardsGrid.padding = new RectOffset();
        _rewardsGrid.spacing = new Vector2(count > 3 ? 18 : 42, 0);
        float width = count * _rewardsGrid.cellSize.x + (count - 1) * _rewardsGrid.spacing.x;
        Cards.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        float available = ((RectTransform)transform).rect.width - 72;
        Cards.localScale = Vector3.one * Mathf.Min(1, available / width);
    }

    private void SetNavigation()
    {
        // Keep arrow navigation within the open panel, including the optional healing offer.
        if (EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        _cards = _rewardsGrid.GetComponentsInChildren<Button>();
        var actions = ChoiceActions.GetComponentsInChildren<Button>();
        var left = actions.Length > 0 ? actions[0] : null;
        var right = actions.Length > 1 ? actions[1] : left;
        var heal = _adButton.gameObject.activeSelf ? _adButton : null;
        for (int i = 0; i < _cards.Length; i++)
        {
            _cards[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? _cards[i - 1] : null,
                selectOnRight = i + 1 < _cards.Length ? _cards[i + 1] : null,
                selectOnDown = heal && (i > 0 && i < _cards.Length - 1 || !left)
                    ? heal : i < _cards.Length / 2 ? left : right
            };
        }
        if (_cards.Length > 0)
        {
            _adButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = left,
                selectOnRight = right == left ? null : right,
                selectOnUp = _cards[_cards.Length / 2]
            };
            foreach (var action in actions)
            {
                action.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = action == left ? null : heal ? heal : left,
                    selectOnRight = action != left ? null : heal ? heal : right != left ? right : null,
                    selectOnUp = action == left ? _cards[0] : _cards[_cards.Length - 1]
                };
            }
        }
    }

    private void LateUpdate()
    {
        var events = EventSystem.current;
        var keys = Keyboard.current;
        if (Inspecting || !events || !events.sendNavigationEvents || _showingAd || keys == null || _cards == null ||
            _cards.Length == 0 || (events.currentSelectedGameObject && events.currentSelectedGameObject.activeInHierarchy))
        {
            return;
        }
        if (keys.rightArrowKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame)
        {
            _cards[0].Select();
        }
        else if (keys.leftArrowKey.wasPressedThisFrame)
        {
            _cards[_cards.Length - 1].Select();
        }
    }

    /// <summary>
    /// Тут происходит обработка для наград
    /// </summary>
    /// <param name="event"></param>
    protected virtual void ProcessingPlayerRewardChouse(PlayerChouseReward @event)
    {
        var reward = @event.Reward;


        switch (reward)
        {
            // Обработка для хила
            case HealReward heal:
                heal.InitPlayer(_player);
                heal.Action();
                break;
            // Обработка для скорости
            case SpeedUpReward speed:
                speed.InitPlayer(_player);
                speed.Action();
                break;
            // Обработка для целого класса наград
            default:
                _rewardsHandler.ProcessReward(reward);
                break;
        }

        BootStrap.EventBus.Raise(new NextLevel());
    }

    public void OnEvent(PlayerChouseReward @event)
    {
        if (!Inspecting && !_showingAd)
        {
            ProcessingPlayerRewardChouse(@event);
        }
    }

}
