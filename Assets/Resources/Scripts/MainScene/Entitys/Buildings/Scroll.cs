public class Scroll : BaseBuilding
{
    public override void Interact()
    {
        AchievementsManager.Instance.AddProgress("RewardScroll", 1);
        Destroy(gameObject);
    }
}

