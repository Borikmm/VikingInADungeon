using UnityEngine;

public sealed class FloorPickup : MonoBehaviour, IPlayerInteraction
{
    private MapCell _cell;
    private Player _player;
    private SpriteRenderer _view;
    private FloorPickup _partner;
    private GameObject _flame;

    internal bool IsRune => Kind is FloorObject.Power or FloorObject.Shield;
    internal bool Linked => _partner;
    internal MapCell PartnerCell => _partner ? _partner._cell : null;
    internal bool Available => IsRune && _cell && _cell.Pickup == this &&
        (Kind == FloorObject.Power ? _player.Build.StrikeRunes : _player.Build.ShieldRunes) < RunBuild.RuneCapacity;

    internal void Link(FloorPickup other, bool preserveKinds = false)
    {
        _partner = other;
        other._partner = this;
        bool shield = preserveKinds ? Kind == FloorObject.Shield :
            Allies.Distance(_cell, _player.ThisMapSell) < Allies.Distance(other._cell, _player.ThisMapSell);
        MarkPlate(shield);
        other.MarkPlate(!shield);
    }

    private void MarkPlate(bool shield)
    {
        Kind = shield ? FloorObject.Shield : FloorObject.Power;
        _view.sprite = HubArt.Rune(shield ? 2 : 1);
        _flame = FieldArt.Flame(transform);
    }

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
        Sprite sprite = kind switch
        {
            FloorObject.Heart => SagaArt.Item(8),
            FloorObject.Crate => SagaArt.Landscape(0),
            _ => HubArt.Rune(kind == FloorObject.Power ? 1 : 2)
        };
        float width = kind == FloorObject.Crate ? 0.82f : 0.85f;
        SagaArt.Fit(_view, sprite, width, width * sprite.rect.height / sprite.rect.width, 4);
        // Leave the bottom edge clear of the helmet of a hero standing one row below.
        _view.transform.localPosition = Vector3.up * (kind == FloorObject.Crate ? 0.025f : -0.024f);
        if (kind == FloorObject.Power || kind == FloorObject.Shield)
        {
            HubArt.Shine(_view);
            var glow = _cell.PulseTile("Rune glow", new Color(1f, .12f, .10f, .27f), .72f);
            glow.transform.SetParent(transform, true);
        }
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
        BattleSkills.Crate(_player, _cell);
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
        _player.Map.Events?.SteppedOnPickup();
        Collect(false);
    }

    internal bool Collect(bool remote)
    {
        if (remote && !Available)
        {
            return false;
        }
        bool heart = Kind == FloorObject.Heart;
        bool accepted = heart ? _player.XP < _player.MaxHealth : _player.Build.TryStoreRune(Kind);
        if (!accepted)
        {
            // Both movement modes remove the item before calling Interact. Leave it for a later step.
            if (!_cell.ContainsObjects.Contains(gameObject))
            {
                _cell.SetObjectInside(gameObject);
            }
            PickupEffect.Label(_cell, _view.sprite, DataBook.Text("FloorPickup.01", "Запас полон"));
            return false;
        }

        if (_partner)
        {
            if (Temple.KeepsTwinRune)
            {
                // Leave an ordinary, independent rune. The next checkpoint must not recreate the pair.
                _partner._partner = null;
                Destroy(_partner._flame);
                _partner = null;
            }
            else
            {
                _partner.Remove();
            }
        }
        Remove();
        var progress = AchievementsManager.Instance;
        progress.AddProgress("FirstLoot", 1f);
        if (heart)
        {
            _player.Heal(1);
        }
        else
        {
            BootStrap.MusicManager.PlaySound("Pickup");
            if (!_player.IsTutor)
            {
                BootStrap.GameInfoManager.Pack.Journey.RunesGathered++;
                BootStrap.GameInfoManager.Pack.Stats.Runes++;
            }
            BattleSkills.Collected(_player);
            progress.AddProgress(Kind == FloorObject.Power ? "Power5" : "Shield5", 1f);
        }
        _player.RefreshStatus();
        string title = heart ? DataBook.Text("FloorPickup.02", "+1 жизнь") : Kind == FloorObject.Power ? DataBook.Format("FloorPickup.03", $"+{RunBuild.RuneDamage} к удару") : DataBook.Format("FloorPickup.04", $"+{RunBuild.RuneShield} щит");
        PickupEffect.Label(_cell, _view.sprite, title);
        return true;
    }

    private void Remove()
    {
        _cell.Pickup = null;
        _cell.RemoveObjectInside(gameObject);
        if (_cell.Hollow && !_player.Map.Model.WisdomCells.Contains((_cell.X, _cell.Y)))
        {
            _player.Map.Model.WisdomCells.Add((_cell.X, _cell.Y));
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
