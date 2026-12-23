public sealed class HostileRoger : Warrior
{
    protected override void InitEntity()
    {
        _spriteRenderer.sprite = Allies.Portrait(2);
        _spriteRenderer.flipX = true;
        base.InitEntity();
    }
}
