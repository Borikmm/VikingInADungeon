using UnityEngine;

public class PlayerArcher : Player
{
    private ArcherUIManager _archerUIManager;

    [SerializeField] private GameObject _arrowPrefub;
    [SerializeField] private float _arrowSpeed;


    [SerializeField] private Bow _bow;

    public override void Move(MapCell target)
    {
        //throw new System.NotImplementedException();
    }

    protected override void ChangeStartXP()
    {

    }

    protected override void InitModel()
    {
        _model = new ArcherModel();
    }

    protected override void InitModsManager()
    {
        _modsManager = new PlayerArcherModsManager(Map, this, _model, _archerUIManager, _arrowPrefub, _arrowSpeed);
    }

    protected override void InitUIManager()
    {
        _UIManager = _playerUI.GetComponent<ArcherUIManager>();

        _archerUIManager = (ArcherUIManager)_UIManager;

        _archerUIManager.Init(_bow);


        SetClicks();
        SetStartWeapon();
    }

    protected override void SetStartWeapon()
    {
        //throw new System.NotImplementedException();
    }

    /// <summary>
    /// Устанавливаем клики на UI buttons
    /// </summary>
    private void SetClicks()
    {
        // Meele
        _archerUIManager.MeeleAttackButton.onClick.AddListener(
        () =>
        {
            if (CanAction)
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.SwordAttack));
                _archerUIManager.SeeWeapon();
            }

        });

        // Range
        _archerUIManager.RangeAttackButton.onClick.AddListener(
        () =>
        {
            if (CanAction)
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.RangeAttack));
                _archerUIManager.SeeWeapon();
            }
        });
    }



}
