using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Notification : MonoBehaviour
{
    [SerializeField] private Image _sprite;
    [SerializeField] private TMP_Text _text;

    private readonly Queue<UnlockPage[]> _pending = new();
    private Image _shade;
    private Transform _panel;
    private Transform _details;
    private TMP_Text _heading;
    private TMP_Text _title;
    private TMP_Text _bonus;
    private TMP_Text _nextLabel;
    private Button _next;
    private Button _open;
    private TreasureLock _lock;
    private Sequence _current;
    private CanvasGroup _banner;
    private TMP_Text _bannerLabel;
    private Image _badge;
    private int _noticeFrame = -1;
    private int _noticePriority;
    private Sequence _bannerTween;
    private EventSystem _events;
    private bool _navigation;
    private int _page;

    public bool IsRevealing => _pending.Count > 0;

    private TMP_Text _question;

    private void Awake()
    {
        _shade = SagaMenu.Art(SagaMenu.Place(transform), null, true);
        _panel = transform.GetChild(0);
        foreach (Transform child in _panel)
        {
            child.gameObject.SetActive(false);
        }
        SagaMenu.Art((RectTransform)_panel, SagaArt.Card(true));
        SagaHud.Place(_panel, .5f, .5f, 1040, 900);

        _heading = SagaHud.Text(_panel, "", 65);
        _heading.color = SagaMenu.Gold;
        SagaHud.Place(_heading.transform, .5f, .5f, 660, 108, 0, 295);
        _lock = SagaMenu.Create(_panel, "OpenLock").gameObject.AddComponent<TreasureLock>();
        SagaHud.Place(_lock.transform, .5f, .5f, 620, 560, 0, -57);
        _open = _lock.Init(Open);

        _details = SagaMenu.Create(_panel, "Discovery");
        SagaMenu.Place(_details);
        _sprite.transform.SetParent(_details, false);
        _sprite.gameObject.SetActive(true);
        SagaMenu.Art(_sprite.rectTransform, null).preserveAspect = true;
        SagaHud.Place(_sprite.transform, .5f, .5f, 394, 210, 0, 140);
        _question = SagaHud.Text(_sprite.transform, "?", 201);
        _question.name = "UnknownEnemy";
        _question.color = SagaMenu.Gold;
        _question.alignment = TextAlignmentOptions.Midline;
        SagaHud.Place(_question.transform, .5f, .5f, 238, 244);
        _title = SagaHud.Text(_details, "", 68);
        _title.name = "DiscoveryTitle";
        SagaHud.Place(_title.transform, .5f, .5f, 820, 102, 0, -20);
        _text.transform.SetParent(_details, false);
        _text.gameObject.SetActive(true);
        SagaHud.Place(_text.transform, .5f, .5f, 884, 146, 0, -139);
        SagaMenu.Label(_text.rectTransform, "", 48, SagaMenu.Cream);
        _text.textWrappingMode = TextWrappingModes.NoWrap;
        _text.lineSpacing = -21;
        _text.fontSizeMin = 36;
        _bonus = SagaHud.Text(_details, "", 39);
        _bonus.color = new Color32(114, 255, 202, 255);
        SagaHud.Place(_bonus.transform, .5f, .5f, 890, 76, 0, -208);
        _next = SagaHud.Button(_details, "AcceptDiscovery", "", 0, Next);
        SagaHud.Place(_next.transform, .5f, .5f, 460, 117, 0, -298);
        _nextLabel = _next.GetComponentInChildren<TMP_Text>();
        _nextLabel.fontSize = 52;
        _next.transition = Selectable.Transition.None;

        var strip = SagaHud.Image(transform, "Achievement", SagaArt.Frame(1));
        _banner = strip.gameObject.AddComponent<CanvasGroup>();
        _banner.blocksRaycasts = false;
        _badge = SagaHud.Image(strip.transform, "Badge", null);
        _badge.preserveAspect = true;
        _bannerLabel = SagaHud.Text(strip.transform, "", 45);
        _bannerLabel.name = "QuestNotice";
        _bannerLabel.font = SagaHud.Readable;
        _bannerLabel.fontStyle = FontStyles.Bold;
        _bannerLabel.richText = true;
        Clear();
    }

    public void Show(AchievementData achievement, int earned = 0)
    {
        if (achievement.unlockPages == null || achievement.unlockPages.Length == 0)
        {
            QuestProgress(achievement, (int)achievement.maxProgress, earned);
            return;
        }

        _pending.Enqueue(achievement.unlockPages);
        if (_pending.Count != 1)
        {
            return;
        }
        _bannerTween?.Kill();
        _banner.alpha = 0;
        _events = EventSystem.current;
        if (_events)
        {
            _navigation = _events.sendNavigationEvents;
            _events.sendNavigationEvents = false;
            _events.SetSelectedGameObject(null);
        }
        _shade.enabled = true;
        _shade.color = new Color(0, .04f, .045f, 0);
        // Keep the board visible while the last enemy falls or the new floor fades in.
        Begin(achievement.id is "Stage4" or "RewardScroll" ? .04f : .52f);
    }

    private void Begin(float delay)
    {
        transform.parent.SetAsLastSibling();
        transform.SetAsLastSibling();
        _page = 0;
        _panel.gameObject.SetActive(true);
        _panel.localScale = Vector3.one * .001f;
        _heading.text = DataBook.Text("Notification.12", "Новое открытие!");
        _details.gameObject.SetActive(false);
        _lock.gameObject.SetActive(true);
        _lock.ResetLock();
        _open.interactable = false;
        _current = DOTween.Sequence().SetLink(gameObject)
            .AppendInterval(delay)
            .AppendCallback(() =>
            {
                transform.parent.SetAsLastSibling();
                BootStrap.MusicManager.PlaySound("LockAppear");
            })
            .Append(_shade.DOFade(.96f, .24f))
            .Join(_panel.DOScale(1, .41f).SetEase(Ease.OutBack, 1.18f))
            .OnComplete(() =>
            {
                _open.interactable = true;
                _lock.Animate();
            });
    }

    private void Open()
    {
        if (!_open.interactable || !IsRevealing)
        {
            return;
        }
        _open.interactable = false;
        BootStrap.MusicManager.PlaySound("LockClick");
        _current = DOTween.Sequence().SetLink(gameObject)
            .Append(_lock.Open())
            .OnComplete(() =>
            {
                _lock.gameObject.SetActive(false);
                BootStrap.MusicManager.PlaySound("Unlock");
                Reveal();
            });
    }

    private void Reveal()
    {
        var pages = _pending.Peek();
        var page = pages[_page];
        _heading.text = pages.Length == 1 ? DataBook.Text("Notification.13", "Открыто!") : DataBook.Format("Notification.14", $"Открыто!   {_page + 1} / {pages.Length}");
        _title.text = page.title;
        _sprite.enabled = !page.IsEnemy;
        _question.gameObject.SetActive(page.IsEnemy);
        _sprite.sprite = page.Icon;
        _text.text = page.tip;
        bool hasBonus = !string.IsNullOrEmpty(page.bonus);
        _sprite.rectTransform.sizeDelta = new Vector2(394, hasBonus ? 184 : 210);
        _title.rectTransform.anchoredPosition = new Vector2(0, hasBonus ? 0 : -20);
        _text.rectTransform.anchoredPosition = new Vector2(0, hasBonus ? -113 : -145);
        _bonus.text = page.bonus;
        _nextLabel.text = _page + 1 < pages.Length || _pending.Count > 1 ? DataBook.Text("Notification.15", "Дальше") : DataBook.Text("Notification.16", "Понятно");
        _details.gameObject.SetActive(true);
        _next.interactable = false;
        _details.localScale = Vector3.one * .35f;
        _sprite.transform.localRotation = Quaternion.Euler(0, 0, -16);
        _current = DOTween.Sequence().SetLink(gameObject)
            .Append(_details.DOScale(1, .28f).SetEase(Ease.OutBack))
            .Join(_sprite.transform.DOLocalRotate(Vector3.zero, .3f).SetEase(Ease.OutBack))
            .OnComplete(() => _next.interactable = true);
    }

    private void Next()
    {
        if (!_next.interactable || !IsRevealing)
        {
            return;
        }
        _next.interactable = false;
        BootStrap.MusicManager.PlaySound("Button");
        if (++_page < _pending.Peek().Length)
        {
            Reveal();
            return;
        }
        _current = DOTween.Sequence().SetLink(gameObject)
            .Append(_panel.DOScale(.01f, .17f).SetEase(Ease.InQuad))
            .Join(_shade.DOFade(0, .17f))
            .OnComplete(() =>
            {
                _pending.Dequeue();
                if (IsRevealing)
                {
                    Begin(0);
                }
                else
                {
                    Hide();
                }
            });
    }

    internal void QuestProgress(AchievementData quest, int current, int earned = 0)
    {
        if (IsRevealing || quest.id == "Training" || quest.hiddenArchivement || current <= 0) return;
        string name = AchievementGoal.QuestTitle(quest.id, quest.GoalTitle);
        if (string.IsNullOrEmpty(name)) name = quest.description;
        if (string.IsNullOrEmpty(name)) return;

        // A single kill can update several nested counters. Prefer a completed or class-specific quest.
        int priority = quest.Priority + (quest.Path != HeroPath.None ? 10 : 0) +
            (current >= quest.maxProgress ? 20 : 0);
        if (_noticeFrame == Time.frameCount && priority < _noticePriority) return;
        _noticeFrame = Time.frameCount;
        _noticePriority = priority;
        var (done, total) = AchievementGoal.Count(quest.id, current, (int)quest.maxProgress, Campaign.CurrentFloor);
        string title = DataBook.Format("Notice.Quest", $"Квест «{name}»");
        string prize = earned > 0 ? "  " + TaskDetails.GoldLabel(earned) : "";
        ShowNotification(earned > 0 ? HubArt.Coin : AchievementUIItem.Emblem(quest.id),
            $"{title}  <color=#FFCE64>{done}/{total}{prize}</color>");
    }

    public void ShowNotification(Sprite sprite, string text)
    {
        if (IsRevealing)
        {
            return;
        }
        transform.parent.SetAsLastSibling();
        _badge.sprite = sprite;
        _badge.useSpriteMesh = sprite == GuardianShield.Icon;
        _bannerLabel.text = text;
        _bannerLabel.enableAutoSizing = true;
        _bannerTween?.Kill();
        PlaceBanner(transform.parent.parent.Find("Floor"));
        _banner.alpha = 0;
        _bannerTween = DOTween.Sequence().SetLink(gameObject)
            .OnStart(() => _banner.transform.localScale = Vector3.one * .72f)
            .Append(_banner.DOFade(1, .17f))
            .Join(_banner.transform.DOScale(1, .25f).SetEase(Ease.OutBack))
            .AppendInterval(1.7f)
            .Append(_banner.DOFade(0, .22f));
    }

    private void PlaceBanner(bool inBattle)
    {
        // Keep the entire top row readable even when a talent activates during the announcement.
        float width = inBattle ? 688 : 732;
        float height = inBattle ? 94 : 112;
        SagaHud.Place(_banner.transform, .5f, 1, width, height, 0, inBattle ? -180 : -62);
        _badge.gameObject.SetActive(_badge.sprite);
        SagaHud.Place(_badge.transform, .5f, .5f, height * .6f, height * .6f, -width * .3f);
        float indent = _badge.sprite ? height * .35f : 0;
        SagaHud.Place(_bannerLabel.transform, .5f, .5f, width * .73f - 2 * indent, height * .74f, indent);
        _bannerLabel.textWrappingMode = TextWrappingModes.Normal;
        _bannerLabel.fontSizeMax = inBattle ? 36 : 45;
        _bannerLabel.fontSizeMin = 19;
    }

    public void Clear()
    {
        _current?.Kill();
        _bannerTween?.Kill();
        _banner.alpha = 0;
        _pending.Clear();
        Hide();
    }

    private void Hide()
    {
        if (_events)
        {
            _events.sendNavigationEvents = _navigation;
            _events = null;
        }
        _shade.enabled = false;
        _panel.gameObject.SetActive(false);
    }
}
