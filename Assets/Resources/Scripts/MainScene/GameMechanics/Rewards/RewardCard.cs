using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RewardCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
    IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _description;
    [SerializeField] private Image _image;
    [SerializeField] private Image _bg;

    private BaseReward _reward;
    private Button _button;
    private SagaFocus _focus;
    private Image _fold;
    private Image _halo;
    private Image _rays;
    private Image _light;
    private Image _sparks;
    private Image _medal;
    private Image _ornament;
    private readonly Image[] _stars = new Image[5];
    private Image _kind;
    private Image _typeIcon;
    private TMP_Text _kindName;
    private Image _scope;
    private Image _seal;
    private Image _owner;
    private Image _symbol;
    private Image _ribbon;
    private Image _clock;
    private Image _choice;
    private Image _check;
    private TMP_Text _tier;
    private TMP_Text _category;
    private TMP_Text _effect;
    private TMP_Text _footer;
    private TMP_Text _take;
    private Vector2 _home;
    private bool _pressed;
    private bool _chosen;
    private float _nextFrame;
    private BaseRewardsManager _panel;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.transition = Selectable.Transition.None;
        GetComponent<GridLayoutGroup>().enabled = false;
        _bg.type = Image.Type.Simple;
        _bg.color = Color.white;
        _image.raycastTarget = false;
        _image.preserveAspect = true;

        _fold = Layer("Fold");
        _halo = Layer("Halo");
        _rays = Layer("Rays");
        _light = Layer("Bloom", "light/bloom");
        _sparks = Layer("Sparks");
        _medal = Layer("Medal");
        _image.transform.SetAsLastSibling();
        _focus = SagaFocus.Create(transform);
        _focus.rectTransform.sizeDelta = new Vector2(10, 10);
        _focus.enabled = false;
        _ornament = Layer("PathOrnament", "tier/path");
        _tier = Caption(transform, "Rarity");
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i] = Layer("Star", "tier/star");
        }
        _kind = Layer("TalentLabel");
        _typeIcon = RewardArt.Part(_kind.transform, "Symbol", null);
        _kindName = Caption(_kind.transform, "Caption");
        _scope = Layer("TypeBand");
        _seal = Layer("TalentSeal", "label/portrait");
        _owner = RewardArt.Part(_seal.transform, "TalentOwner", null);
        _owner.preserveAspect = true;
        _symbol = Layer("CategoryIcon");
        _symbol.preserveAspect = true;
        _category = Caption(transform, "Category");
        _ribbon = Layer("NameRibbon");
        _name.font = _description.font = _category.font;
        _name.transform.SetAsLastSibling();
        _description.transform.SetAsLastSibling();
        _effect = Caption(transform, "Effect");
        _clock = Layer("Clock");
        _footer = Caption(transform, "Duration");
        _choice = Layer("Select", "Select/normal");
        _check = RewardArt.Part(_choice.transform, "Taken", "glyph/taken");
        _take = Caption(_choice.transform, "Choose");
        _take.color = AshArt.Ink;
    }

    private Image Layer(string id, string key = null) => RewardArt.Part(transform, id, key);

    private static TMP_Text Caption(Transform parent, string id) =>
        AshArt.Label(parent, id, "", 24, 0, 0, 1, 1, AshArt.Cream);

    private static void Put(Graphic graphic, float x, float y, float width, float height)
    {
        SagaHud.Place(graphic.transform, 0, 1, width, height, x, -y);
    }

    private static void Text(TMP_Text label, string value, float x, float y, float w, float h,
        float size, bool wrap = false)
    {
        Put(label, x, y, w, h);
        label.text = value;
        label.richText = true;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Midline;
        label.fontStyle = FontStyles.Normal;
        label.margin = Vector4.zero;
        label.lineSpacing = wrap ? -9 : 0;
        label.characterWidthAdjustment = 0;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        // TMP auto-sizing can cycle on <nobr> values followed by a line break. Measure wrapped text
        // against its actual box, keeping the footer and choice clear regardless of rank or path.
        label.enableAutoSizing = !wrap;
        label.fontSizeMin = 15;
        label.fontSizeMax = size;
        if (wrap)
        {
            label.fontSize = size;
            while (label.fontSize > 15)
            {
                var fit = label.GetPreferredValues(value, w, Mathf.Infinity);
                if (fit.y <= h && fit.x <= w + 1)
                {
                    break;
                }
                label.fontSize = Mathf.Max(15, label.fontSize - 1);
            }
        }
    }

    public void SetReward(BaseReward reward, int index = 0)
    {
        _reward = reward;
        var card = (RunReward)reward;
        _panel = GetComponentInParent<BaseRewardsManager>();
        _button.interactable = true;
        _home = _bg.rectTransform.anchoredPosition;
        _chosen = _pressed = false;
        _focus.color = SagaMenu.Gold;
        Focus(false);
        _check.gameObject.SetActive(false);

        float width = _bg.rectTransform.rect.width;
        float mid = width / 2;
        bool compact = width > 450;
        bool narrow = width < 400;
        _focus.Banner = !compact;
        string tone = RewardArt.Material(card);
        _bg.sprite = RewardArt.Get((compact ? "Compact/" : "Flag/") + tone);
        _image.sprite = reward.Sprite;
        SagaSampling.Apply(_image);
        _image.useSpriteMesh = reward.Sprite == GuardianShield.Icon;

        Illustration(card, tone, index, width, compact, narrow);
        Badges(card, mid, compact);
        Quality(card, mid, compact, narrow);

        _name.color = AshArt.Cream;
        _description.color = Color.white;
        _effect.color = AshArt.Gold;
        _footer.color = card.Warning == null ? AshArt.Gold : new Color32(255, 146, 122, 255);
        string note = card.Duration;
        if (!string.IsNullOrEmpty(card.Warning))
        {
            int divider = note?.IndexOf('·') ?? -1;
            string rank = divider > 0 ? note.Substring(0, divider).TrimEnd()
                : note != null && note.Contains("/") ? note : null;
            note = rank == null ? card.Warning : rank + " · " + card.Warning;
        }
        note ??= DataBook.Text("VikingRewardsManager.02", "До конца забега");
        _clock.sprite = RewardArt.Get(card.Warning != null ? "glyph/warn"
            : card.TalentOwner.HasValue && note.Contains("/") ? "glyph/rank" : "glyph/clock");
        _ribbon.gameObject.SetActive(!compact);

        if (compact)
        {
            Text(_name, reward.Name, 318.5f, 79, 287, 40, 31);
            Text(_effect, AshArt.Mark(card.Effect), 318.5f, 125, 287, 54, 23, true);
            Text(_description, AshArt.Mark(reward.Description), 243.5f, 198, 433, 80, 21.5f, true);
            Put(_clock, 34, 270, 22, 22);
            Text(_footer, note, 146, 270, 194, 58, 18, true);
            Put(_choice, 357.5f, 268.5f, 207, 51);
            Put(_check, 37, 25.5f, 26, 26);
            Text(_take, DataBook.Text("RewardCard.01", "Выбрать"), 103.5f, 25.5f, 161, 41, 23);
        }
        else
        {
            _ribbon.sprite = RewardArt.Get("Ribbon/" + tone);
            Put(_ribbon, mid, 307.5f, width * .92f, 61);
            Text(_name, reward.Name, mid, 307.5f, width * .79f, 57, narrow ? 33 : 40);
            Text(_effect, AshArt.Mark(card.Effect), mid, 373, width * .79f, 63, 28, true);
            Text(_description, AshArt.Mark(reward.Description), mid, 461, width * .8f, 106, narrow ? 22 : 23.5f, true);
            Put(_clock, width * .13f, 537, 23, 23);
            Text(_footer, note, mid + 13, 537, width * .72f, 42, 19, true);
            Put(_choice, mid, 594.5f, 248, 61);
            Put(_check, 44, 30.5f, 31, 31);
            Text(_take, DataBook.Text("RewardCard.01", "Выбрать"), 124, 30.5f, 177, 52, 28);
        }
    }

    private void Illustration(RunReward card, string tone, int index, float width, bool compact, bool narrow)
    {
        _fold.gameObject.SetActive(!compact);
        _halo.gameObject.SetActive(!compact);
        _rays.gameObject.SetActive(!compact);
        _light.gameObject.SetActive(!compact);
        _medal.gameObject.SetActive(!compact);
        _sparks.gameObject.SetActive(!compact);
        if (compact)
        {
            // The compact blank already includes the medal, divider and button.
            Put(_image, 95, 78.5f, 53.33f, 53.33f);
            return;
        }
        float mid = width / 2;
        _fold.sprite = RewardArt.Get("fold/" + tone);
        _halo.sprite = RewardArt.Get("halo/" + tone);
        _rays.sprite = RewardArt.Get("rays/" + tone);
        Put(_fold, mid, 156.5f, width * .92f, 265);
        Put(_rays, mid, 156.5f, width * .92f, 265);
        Put(_halo, mid, 166, width * .54f, 254);
        Put(_light, mid, 152, width * .54f, 252);
        int stars = (int)card.Rarity >= 3 ? 7 : 3;
        _sparks.sprite = RewardArt.Get($"sparks/{stars}-{index + 1}");
        Put(_sparks, mid, 156.5f, width * .92f, 265);
        _medal.sprite = RewardArt.Get("Medal/" + tone);
        Put(_medal, mid, 158, narrow ? 218 : 228, narrow ? 159.86f : 167.19f);
        float size = card.IsPath ? 111.72f : narrow ? 91.55f : 95.75f;
        Put(_image, mid, 158, size, size);
    }

    private void Badges(RunReward card, float mid, bool compact)
    {
        var (type, caption) = RewardArt.Kind(card);
        _kind.sprite = RewardArt.Get("Type/" + type);
        _typeIcon.sprite = RewardArt.Get("type/" + type);
        float w = compact ? 172 : 225;
        float h = compact ? 36 : 44;
        Put(_kind, compact ? 94.5f : mid, compact ? 13 : 19, w, h);
        Put(_typeIcon, w * .26f, h / 2, h * .61f, h * .61f);
        Text(_kindName, caption, w * .58f, h / 2, w * .48f, h * .8f, compact ? 18 : 23);
        var (name, color, glyph) = RewardArt.Category(card);
        _scope.sprite = RewardArt.Get("Scope/" + (card.IsPath ? RewardArt.Material(card) : color));
        bool talent = card.TalentOwner.HasValue;
        bool common = card.TalentOwner == HeroPath.None;
        w = compact ? talent && !common ? 210 : 173 : common ? 187 : talent ? 258 : 197;
        h = compact ? 37 : 45;
        float x = compact ? 318 : mid;
        float y = compact ? 35.5f : 249.5f;
        Put(_scope, x, y, w * 264 / 232, h);
        _seal.gameObject.SetActive(talent);
        _symbol.gameObject.SetActive(!talent);
        float iconX = x - w / 2 + h * .66f;
        if (card.TalentOwner is HeroPath owner)
        {
            _owner.sprite = common ? SagaArt.Slice("CommonTalent", 0, new Rect(0, 0, 256, 256), 256, 256)
                : HubArt.Portrait(owner, owner is HeroPath.Sniper or HeroPath.Scout, Expedition.Skin?.Tier ?? 0);
            Put(_seal, iconX, y, h, h);
            Put(_owner, h / 2, h / 2, h * .82f, h * .82f);
        }
        else
        {
            _symbol.sprite = glyph == null ? card.Sprite : RewardArt.Get(glyph);
            Put(_symbol, iconX, y, h * .7f, h * .7f);
        }
        Text(_category, name, x + h * .36f, y, w - h * 1.91f, h * .79f, compact ? 19 : 23);
    }

    private void Quality(RunReward card, float mid, bool compact, bool narrow)
    {
        _tier.gameObject.SetActive(!card.IsPath);
        _ornament.gameObject.SetActive(card.IsPath);
        Put(_ornament, mid, 63.5f, 164, 31);
        float x = compact ? 95 : mid;
        float y = compact ? 139 : 63;
        int count = card.IsPath ? 0 : (int)card.Rarity + 1;
        float step = compact ? 11 : 22;
        float group = count * step + (compact ? 92 : 151);
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i].gameObject.SetActive(i < count);
            Put(_stars[i], x - group / 2 + (i + .5f) * step, y, step, step);
        }
        if (!card.IsPath)
        {
            Text(_tier, RewardArt.Tier(card.Rarity), x + count * step / 2, y,
                compact ? 89 : 147, compact ? 22 : 31, compact ? 15 : narrow ? 19 : 22);
        }
    }

    private void Update()
    {
        if (!_reward || Time.time < _nextFrame || !_sparks.gameObject.activeSelf)
        {
            return;
        }
        _nextFrame = Time.time + 1f / 30;
        float pulse = .5f + .5f * Mathf.Sin(Time.time * 2.7f + transform.GetSiblingIndex());
        _sparks.color = new Color(1, 1, 1, .52f + .48f * pulse);
        _image.transform.localScale = Vector3.one * (1 + pulse * .035f);
    }

    private void Focus(bool active)
    {
        if (_chosen)
        {
            return;
        }
        _focus.enabled = active;
        _choice.sprite = RewardArt.Get(!active ? "Select/normal" : _pressed ? "Select/press" : "Select/hover");
        _bg.rectTransform.anchoredPosition = _home + Vector2.up * (!active ? 0 : _pressed ? -2 : 5);
        Tint(active ? _pressed ? 1.18f : 1.07f : 1);
    }

    private void Tint(float gain)
    {
        var color = new Color(gain, gain, gain, 1);
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            graphic.canvasRenderer.SetColor(color);
        }
    }

    internal void Confirm(BaseReward reward)
    {
        _chosen = reward == _reward;
        _focus.enabled = _chosen;
        _choice.sprite = RewardArt.Get(_chosen ? "Select/taken" : "Select/muted");
        _check.gameObject.SetActive(_chosen);
        _bg.rectTransform.anchoredPosition = _home + Vector2.up * (_chosen ? 3 : 0);
        Tint(_chosen ? 1 : .62f);
        if (_chosen)
        {
            _take.text = DataBook.Text("RewardCard.Taken", "Выбрано");
            _take.rectTransform.anchoredPosition += Vector2.right * 16;
            _focus.color = AshArt.Mint;
        }
    }

    private void OnDisable()
    {
        _pressed = false;
        if (_focus)
        {
            _focus.enabled = false;
            _bg.rectTransform.anchoredPosition = _home;
        }
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (_button.IsInteractable() && !data.dragging)
        {
            _button.Select();
        }
    }

    public void OnPointerExit(PointerEventData data)
    {
        _pressed = false;
        if (EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && _button.IsInteractable())
        {
            _pressed = true;
            _button.Select();
            Focus(true);
        }
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (_pressed)
        {
            _pressed = false;
            Focus(_button.IsInteractable());
        }
    }

    public void OnSelect(BaseEventData data) => Focus(_button.IsInteractable());
    public void OnDeselect(BaseEventData data) => Focus(false);

    // The prefab invokes this only on release over the same card or keyboard submission.
    public void MouseDown()
    {
        if (isActiveAndEnabled && _button.IsInteractable())
        {
            _panel.ConfirmChoice(_reward);
        }
    }
}
