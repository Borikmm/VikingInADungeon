using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class PlayerUIManager : MonoBehaviour
{
    [SerializeField] protected Image _nowWeaponImage;
    protected SpriteRenderer _currentWeapon;
    public Image WeaponNowSprite => _nowWeaponImage;
    public SpriteRenderer WeaponNow => _currentWeapon;

    private TMP_Text _status;
    private Button _melee;
    private Button _ranged;
    private Button _wait;
    private Button _move;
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
        row.spacing = 14;
        SagaHud.Place(row.transform, 0.5f, 0, 1400, 160, 0, 86);
        _move = SagaHud.Image(row.transform, "Step", SagaArt.Action(0)).gameObject.AddComponent<Button>();
        _move.targetGraphic = _move.GetComponent<Image>();
        _move.onClick.AddListener(() =>
        {
            if (player.CanAction)
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
            }
        });
        ActionButton(row.transform, _move, 0, "ШАГ");
        ActionButton(row.transform, _melee, 1, player is PlayerArcher ? "НОЖ" : "УДАР");
        ActionButton(row.transform, _ranged, 2, player is PlayerArcher ? "ВЫСТРЕЛ" : "БРОСОК");
        if (!player.IsTutor)
        {
            var skip = transform.parent.Find("SkipCycle");
            if (skip)
            {
                _wait = skip.GetComponent<Button>();
                ActionButton(row.transform, _wait, 3, "ЖДАТЬ");
            }
            var statusBackground = SagaHud.Image(transform, "Status", null);
            statusBackground.color = new Color32(3, 21, 21, 224);
            SagaHud.Place(statusBackground.transform, 1, 0.5f, 337, 211, -179, 0);
            _status = SagaHud.Text(statusBackground.transform, "", 34);
            SagaHud.Place(_status.transform, 0.5f, 0.5f, 320, 200);
            _status.textWrappingMode = TextWrappingModes.Normal;
            _status.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -3);
        }
        foreach (Transform child in transform)
        {
            if (child != row.transform && (!_status || child != _status.transform.parent))
            {
                child.gameObject.SetActive(false);
            }
        }
        Refresh(player);
    }

    private void ActionButton(Transform parent, Button button, int index, string title)
    {
        button.transform.SetParent(parent, false);
        SagaHud.Place(button.transform, 0.5f, 0.5f, 296, 156);
        foreach (Transform child in button.transform)
        {
            child.gameObject.SetActive(false);
        }
        var image = button.GetComponent<Image>();
        image.sprite = _player is PlayerArcher && (index == 1 || index == 2)
            ? SagaArt.ArcherAction(index) : SagaArt.Action(index);
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = ColorBlock.defaultColorBlock;
        var label = SagaHud.Text(button.transform, title, 34);
        SagaHud.Place(label.transform, 0.5f, 0.19f, 235, 47);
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
        if (!_status)
        {
            return;
        }
        string path = build.Path switch
        {
            HeroPath.Berserker => "Берсерк",
            HeroPath.Guardian => build.IsGuarding ? "Страж · блок" : "Страж",
            HeroPath.Thrower => "Метатель",
            HeroPath.Sniper => build.IsAiming ? "Снайпер · прицел" : "Снайпер",
            HeroPath.Scout => $"Следопыт · {build.Steps}/2",
            _ => archer ? "Лучник" : "Викинг"
        };
        string info = archer ? $"Стрелы  {build.Arrows} / 5" :
            !player.Model.IsHaveWeapon ? "Подбери топор" : $"Удар  {player.Model.HandDamage + build.DamageUpgrades}";
        if (archer && build.Arrows < RunBuild.Capacity)
        {
            info += "\nЖдать  +1 стрела";
        }
        if (!archer && build.Path == HeroPath.Thrower && !player.Model.IsHaveWeapon)
        {
            info = "Ждать, чтобы вернуть топор";
        }
        if (!archer && build.Path == HeroPath.None && _wait && _wait.gameObject.activeSelf &&
            !_ranged.gameObject.activeSelf)
        {
            info += "\nЖди, пока враг подойдёт";
        }
        if (MSManager.MapHollow)
        {
            info = "Нажми на лестницу";
        }
        _status.text = $"<color=#FFBD52>{path}</color>\n{info}";
    }

    public void MarkSelection()
    {
        if (!_player || !_move)
        {
            return;
        }
        var selected = _player.ModeNow;
        _move.image.color = selected is PlayerAttackMode or PlayerVikingRangeAttackMode or PlayeArcherRangeAttackMode
            ? new Color(0.8f, 0.83f, 0.86f) : Color.white;
        _melee.image.color = selected is PlayerAttackMode ? new Color(0.5f, 1, 0.65f) : Color.white;
        _ranged.image.color = selected is PlayerVikingRangeAttackMode or PlayeArcherRangeAttackMode
            ? new Color(0.5f, 1, 0.65f) : Color.white;
    }
}
