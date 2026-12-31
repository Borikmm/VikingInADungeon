#if UNITY_EDITOR
using DG.Tweening;


public class TavernManager : MSManager
{
    protected override void Start()
    {
        InitManagers();
        GenerateMap();

        _player = SpawnPlayer();

        Register();
        loop.InitPlayer(_player);
    }

    private void Finish()
    {
        DOTween.KillAll(); // Остановка всех анимаций
        BootStrap.GameInfoManager.ChangeProperty("newGame", false);
        AchievementsManager.Instance.AddProgress("Training", 1);
        BootStrap.LoadScene(1);
    }
}
#endif
