using System.Collections.Generic;
using System.Linq;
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

    /// <summary>
    /// Количество наград по умолчанию
    /// </summary>
    protected int _colReward = 3;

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
        InitHandlers();
        BootStrap.EventBus.Register(this as IEventReceiver<PlayerChouseReward>);
    }

    private Button _eye;
    private Button _back;
    private Button _inspectClass;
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
        SagaHud.Place(label.transform, .5f, .5f, 311, 78, 93, -111);
        _inspectClass = portrait.gameObject.AddComponent<Button>();
        _inspectClass.transition = Selectable.Transition.None;
        _inspectClass.targetGraphic = portrait;
        _inspectClass.onClick.AddListener(InspectClass);
        _inspectClass.gameObject.SetActive(false);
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
        _shade.color = inspect ? new Color(0, 0, 0, .02f) : _shadeColor;
        _heading.transform.parent.gameObject.SetActive(!inspect);
        _rewardsGrid.gameObject.SetActive(!inspect);
        _adButton.gameObject.SetActive(!inspect && _hadAd);
    }

    private void InspectClass()
    {
        if (!Inspecting || _lesson)
        {
            return;
        }
        _lesson = SagaMenu.Place(SagaMenu.Create(transform, "InspectPath"));
        _lesson.gameObject.AddComponent<PathGuide>().Show(_player, () =>
        {
            Destroy(_lesson.gameObject);
            _lesson = null;
        });
    }

    private void OnDisable()
    {
        if (Inspecting && EventSystem.current)
        {
            EventSystem.current.sendNavigationEvents = _canNavigate;
        }
    }

    public static void Shuffle<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }

    /// <summary>
    /// Устанавливаем награды
    /// </summary>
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
        var rewards = GetRewardsForSet();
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

    private void SetNavigation()
    {
        // Keep arrow navigation within the open panel, including the optional healing offer.
        if (EventSystem.current)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        _cards = _rewardsGrid.GetComponentsInChildren<Button>();
        for (int i = 0; i < _cards.Length; i++)
        {
            _cards[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? _cards[i - 1] : null,
                selectOnRight = i + 1 < _cards.Length ? _cards[i + 1] : null,
                selectOnDown = _adButton.gameObject.activeSelf ? _adButton : null
            };
        }
        if (_cards.Length > 0)
        {
            _adButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = _cards[_cards.Length / 2]
            };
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

    /// <summary>
    /// Ищет рандомное значение из списка с каким то шансом
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="chance">Вводим в процентах от 1 до 100</param>
    /// <param name="list">Список наград в котором искать рандомное</param>
    /// <returns></returns>
    protected BaseReward GetRandomBaseRewardWithChance<T>(float chance, List<T> list) where T : BaseReward
    {
        BaseReward baseReward = null;

        while (baseReward == null)
        {
            foreach (var item in list)
            {
                // Преоразовываем в нужный формат
                chance = (1 - chance / 100);
                // 0.7 = 30% 
                if (UnityEngine.Random.value > chance)
                {
                    baseReward = item;
                    break;
                }
            }
        }

        return baseReward;
    }


    protected BaseReward GetRandomBaseRewardWithRarity<T>(List<T> list) where T : BaseReward
    {
        BaseReward baseReward = null;

        List<Rarity> rarity = new List<Rarity>();


        foreach (var item in list)
        {
            if (!rarity.Contains(item.Rarity))
            {
                rarity.Add(item.Rarity);
            }
        }


        Rarity whatReward = Rarity.Common;
        if (rarity.Contains(Rarity.Legendary))
        {
            if (GetChance(2f))
            {
                whatReward = Rarity.Legendary;
            }
        }
        else if (rarity.Contains(Rarity.Epic))
        {
            if (GetChance(5f))
            {
                whatReward = Rarity.Epic;
            }
        }
        else if (rarity.Contains(Rarity.Rare))
        {
            if (GetChance(15f))
            {
                whatReward = Rarity.Rare;
            }
        }
        else if (rarity.Contains(Rarity.Unusual))
        {
            if (GetChance(65f))
            {
                whatReward = Rarity.Unusual;
            }
        }
        else
        {
            whatReward = Rarity.Common;
        }
        List<T> newRewardlist = GetValueFromListWithRarity(list, whatReward);

        if (newRewardlist.Count == 0)
        {
            GetRandomBaseRewardWithRarity(list);
            return null;
        }

        baseReward = GetRandomValueFromList(newRewardlist);

        return baseReward;
    }

    private List<T> GetValueFromListWithRarity<T>(List<T> list, Rarity raruty) where T : BaseReward
    {
        return list.Where(p => p.Rarity == raruty).ToList();
    }

    protected BaseReward GetRandomValueFromList<T>(List<T> list) where T : BaseReward
    {
        if (list.Count == 0) return null;
        return list[Random.Range(0, list.Count)];
    }

    /// <summary>
    /// Получаем "Да" или "Нет" в зависимости от шанса
    /// </summary>
    /// <param name="chance"></param>
    /// <returns></returns>
    protected bool GetChance(float chance)
    {
        chance = (1 - chance / 100);
        if (Random.value > chance)
        {
            return true;
        }
        else
        {
            return false;
        }
        
    }
}

