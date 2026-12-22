using UnityEngine;

public sealed class FloorPickup : MonoBehaviour, IPlayerInteraction
{
    private MapCell _cell;
    private Player _player;
    private SpriteRenderer _view;
    public FloorObject Kind { get; private set; }

    internal void Init(MapCell cell, Player player, FloorObject kind)
    {
        _player = player;
        _cell = cell;
        _cell.Pickup = this;
        _view = new GameObject("Item").AddComponent<SpriteRenderer>();
        _view.transform.SetParent(transform, false);
        Show(kind);
    }

    private void Show(FloorObject kind)
    {
        Kind = kind;
        Sprite sprite = kind == FloorObject.Heart ? SagaArt.Item(8) : SagaArt.Landscape((int)kind);
        float width = kind == FloorObject.Crate ? 0.82f : 0.75f;
        SagaArt.Fit(_view, sprite, width, width * sprite.rect.height / sprite.rect.width, 4);
        // Leave the bottom edge clear of the helmet of a hero standing one row below.
        _view.transform.localPosition = Vector3.up * (kind == FloorObject.Crate ? 0.025f : 0.055f);
    }

    public void BreakCrate()
    {
        if (Kind != FloorObject.Crate || !_cell || _cell.Pickup != this)
        {
            return;
        }

        var progress = AchievementsManager.Instance;
        progress.AddProgress("BreakCrate", 1f);
        progress.AddProgress("Break10Crates", 1f);
        if (!progress.CheckReward("Loot"))
        {
            return;
        }

        BootStrap.MusicManager.PlaySound("Break");
        PickupEffect.Scatter(_cell, _view);
        int roll = Random.Range(0, RunBuild.HeartChanceDenominator);
        Show(_player.Build.CrateContents(roll, _player.XP < _player.MaxHealth));
    }

    public void Interact()
    {
        if (!_cell || _cell.Pickup != this || _cell.EntityInside != _player)
        {
            return;
        }
        BreakCrate();
        bool heart = Kind == FloorObject.Heart;
        bool accepted = heart ? _player.XP < _player.MaxHealth : _player.Build.TryStoreRune(Kind);
        if (!accepted)
        {
            // Both movement modes remove the item before calling Interact. Leave it for a later step.
            _cell.SetObjectInside(gameObject);
            PickupEffect.Label(_cell, _view.sprite, "Запас полон");
            return;
        }

        _cell.Pickup = null;
        _view.enabled = false;
        var progress = AchievementsManager.Instance;
        progress.AddProgress("FirstLoot", 1f);
        if (heart)
        {
            _player.Heal(1);
        }
        else
        {
            BootStrap.MusicManager.PlaySound("Pickup");
            progress.AddProgress(Kind == FloorObject.Power ? "Power5" : "Shield5", 1f);
        }
        _player.RefreshStatus();
        string title = heart ? "+1 жизнь" : Kind == FloorObject.Power ? "+2 к удару" : "+1 щит";
        PickupEffect.Label(_cell, _view.sprite, title);
        Destroy(gameObject);
    }
}
