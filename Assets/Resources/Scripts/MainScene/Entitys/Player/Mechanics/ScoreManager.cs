using TMPro;
using UnityEngine;

public class ScoreManager: MonoBehaviour, IEventReceiver<EnemyDead>
{

    [SerializeField] TMP_Text _stageScoreEnd;

    [SerializeField] TMP_Text _finallText;


    [SerializeField] TMP_Text _stageScoreMain;


    private int _colKilledEnemy = 0;



    private int _stage = 1;


    private GameObject _skipButton;

    public void ResetStage()
    {
        _stage = 1;

        var let = GetRomeLetter(_stage);

        _stageScoreEnd.text = let;
        _stageScoreMain.text = let;

    }

    public void Win()
    {
        _finallText.text = "You win! Great!";
    }

    public void Init(GameObject button)
    {
        _skipButton = button;
        var let = GetRomeLetter(_stage);

        _stageScoreEnd.text = let;
        _stageScoreMain.text = let;

        BootStrap.EventBus.Register(this);
    }

    private string GetRomeLetter(int number)
    {
        if (number < 1 || number > 3999)
            return "Invalid";

        string[] thousands = { "", "M", "MM", "MMM" };
        string[] hundreds = { "", "C", "CC", "CCC", "CD", "D", "DC", "DCC", "DCCC", "CM" };
        string[] tens = { "", "X", "XX", "XXX", "XL", "L", "LX", "LXX", "LXXX", "XC" };
        string[] units = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };

        string roman = thousands[number / 1000] +
                       hundreds[(number % 1000) / 100] +
                       tens[(number % 100) / 10] +
                       units[number % 10];

        return roman;
    }


    public void PlusStageScore()
    {
        _stage++;
        var letter = GetRomeLetter(_stage);
        if (letter == null)
        {
            letter = _stage.ToString();
        }

        _stageScoreEnd.text = letter.ToString();
        _stageScoreMain.text = letter.ToString();
    }

    public void PlusKill()
    {
        _colKilledEnemy++;
    }

    public void OnEvent(EnemyDead @event)
    {
        PlusKill();


        if (!AchievementsManager.Instance.CheckAchievement("Kill20"))
        {
            AchievementsManager.Instance.AddProgress("Kill20", 1);
        }
        else if (!AchievementsManager.Instance.CheckAchievement("Kill50"))
        {
            AchievementsManager.Instance.AddProgress("Kill50", 1);
        }
        else if (!AchievementsManager.Instance.CheckAchievement("Kill100"))
        {
            AchievementsManager.Instance.AddProgress("Kill100", 1);
        }

        if (AchievementsManager.Instance.CheckReward("SkipCycle"))
        {
            _skipButton.SetActive(true);
        }


    }
}

