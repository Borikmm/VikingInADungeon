
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RewardCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _description;
    [SerializeField] private Image _image;
    [SerializeField] private Image _bg;

    private BaseReward _reward;
    private Button _button;
    private SagaFocus _focus;
    private TMP_Text _category;
    private TMP_Text _effect;
    private TMP_Text _footer;
    private TMP_Text _take;
    private Image _talent;
    private TMP_Text _kind;
    private TMP_Text _tier;
    private Image _ribbon;
    private Image _seal;
    private Image _owner;
    private Image _halo;
    private readonly Image[] _sparks = new Image[8];
    private int _sparkCount;
    private float _nextFrame;
    private float _phase;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.transition = Selectable.Transition.None;
        GetComponent<GridLayoutGroup>().enabled = false;
        _bg.type = Image.Type.Simple;
        _bg.color = Color.white;
        _image.raycastTarget = false;
        _image.preserveAspect = true;
        SagaHud.Place(_image.transform, .5f, .5f, 146, 146, 0, 183);

        _name.font = SagaHud.Font;
        _name.color = new Color32(255, 242, 194, 255);
        Layout(_name, 404, 80, 72, 54);
        _tier = Caption(transform, "Rarity");
        SagaHud.Place(_tier.transform, .5f, .5f, 226, 40, 70, 277);
        _tier.fontSize = 29;
        _tier.enableAutoSizing = true;
        _tier.fontSizeMin = 23;
        _tier.fontSizeMax = 29;
        _seal = SagaHud.Image(transform, "TalentSeal", SagaArt.Plate(6));
        SagaHud.Place(_seal.transform, .5f, .5f, 96, 96, -205, 336);
        _owner = SagaHud.Image(_seal.transform, "TalentOwner", null);
        _owner.preserveAspect = true;
        SagaHud.Place(_owner.transform, .5f, .5f, 80, 80);
        _halo = SagaHud.Image(transform, "Halo", RewardArt.Halo);
        _halo.transform.SetSiblingIndex(_image.transform.GetSiblingIndex());
        SagaHud.Place(_halo.transform, .5f, .5f, 168, 111, 0, 201);
        for (int i = 0; i < _sparks.Length; i++)
        {
            _sparks[i] = SagaHud.Image(transform, "Gleam", RewardArt.Spark);
            SagaHud.Place(_sparks[i].transform, .5f, .5f, 39, 39);
        }
        _ribbon = SagaHud.Image(transform, "TypeBand", RewardArt.Ribbon);
        SagaHud.Place(_ribbon.transform, .5f, .5f, 274, 33, 0, 127);
        _category = Caption(transform, "Category");
        _category.color = new Color32(255, 249, 226, 255);
        _category.characterSpacing = 3;
        _effect = Caption(transform, "Effect");
        _description.font = SagaHud.Readable;
        _description.richText = true;
        _description.color = Color.white;
        _footer = Caption(transform, "Duration");
        Layout(_footer, 396, 44, -196, 31);

        _take = Caption(transform, "Choose");
        Layout(_take, 234, 48, -253, 34);
        _take.text = DataBook.Text("RewardCard.01", "Выбрать");
        _take.color = new Color32(57, 25, 6, 255);
        _focus = SagaFocus.Create(transform);
        _focus.Banner = true;
        _focus.enabled = false;
        _talent = SagaHud.Image(transform, "TalentLabel", SagaArt.Plate(4));
        SagaHud.Place(_talent.transform, .5f, .5f, 240, 52, 0, -316);
        _kind = Caption(_talent.transform, "Caption");
        Layout(_kind, 161, 42, 0, 34);
        _kind.color = SagaMenu.Gold;
        _seal.transform.SetAsLastSibling();
    }

    private static TMP_Text Caption(Transform parent, string name)
    {
        var label = SagaHud.Text(parent, "", 33);
        label.gameObject.name = name;
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        return label;
    }

    private static void Layout(TMP_Text label, float width, float height, float y, float size, bool wrap = false)
    {
        SagaHud.Place(label.transform, .5f, .5f, width, height, 0, y);
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
        label.margin = Vector4.zero;
        label.lineSpacing = 0;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 25;
        label.fontSizeMax = size;
    }

    public void SetReward(BaseReward reward)
    {
        SetFocus(false);
        _reward = reward;
        _image.sprite = reward.Sprite;
        _image.useSpriteMesh = reward.Sprite == GuardianShield.Icon;
        _name.text = reward.Name;
        _description.text = reward.Description;

        var card = reward as RunReward;
        bool talent = card?.TalentOwner != null;
        bool singleFloor = card?.Id is "ward" or "dash" or "strike";
        _seal.gameObject.SetActive(talent);
        _talent.gameObject.SetActive(talent || singleFloor);
        _kind.text = singleFloor ? DataBook.Text("RewardCard.Once", "Разовые")
            : DataBook.Text("RewardCard.Talent", "Талант");
        _description.fontStyle = talent || singleFloor ? FontStyles.Normal : FontStyles.Bold;
        if (card?.TalentOwner is HeroPath owner)
        {
            _owner.sprite = owner == HeroPath.None
                ? SagaArt.Slice("CommonTalent", 0, new Rect(0, 0, 256, 256), 256, 256)
                : HubArt.Portrait(owner, owner is HeroPath.Sniper or HeroPath.Scout, Expedition.Skin?.Tier ?? 0);
        }
        var (category, plate, accent) = (card?.Category ?? RewardCategory.Health) switch
        {
            RewardCategory.Treasure => (DataBook.Text("Temple.Coins", "Сокровища").ToUpperInvariant(), 4, new Color32(255, 222, 146, 255)),
            RewardCategory.Talent => (DataBook.Text("RewardCard.10", "ТАЛАНТ"), 4, new Color32(255, 222, 146, 255)),
            RewardCategory.Protection => (DataBook.Text("RewardCard.02", "ЗАЩИТА"), 2, new Color32(166, 230, 255, 255)),
            RewardCategory.Damage => (DataBook.Text("RewardCard.03", "УРОН"), 1, new Color32(255, 180, 140, 255)),
            RewardCategory.Health => (DataBook.Text("RewardCard.04", "ЗДОРОВЬЕ"), 3, new Color32(255, 197, 250, 255)),
            RewardCategory.Range => (DataBook.Text("RewardCard.05", "ДАЛЬНОСТЬ"), 0, new Color32(144, 255, 201, 255)),
            RewardCategory.Ally => (DataBook.Text("RewardCard.08", "ПОМОЩНИК"), 4, new Color32(255, 222, 146, 255)),
            RewardCategory.Arrows => (DataBook.Text("RewardCard.06", "СТРЕЛЫ"), 0, new Color32(144, 255, 201, 255)),
            _ => (DataBook.Text("RewardCard.07", "ЛОВКОСТЬ"), 0, new Color32(144, 255, 201, 255))
        };
        bool path = card && card.IsPath;
        _bg.sprite = path ? SagaArt.RewardPlate(plate) : RewardArt.Banner(reward.Rarity);
        _ribbon.gameObject.SetActive(!path);
        _tier.gameObject.SetActive(!path);
        if (!path)
        {
            _tier.text = RewardArt.Tier(reward.Rarity);
            _ribbon.color = card?.Category switch
            {
                RewardCategory.Protection => new Color32(16, 75, 156, 255),
                RewardCategory.Health => new Color32(178, 20, 54, 255),
                RewardCategory.Damage => new Color32(157, 60, 4, 255),
                RewardCategory.Ally => new Color32(104, 51, 125, 255),
                RewardCategory.Arrows => new Color32(107, 55, 169, 255),
                _ => new Color32(4, 102, 65, 255)
            };
        }
        Layout(_category, 263, path ? 45 : 36, path ? 277 : 128, path ? 33 : 27);
        SagaHud.Place(_image.transform, .5f, .5f, path ? 146 : 116, path ? 146 : 101, 0, path ? 183 : 201);
        _phase = plate * 1.4f;
        _sparkCount = path ? 0 : (int)reward.Rarity switch
        {
            4 => 8,
            3 => 6,
            2 => 3,
            _ => 1
        };
        _halo.gameObject.SetActive(_sparkCount >= 6);
        for (int i = 0; i < _sparks.Length; i++)
        {
            _sparks[i].gameObject.SetActive(i < _sparkCount);
        }
        AnimateIcon();
        if (card?.TalentOwner is HeroPath source)
        {
            // The crest stays above focus. Repeat ownership as a readable, colour-coded ribbon.
            category = source == HeroPath.None
                ? DataBook.Text("TreeView.20", "Общие").ToUpperInvariant()
                : PathGuide.PathName(source, source is HeroPath.Scout or HeroPath.Sniper).ToUpperInvariant();
            _ribbon.color = source switch
            {
                HeroPath.Berserker => new Color32(166, 39, 32, 255),
                HeroPath.Thrower => new Color32(21, 86, 163, 255),
                HeroPath.Guardian => new Color32(4, 102, 95, 255),
                HeroPath.Sniper => new Color32(102, 44, 147, 255),
                HeroPath.Scout => new Color32(49, 102, 31, 255),
                _ => new Color32(101, 69, 43, 255)
            };
        }
        _category.text = card ? category : "";
        _effect.color = accent;
        _effect.text = card?.Effect ?? "";
        bool skill = card != null && card.Id != null && card.Id.StartsWith("feat.", System.StringComparison.Ordinal);
        bool longEffect = skill || card?.Category == RewardCategory.Range;
        Layout(_effect, 390, longEffect ? 65 : 64, longEffect ? -11 : -7, longEffect ? 35 : 42, longEffect);
        Layout(_description, 396, longEffect ? 124 : 141, longEffect ? -111 : -104, 35, true);
        if (talent)
        {
            _description.fontSizeMin = 22;
        }
        _footer.text = card?.Warning ?? card?.Duration ?? "";
        _footer.color = card?.Warning != null
            ? new Color32(255, 145, 135, 255)
            : new Color32(255, 222, 146, 255);
    }

    private void Update()
    {
        if (_reward && Time.time >= _nextFrame)
        {
            _nextFrame = Time.time + 1f / 30;
            AnimateIcon();
        }
    }

    private void AnimateIcon()
    {
        float t = Time.time * 2.7f + _phase;
        bool radiant = _sparkCount >= 6;
        float pulse = .5f + .5f * Mathf.Sin(t);
        _image.transform.localScale = Vector3.one * (1 + (radiant ? .085f : .03f) * pulse);
        if (radiant)
        {
            _halo.transform.localScale = Vector3.one * (1 + pulse * .3f);
            _halo.color = new Color(1f, .84f, .6f, .32f - pulse * .19f);
        }
        for (int i = 0; i < _sparkCount; i++)
        {
            float phase = Mathf.Repeat(t * .22f + i * .38197f, 1);
            float strength = Mathf.Sin(phase * Mathf.PI);
            float x = (1 - 2 * (i % 2)) * (63 + i * 14 + 19 * Mathf.Sin(t * .7f + i));
            var rect = _sparks[i].rectTransform;
            rect.anchoredPosition = new Vector2(x, 163 + 71 * phase);
            rect.localScale = Vector3.one * (strength * (radiant ? 1f : .68f));
            rect.localRotation = Quaternion.Euler(0, 0, 90 * phase);
            _sparks[i].color = new Color(1, .95f, .72f, strength);
        }
    }

    private void SetFocus(bool active)
    {
        _focus.enabled = active;
        _take.transform.localScale = active ? Vector3.one * 1.07f : Vector3.one;
    }

    private void OnDisable()
    {
        SetFocus(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button.IsInteractable() && !eventData.dragging)
        {
            _button.Select();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && _button.IsInteractable())
        {
            _button.Select();
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetFocus(_button.IsInteractable());
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetFocus(false);
    }

    // The prefab invokes this from Button.onClick, after release on the same card.
    public void MouseDown()
    {
        if (isActiveAndEnabled && _button.IsInteractable())
        {
            BootStrap.EventBus.Raise(new PlayerChouseReward(_reward));
        }
    }
}
