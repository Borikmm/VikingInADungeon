
/// <summary>
/// Класс обертка для достижения. Содержит само достижение и открыто ли оно
/// </summary>
public class AchievementDataHelper
{
    public AchievementData value;

    // Скрытое ли это достижение
    public bool isHidden;

    public AchievementDataHelper(AchievementData value, bool see)
    {
        this.value = value;
        isHidden = see;
    }
}
