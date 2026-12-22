using System.Collections.Generic;
using System.Linq;
using UnityEngine;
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
        _rewardsGrid.cellSize = new Vector2(446, 580);
        _heading = SagaHud.Text(transform, "", 68);
        SagaHud.Place(_heading.transform, 0.5f, 0.5f, 1600, 100, 0, 391);
        _adButton = SagaHud.Button(transform, "HealAd", "+1 сердце за рекламу", 0, RequestHeal);
        SagaHud.Place(_adButton.transform, 0.5f, 0.5f, 680, 122, 0, -398);
        _adButton.gameObject.SetActive(false);
        InitHandlers();
        BootStrap.EventBus.Register(this as IEventReceiver<PlayerChouseReward>);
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
        if (_showingAd || _healUsed || _player.XP >= _player.MaxHealth)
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

    private TMPro.TMP_Text _heading;
    protected int Floor { get; private set; }
    public RectTransform Cards => (RectTransform)_rewardsGrid.transform;
    public TMPro.TMP_Text Heading => _heading;

    public void SetRewards(int floor)
    {
        Floor = floor;
        _adButton.gameObject.SetActive(!_healUsed && _player.XP < _player.MaxHealth && YandexGameBridge.CanOfferHeal);
        _heading.text = floor == 3 ? "Выбери свой путь" : $"Этаж {floor} пройден. Выбери награду";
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
        if (!_showingAd)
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

