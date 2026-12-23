using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StepMenager : MonoBehaviour
{
    [SerializeField] private TMP_Text _text1;
    [SerializeField] private Image _panel;
    [SerializeField] private Image _skip;

    private CanvasGroup _caption;
    private CanvasGroup _next;
    private CanvasGroup _actions;
    private CanvasGroup _health;
    private TMP_Text _action;
    private TutorSpotlight _shade;
    private Sequence _transition;

    public bool IsSettled { get; private set; }

    private void Awake()
    {
        var root = transform.parent;
        _shade = SagaMenu.Place(SagaMenu.Create(root, "Spotlight")).gameObject.AddComponent<TutorSpotlight>();
        SagaMenu.Place(transform, .265f, .86f, .735f, .998f);
        transform.SetAsLastSibling();
        _caption = GetComponent<CanvasGroup>();
        _caption.alpha = 0;
        SagaMenu.Art(SagaMenu.Place(_panel.transform, 0, -.047f, 1, 1.047f), SagaArt.Frame(1));
        SagaMenu.Art(SagaMenu.Place(_skip.transform, .808f, .879f, .996f, .98f), SagaArt.Frame(0), true);
        SagaMenu.Label(SagaMenu.Place(_skip.GetComponentInChildren<TMP_Text>().transform,
            .13f, .09f, .87f, .91f), DataBook.Text("StepMenager.01", "Пропустить"), 45, SagaMenu.Cream);

        SagaMenu.Label(SagaMenu.Place(_text1.transform, .13f, .442f, .87f, .91f), "", 48, SagaMenu.Gold);
        _text1.enableAutoSizing = true;
        _text1.fontSizeMin = 29;
        _text1.fontSizeMax = 46;
        _text1.alignment = TextAlignmentOptions.Midline;
        _text1.textWrappingMode = TextWrappingModes.NoWrap;
        _action = SagaHud.Text(transform, "", 46);
        _action.name = "NextAction";
        _action.alignment = TextAlignmentOptions.Midline;
        _action.enableAutoSizing = true;
        _action.textWrappingMode = TextWrappingModes.NoWrap;
        _action.fontSizeMin = 29;
        _action.fontSizeMax = 46;
        SagaMenu.Place(_action.transform, .13f, .075f, .87f, .547f);
        _skip.transform.SetAsLastSibling();
    }

    public void Bind(UnityEngine.Events.UnityAction advance)
    {
        var button = SagaHud.Button(transform.parent, "ContinueStory", DataBook.Text("StepMenager.02", "Дальше"), 0, advance);
        SagaHud.Place(button.transform, .5f, 0, 420, 116, 0, 86);
        _next = button.gameObject.AddComponent<CanvasGroup>();
        _next.alpha = 0;
        _next.interactable = _next.blocksRaycasts = false;
    }

    public void Present(string title, string line, bool reading, Transform focus = null,
        float radius = 110f, bool hearts = false)
    {
        if (!_actions)
        {
            _actions = transform.parent.GetComponentInChildren<PlayerUIManager>()
                .transform.Find("Actions").GetComponent<CanvasGroup>();
            _health = transform.parent.Find("Health").GetComponent<CanvasGroup>();
        }
        IsSettled = false;
        _transition?.Kill();
        _next.interactable = _next.blocksRaycasts = false;
        _actions.interactable = _actions.blocksRaycasts = false;
        _shade.Focus(focus, radius, reading);
        if (hearts && _health.alpha == 0)
        {
            _health.DOFade(1, .32f).SetLink(gameObject);
        }
        _transition = DOTween.Sequence().SetLink(gameObject)
            .Append(_caption.DOFade(0, .13f))
            .Join(_next.DOFade(0, .12f))
            .Join(_actions.DOFade(0, .12f))
            .AppendCallback(() =>
            {
                _text1.text = title;
                _action.text = line;
                transform.localScale = Vector3.one * .95f;
                if (hearts)
                {
                    _health.transform.SetSiblingIndex(transform.GetSiblingIndex());
                    if (_health.alpha < 1f)
                    {
                        _health.transform.DOPunchScale(Vector3.one * .065f, .55f, 2).SetLink(gameObject);
                    }
                }
                else
                {
                    _health.transform.SetAsFirstSibling();
                }
            })
            .Append(_caption.DOFade(1, .25f))
            .Join(transform.DOScale(1, .27f).SetEase(Ease.OutCubic))
            .Join((reading ? _next : _actions).DOFade(1, .27f))
            .OnComplete(() =>
            {
                IsSettled = true;
                _next.interactable = _next.blocksRaycasts = reading;
                _actions.interactable = _actions.blocksRaycasts = !reading;
            });
    }

    public void RevealAttack(Button attack)
    {
        attack.gameObject.SetActive(true);
        var group = attack.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        attack.transform.localScale = Vector3.one * .5f;
        group.DOFade(1, .38f).SetDelay(.13f).SetLink(gameObject);
        attack.transform.DOScale(1, .38f).SetDelay(.13f).SetEase(Ease.OutBack).SetLink(gameObject);
    }
}
