
using Cysharp.Threading.Tasks;

public abstract class PlayerModsManager
{
    public PlayerMode PlayerModeNow;

    public abstract void ChangeMode(PlayerMods mode);

    public abstract void RedrawModeAction();

    // Метод возвращает UniTask чтобы можно было реализовать ожидание. Тоесть пока топор не долетит, не скипать ход
    public abstract UniTask ModeNowAction(MapCell cell);


    public void InfinityAction()
    {
        if (PlayerModeNow != null)
            PlayerModeNow.InfinityAction();
    }
}
