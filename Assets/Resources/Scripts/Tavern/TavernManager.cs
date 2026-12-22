
using DG.Tweening;


public class TavernManager : MSManager
{
    protected async override void Start()
    {
        InitManagers();
        GenerateMap();

        _player = SpawnPlayer();

        Register();
        loop.InitPlayer(_player);
    }

    protected override void Register()
    {
        base.Register();
    }

    private void Finish()
    {
        DOTween.KillAll(); // Остановка всех анимаций
        BootStrap.GameInfoManager.ChangeProperty("newGame", false);
        AchievementsManager.Instance.AddProgress("Training", 1);
        BootStrap.LoadScene(1);
    }
}

