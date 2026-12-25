using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class PlayerUIManager : MonoBehaviour
{
    [SerializeField] protected Image _nowWeaponImage;
    protected SpriteRenderer _currentWeapon;
    public Image WeaponNowSprite => _nowWeaponImage;
    public SpriteRenderer WeaponNow => _currentWeapon;

    private QuestPanel _quests;
    private DamageMedallion _damage;
    private Button _melee;
    private Image _meleeIcon;
    private Button _ranged;
    private Button _wait;
    private Button _move;
    private readonly SagaFocus[] _highlights = new SagaFocus[3];
    private Player _player;

    public void Arrange(Player player)
    {
        _player = player;
        if (this is ArcherUIManager archer)
        {
            _melee = archer.MeeleAttackButton;
            _ranged = archer.RangeAttackButton;
        }
        else if (this is VikingUIManager viking)
        {
            _melee = viking.MeeleAttackButton;
            _ranged = viking.RangeAttackButton;
        }

        var row = new GameObject("Actions", typeof(RectTransform)).AddComponent<HorizontalLayoutGroup>();
        row.transform.SetParent(transform, false);
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        row.spacing = 21;
        if (player.IsTutor)
        {
            var group = row.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
        }
        SagaHud.Place(row.transform, 0.5f, 0, 1400, 146, 0, 86);
        _move = SagaHud.Image(row.transform, "Step", SagaArt.Plate(0)).gameObject.AddComponent<Button>();
        _move.targetGraphic = _move.GetComponent<Image>();
        _move.onClick.AddListener(() =>
        {
            if (player.CanAction)
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
            }
        });
        ActionButton(row.transform, _move, 0, DataBook.Text("PlayerUIManager.01", "ШАГ"));
        ActionButton(row.transform, _melee, 1, player is PlayerArcher ? DataBook.Text("PlayerUIManager.02", "НОЖ") : DataBook.Text("PlayerUIManager.03", "УДАР"));
        ActionButton(row.transform, _ranged, 2, player is PlayerArcher ? DataBook.Text("PlayerUIManager.04", "ВЫСТРЕЛ") : DataBook.Text("PlayerUIManager.05", "БРОСОК"));
        if (!player.IsTutor)
        {
            var skip = transform.parent.Find("SkipCycle");
            if (skip)
            {
                _wait = skip.GetComponent<Button>();
                ActionButton(row.transform, _wait, 3, DataBook.Text("PlayerUIManager.06", "ЖДАТЬ"));
            }
        }
        foreach (Transform child in transform)
        {
            if (child != row.transform)
            {
                child.gameObject.SetActive(false);
            }
        }
        if (!player.IsTutor)
        {
            _quests = gameObject.AddComponent<QuestPanel>();
            _quests.Init(player);
            _damage = new DamageMedallion(transform);
        }
        Refresh(player);
        MarkSelection();
    }

    private void ActionButton(Transform parent, Button button, int index, string title)
    {
        button.transform.SetParent(parent, false);
        SagaHud.Place(button.transform, 0.5f, 0.5f, 292, 134);
        foreach (Transform child in button.transform)
        {
            child.gameObject.SetActive(false);
        }
        var image = button.GetComponent<Image>();
        image.sprite = SagaArt.Plate(index);
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f);
        colors.pressedColor = new Color(.8f, .8f, .8f);
        colors.disabledColor = new Color(.43f, .43f, .43f);
        button.colors = colors;

        int symbol = _player is PlayerArcher && (index == 1 || index == 2) ? index + 5 : index;
        var icon = SagaHud.Image(button.transform, "Icon", SagaArt.Symbol(symbol));
        icon.preserveAspect = true;
        if (button == _melee)
        {
            _meleeIcon = icon;
        }
        SagaHud.Place(icon.transform, .5f, .5f, 109, 102, -75);
        var label = SagaHud.Text(button.transform, title[0] + title.Substring(1).ToLowerInvariant(), 36);
        label.font = SagaHud.Readable;
        label.color = Color.white;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Midline;
        label.enableAutoSizing = true;
        label.fontSizeMin = 29;
        label.fontSizeMax = 36;
        SagaHud.Place(label.transform, .5f, .5f, 143, 76, 49);
        if (index < _highlights.Length)
        {
            var frame = SagaFocus.Create(button.transform);
            frame.rectTransform.sizeDelta = new Vector2(-14, -13);
            _highlights[index] = frame;
            frame.enabled = index == 0;
        }
    }

    public void Refresh(Player player)
    {
        if (!_ranged)
        {
            return;
        }
        bool archer = player is PlayerArcher;
        var build = player.Build;
        _ranged.interactable = archer ? build.CanShoot : player.Model.IsHaveWeapon;
        if (_quests)
        {
            if (!archer)
            {
                _meleeIcon.sprite = player.HasAxe ? SagaArt.Symbol(1) : DamageMedallion.Fist;
            }
            _quests.Refresh();
            _damage.Refresh(player, _melee.gameObject.activeSelf);
        }
    }

    public void MarkSelection()
    {
        if (!_player || !_move)
        {
            return;
        }
        _damage?.Refresh(_player, _melee.gameObject.activeSelf);
        var selected = _player.ModeNow;
        int index = selected is PlayerAttackMode ? 1 :
            selected is PlayerVikingRangeAttackMode or PlayeArcherRangeAttackMode ? 2 : 0;
        for (int i = 0; i < _highlights.Length; i++)
        {
            if (_highlights[i])
            {
                _highlights[i].enabled = i == index;
            }
        }
    }
}
