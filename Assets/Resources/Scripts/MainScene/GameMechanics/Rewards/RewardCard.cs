using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class RewardCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
    IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _description;
    [SerializeField] private Image _image;
    [SerializeField] private Image _bg;

    private BaseReward _reward;
    private Button _button;
    private Image _cloth;
    private Image _fold;
    private Image _halo;
    private Image _rays;
    private Image _light;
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
    private bool _pressed;
    private bool _chosen;
    private BaseRewardsManager _panel;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.transition = Selectable.Transition.None;
        GetComponent<GridLayoutGroup>().enabled = false;
        _bg.type = Image.Type.Simple;
        // The root stays in the navigation grid. Only its non-interactive child moves.
        _bg.color = Color.clear;
        _visual = SagaMenu.Place(SagaMenu.Create(transform, "Visual"));
        _opacity = _visual.gameObject.AddComponent<CanvasGroup>();
        _opacity.blocksRaycasts = false;
        _cloth = Layer("Cloth");
        SagaMenu.Place(_cloth.transform);
        _image.raycastTarget = false;
        _image.preserveAspect = true;

        _fold = Layer("Fold");
        _halo = Layer("Halo");
        _rays = Layer("Rays");
        _light = Layer("Bloom", "light/bloom");
        _left = Layer("WingLeft");
        _right = Layer("WingRight");
        _medal = Layer("Medal");
        _image.transform.SetParent(_visual, false);
        _crop = SagaMenu.Create(_visual, "IllustrationMask");
        _crop.gameObject.AddComponent<RectMask2D>();
        _glow = RewardFire.Create(_crop, "Ring", DrawMedal);
        _rim = RewardFire.Create(_visual, "Sparks", DrawRim);
        _focus = RewardFire.Create(_visual, "FocusFrame", DrawOutline);
        _ornament = Layer("PathOrnament", "tier/path");
        _tier = Caption(_visual, "Rarity");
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
        _category = Caption(_visual, "Category");
        _ribbon = Layer("NameRibbon");
        _name.font = _description.font = _category.font;
        _name.transform.SetParent(_visual, false);
        _description.transform.SetParent(_visual, false);
        _effect = Caption(_visual, "Effect");
        _clock = Layer("Clock");
        _footer = Caption(_visual, "Duration");
        _choice = Layer("Select", "Select/normal");
        _shine = RewardFire.Create(_choice.transform, "Shine", DrawShine);
        _check = RewardArt.Part(_choice.transform, "Taken", "glyph/taken");
        _take = Caption(_choice.transform, "Choose");
        _take.color = AshArt.Ink;
    }

    private Image Layer(string id, string key = null) => RewardArt.Part(_visual, id, key);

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

        float width = _bg.rectTransform.rect.width;
        float mid = width / 2;
        bool compact = width > 450;
        bool narrow = width < 400;
        string tone = RewardArt.Material(card);
        _cloth.sprite = RewardArt.Get((compact ? "Compact/" : "Flag/") + tone);
        SagaSampling.SetIcon(_image, reward.Sprite);
        _image.useSpriteMesh = reward.Sprite == GuardianShield.Icon;

        Illustration(card, tone, width, compact, narrow);
        SetMotion(card, index, width, compact);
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
        note ??= card.IsPath ? string.Empty : DataBook.Text("VikingRewardsManager.02", "До конца забега");
        _footer.gameObject.SetActive(note.Length > 0);
        _clock.gameObject.SetActive(note.Length > 0);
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
            bool moreSpace = card.IsPath && note.Length == 0;
            Text(_description, AshArt.Mark(reward.Description), mid, moreSpace ? 478 : 461,
                width * .8f, moreSpace ? 142 : 106, narrow ? 22 : 23.5f, true);
            Put(_clock, width * .13f, 537, 23, 23);
            Text(_footer, note, mid + 13, 537, width * .72f, 42, 19, true);
            Put(_choice, mid, 594.5f, 248, 61);
            Put(_check, 44, 30.5f, 31, 31);
            Text(_take, DataBook.Text("RewardCard.01", "Выбрать"), 124, 30.5f, 177, 52, 28);
        }
    }

    private void Illustration(RunReward card, string tone, float width, bool compact, bool narrow)
    {
        _fold.gameObject.SetActive(!compact);
        _halo.gameObject.SetActive(!compact);
        _rays.gameObject.SetActive(!compact);
        _light.gameObject.SetActive(!compact);
        _medal.sprite = RewardArt.Get("Medal/" + tone);
        _left.sprite = _right.sprite = RewardArt.Get("Wing/" + tone);
        if (compact)
        {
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
            SagaSampling.SetIcon(_owner, common ? SagaArt.Slice("CommonTalent", 0, new Rect(0, 0, 256, 256), 256, 256)
                : HubArt.Portrait(owner, owner is HeroPath.Sniper or HeroPath.Scout, Expedition.Skin?.Tier ?? 0));
            Put(_seal, iconX, y, h, h);
            Put(_owner, h / 2, h / 2, h * .82f, h * .82f);
        }
        else
        {
            SagaSampling.SetIcon(_symbol, glyph == null ? card.Sprite : RewardArt.Get(glyph));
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
            string tier = RewardArt.Tier(card.Rarity);
            if (card.LegacyRank > 0) tier += " " + Feats.LegacyRank(card.LegacyRank);
            Text(_tier, tier, x + count * step / 2, y,
                compact ? 89 : 147, compact ? 22 : 31, compact ? 15 : narrow ? 19 : 22);
        }
    }

    private void Focus(bool active)
    {
        if (!_reward || _chosen || _muted)
        {
            return;
        }
        if (_focused != active)
        {
            if (active)
            {
                BootStrap.MusicManager.PlaySound("RewardFocus", oneSound: true);
            }
            _focused = active;
            _from = _lift;
            _changed = Time.time;
        }
        _focus.enabled = active;
        _choice.sprite = RewardArt.Get(!active ? "Select/normal" : _pressed ? "Select/press" : "Select/hover");
    }

    internal void Confirm(BaseReward reward)
    {
        _chosen = reward == _reward;
        _muted = !_chosen;
        _focused = _pressed = false;
        _lift = _from = 0;
        _focus.enabled = _chosen;
        _choice.sprite = RewardArt.Get(_chosen ? "Select/taken" : "Select/muted");
        _check.gameObject.SetActive(_chosen);
        if (_chosen)
        {
            _take.text = DataBook.Text("RewardCard.Taken", "Выбрано");
            _take.rectTransform.anchoredPosition += Vector2.right * 16;
        }
    }

    private void OnDisable()
    {
        if (_focus)
        {
            ResetMotion();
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
            Focus(_button.IsInteractable() && EventSystem.current &&
                EventSystem.current.currentSelectedGameObject == gameObject);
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
