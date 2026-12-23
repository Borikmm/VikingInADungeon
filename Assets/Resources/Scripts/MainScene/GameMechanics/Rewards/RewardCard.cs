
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
    private Image _take;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.transition = Selectable.Transition.None;
        GetComponent<GridLayoutGroup>().enabled = false;
        _bg.type = Image.Type.Simple;
        _bg.color = Color.white;
        _image.raycastTarget = false;
        _image.preserveAspect = true;
        SagaHud.Place(_image.transform, .5f, .5f, 162, 150, 0, 175);

        _name.font = SagaHud.Font;
        _name.color = new Color32(255, 242, 205, 255);
        Layout(_name, 410, 94, 65, 57);
        _category = Caption(transform, "Category");
        Layout(_category, 280, 45, 286, 33);
        _effect = Caption(transform, "Effect");
        _description.font = SagaHud.Readable;
        _description.fontStyle = FontStyles.Bold;
        _description.color = Color.white;
        _footer = Caption(transform, "Duration");
        Layout(_footer, 424, 44, -210, 31);

        _take = SagaHud.Image(transform, "Choose", SagaArt.Frame(3));
        SagaHud.Place(_take.transform, .5f, .5f, 288, 70, 0, -269);
        var prompt = Caption(_take.transform, "Prompt");
        Layout(prompt, 196, 48, 0, 33);
        prompt.text = "Выбрать";
        prompt.color = new Color32(57, 25, 6, 255);
        _focus = SagaFocus.Create(transform);
        _focus.enabled = false;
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
        var (category, plate, accent) = (card?.Category ?? RewardCategory.Health) switch
        {
            RewardCategory.Protection => ("ЗАЩИТА", 2, new Color32(147, 226, 255, 255)),
            RewardCategory.Damage => ("УРОН", 1, new Color32(255, 190, 132, 255)),
            RewardCategory.Health => ("ЗДОРОВЬЕ", 3, new Color32(255, 197, 250, 255)),
            RewardCategory.Range => ("ДАЛЬНОСТЬ", 0, new Color32(148, 255, 206, 255)),
            RewardCategory.Arrows => ("СТРЕЛЫ", 0, new Color32(148, 255, 206, 255)),
            _ => ("ЛОВКОСТЬ", 0, new Color32(148, 255, 206, 255))
        };
        _bg.sprite = SagaArt.RewardPlate(plate);
        _category.text = card ? category : "";
        _effect.color = accent;
        _effect.text = card?.Effect ?? "";
        bool longEffect = card?.Category == RewardCategory.Range;
        Layout(_effect, 424, longEffect ? 88 : 64, longEffect ? -24 : -11, longEffect ? 36 : 42, longEffect);
        Layout(_description, 424, 153, longEffect ? -151 : -115, 35, true);
        _footer.text = card?.Warning ?? card?.Duration ?? "";
        _footer.color = card?.Warning != null
            ? new Color32(255, 120, 115, 255)
            : new Color32(255, 222, 146, 255);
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

