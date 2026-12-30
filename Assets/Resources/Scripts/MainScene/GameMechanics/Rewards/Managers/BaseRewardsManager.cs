using System.Collections;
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
        shade.sprite = RewardArt.Get("window/shade");
        shade.type = Image.Type.Simple;
        shade.color = Color.white;
        shade.raycastTarget = true;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        _rewardsGrid.enabled = false;
        var banner = RewardArt.Part(transform, "Heading", "Header");
        _heading = HubUi.Text(banner.transform, "Title", "", 56, 452, 60, 565, 71, AshArt.Cream, true);
        _subtitle = AshArt.Label(banner.transform, "Subtitle", "", 27, 452, 111, 611, 41, AshArt.Gold, true);
        _tick = RewardArt.Part(banner.transform, "Completed", "glyph/check", 277, 111, 29, 29);
        _adButton = ActionButton("HealAd", DataBook.Text("BaseRewardsManager.01", "+1 сердце за рекламу"),
            "video", 426, 70, RequestHeal);
        _adButton.gameObject.SetActive(false);
        _reroll = ActionButton("Reroll", DataBook.Text("Temple.Reroll", "Перебросить"),
            "roll", 294, 80, Reroll);
        _reroll.gameObject.SetActive(false);
        CreateInspectButtons(shade);
        _motion = new RewardStage(shade, Cards, banner, _eye, _reroll, _adButton);
        InitHandlers();
        BootStrap.EventBus.Register(this as IEventReceiver<PlayerChouseReward>);
    }

    private Image _tick;
    private RewardStage _motion;
    private Button _eye;
    private bool _confirming;
    private Button _back;
    private Button _inspectClass;
    private Button _inspectTree;
    private DamageHint _inspectDamage;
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

        // Only read-only hero information is available through the input shield.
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
        return ActionButton(id, label, back ? "return" : "eye", 318, 97, () => SetInspection(!back));
    }

    private Button ActionButton(string id, string label, string icon, float w, float h,
        UnityEngine.Events.UnityAction click)
    {
        var target = SagaHud.Image(transform, id, null);
        target.color = Color.clear;
        target.raycastTarget = true;
        var background = RewardArt.Part(target.transform, "Face", icon == "eye" ? "Action/dark" : "Action/teal");
        SagaMenu.Place(background.transform);
        var button = target.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(click);
        RewardArt.Part(background.transform, "Icon", "glyph/" + icon, 56, h / 2, 44, 44);
        AshArt.Label(background.transform, "Label", label, h > 90 ? 29 : 26, w / 2 + 26, h / 2,
            w - 117, h - 24, AshArt.Cream);
        return button;
    }

    private void SetInspection(bool inspect)
    {
        if (_confirming || _showingAd || Inspecting == inspect || _lesson || !gameObject.activeInHierarchy ||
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
        _reroll.gameObject.SetActive(!inspect && CanReroll);
        _back.gameObject.SetActive(inspect);
        _inspectClass.gameObject.SetActive(inspect);
        _inspectTree.gameObject.SetActive(inspect);
        if (inspect)
        {
            _inspectDamage = DamageHint.Inspect(transform);
        }
        else if (_inspectDamage)
        {
            _inspectDamage.gameObject.SetActive(false);
            Destroy(_inspectDamage.gameObject);
            _inspectDamage = null;
        }
        _shade.color = inspect ? new Color(0, 0, 0, .02f) : _shadeColor;
        _heading.transform.parent.gameObject.SetActive(!inspect);
        _rewardsGrid.gameObject.SetActive(!inspect);
        _adButton.gameObject.SetActive(!inspect && _hadAd);
        _motion.Inspect(inspect);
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
        _confirming = false;
        _motion?.Hide();
        if (_motion != null && BootStrap.MusicManager)
        {
            BootStrap.MusicManager.EndTheme(MusicManager.Theme.Forge);
        }
        if (Inspecting && EventSystem.current)
        {
            EventSystem.current.sendNavigationEvents = _canNavigate;
        }
    }

    private Button _adButton;
    private Button _reroll;
    private string[] _shownIds;
    internal Random.State RollSeed { get; private set; }
    internal string[] Rejected { get; private set; }
    private static CampaignRecord Journey => BootStrap.GameInfoManager.Pack.Journey;
    protected bool HasAlternatives { get; set; }
    private bool CanReroll => HasAlternatives && Journey.RerollsSpent < Temple.Rerolls(Temple.Level);

    private void Reroll()
    {
        if (_confirming || !CanReroll || Inspecting || _showingAd || !isActiveAndEnabled || Time.timeScale <= 0 ||
            _player.Map.Presenter.ReadingStory)
        {
            return;
        }
        Journey.RerollsSpent++;
        DeepRules.Prepare(_player.Build.Skills, Campaign.CurrentFloor, true);
        BootStrap.GameInfoManager.Pack.Stats.Rerolls++;
        RollRewards(Campaign.CurrentFloor, NeedsHealing(Campaign.CurrentFloor), _shownIds);
        RunCheckpoint.DeferSave();
    }

    internal bool HealUsed { get; set; }

    private bool _showingAd;

    private void RequestHeal()
    {
        if (_confirming || Inspecting || _showingAd || HealUsed || !NeedsHealing(Floor))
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
                HealUsed = true;
                _player.Heal(1);
                RunCheckpoint.DeferSave();
                _adButton.gameObject.SetActive(false);
                Layout();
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
        _heading.rectTransform.anchoredPosition = new Vector2(452, subtitle.Length == 0 ? -82 : -60);
        _subtitle.gameObject.SetActive(subtitle.Length != 0);
        _subtitle.text = subtitle;
        _subtitle.fontSizeMax = subtitle.Length > 42 ? 17 : 27;
    }

    internal bool WoundedAtRoll { get; private set; }

    // Only offer an extra heal when descending alone would leave the hero wounded.
    private bool NeedsHealing(int floor) =>
        _player.MaxHealth - _player.XP > Endless.AfterFloor(floor, _player.MaxHealth);

    public void SetRewards(int floor) => RollRewards(floor, NeedsHealing(floor));

    internal void RollRewards(int floor, bool wounded, string[] rejected = null)
    {
        // Video healing after the draw must not change the deck when this screen is reloaded.
        WoundedAtRoll = wounded;
        transform.SetAsLastSibling();
        Floor = floor;
        Rejected = rejected;
        _adButton.gameObject.SetActive(!HealUsed && NeedsHealing(floor) && YandexGameBridge.CanOfferHeal);
        HasAlternatives = false;
        string subtitle = floor > Campaign.Last
            ? DataBook.Format("Endless.Rest", $"Этаж {floor} пройден · Спуск восстановит {Endless.RecoveryPercent}% здоровья")
            : DataBook.Format("BaseRewardsManager.05", $"Этаж {floor} пройден");
        SetHeading(DataBook.Text("BaseRewardsManager.04", "Выбери одну награду"), subtitle);
        DeepRules.Prepare(_player.Build.Skills, floor);
        RollSeed = Random.state;
        var options = GetRewardsForSet();
        _reroll.gameObject.SetActive(CanReroll);
        _shownIds = CanReroll ? options.ConvertAll(card => ((RunReward)card).Id).ToArray() : null;
        Display(options);
    }

    protected void Display(IReadOnlyList<BaseReward> rewards)
    {
        _tick.enabled = rewards[0] is RunReward cardInfo && !cardInfo.IsPath;
        _subtitle.rectTransform.anchoredPosition = new Vector2(_tick.enabled && _subtitle.text.Length < 36 ? 470 : 452, -111);
        _tick.enabled &= _subtitle.text.Length < 36;
        Arrange(rewards.Count);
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
            image.transform.SetParent(_rewardsGrid.transform, false);
            image.transform.SetAsLastSibling();
            PlaceCard(image.transform, i, rewards.Count);
            card.SetReward(rewards[i], i);

        }

        foreach (var card in _spawnedCardsList)
        {
            _accessCardsList.Enqueue(card);
        }
        _spawnedCardsList.Clear();
        SetNavigation();
        BootStrap.MusicManager.PlayTheme(MusicManager.Theme.Forge);
        _motion.Deal(_cards);
    }

    private static (float Width, float Gap) CardSize(int count) =>
        count > 4 ? (487, 17) : count == 4 ? (368, 16) : (433, 28);

    private void Arrange(int count)
    {
        var (width, gap) = CardSize(count);
        int columns = count > 4 ? 3 : count;
        Cards.sizeDelta = new Vector2(columns * width + (columns - 1) * gap, count > 4 ? 657 : 670);
        Layout();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_heading && _back && _heading.transform.parent.gameObject.activeSelf)
        {
            Layout();
        }
    }

    private void Layout()
    {
        var bounds = ((RectTransform)transform).rect.size;
        float scale = Mathf.Min(bounds.x / 1600, bounds.y / 900);
        bool heal = _adButton.gameObject.activeSelf || Inspecting && _hadAd;
        void At(Transform target, float x, float y, float w, float h, float factor = 1)
        {
            SagaHud.Place(target, .5f, .5f, w, h, (x - 800) * scale, (450 - y) * scale);
            target.localScale = Vector3.one * (scale * factor);
        }
        At(Cards, 800, heal ? 481 : 507, Cards.sizeDelta.x, Cards.sizeDelta.y);
        At(_heading.transform.parent, 800, heal ? 70 : 78.5f, 904, 155, heal ? .92f : 1);
        At(_eye.transform, 1437, 52.5f, 318, 97);
        At(_back.transform, 1437, 52.5f, 318, 97);
        At(_reroll.transform, 170, 61, 294, 80);
        At(_adButton.transform, 800, 856, 426, 70);
        _motion?.Fit(scale, heal);
    }

    private static void PlaceCard(Transform target, int index, int count)
    {
        var (width, gap) = CardSize(count);
        bool compact = count > 4;
        bool lower = compact && index >= 3;
        int columns = compact ? lower ? count - 3 : 3 : count;
        float x = ((lower ? index - 3 : index) - (columns - 1) * .5f) * (width + gap);
        float y = !compact ? 0 : lower ? -168.5f : 168.5f;
        SagaHud.Place(target, .5f, .5f, width, compact ? 320 : 670, x, y);
    }

    internal void ConfirmChoice(BaseReward reward)
    {
        if (_confirming || _showingAd || Inspecting || !isActiveAndEnabled || Time.timeScale <= 0 ||
            _player.Map.Presenter.ReadingStory)
        {
            return;
        }
        _confirming = true;
        SetButtons(false);
        foreach (var card in _cards)
        {
            card.GetComponent<RewardCard>().Confirm(reward);
        }
        _motion.Confirm();
        StartCoroutine(CommitChoice(reward));
    }

    private IEnumerator CommitChoice(BaseReward reward)
    {
        yield return new WaitForSeconds(.16f);
        SetButtons(true);
        BootStrap.EventBus.Raise(new PlayerChouseReward(reward));
    }

    private void SetNavigation()
    {
        // Keep arrow navigation within the open panel, including the optional healing offer.
        if (EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        _cards = _rewardsGrid.GetComponentsInChildren<Button>();
        var heal = _adButton.gameObject.activeSelf ? _adButton : null;
        for (int i = 0; i < _cards.Length; i++)
        {
            bool compact = _cards.Length > 4;
            int column = i % 3;
            _cards[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? _cards[i - 1] : null,
                selectOnRight = i + 1 < _cards.Length ? _cards[i + 1] : null,
                selectOnUp = compact && i > 2 ? _cards[column] : _reroll.gameObject.activeSelf ? _reroll : _eye,
                selectOnDown = compact && i < 3 ? _cards[Mathf.Min(column + 3, _cards.Length - 1)] : heal
            };
        }
        if (_cards.Length > 0)
        {
            _eye.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = _reroll.gameObject.activeSelf ? _reroll : null,
                selectOnDown = _cards[Mathf.Min(2, _cards.Length - 1)]
            };
            _reroll.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnRight = _eye,
                selectOnDown = _cards[0]
            };
            _adButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = _cards[_cards.Length / 2]
            };
        }
    }

    private void LateUpdate()
    {
        _motion?.Tick();
        var events = EventSystem.current;
        var keys = Keyboard.current;
        if (Inspecting && !_lesson && keys != null && keys.escapeKey.wasPressedThisFrame)
        {
            SetInspection(false);
            return;
        }
        if (_confirming || Inspecting || !events || !events.sendNavigationEvents || _showingAd || keys == null || _cards == null ||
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
