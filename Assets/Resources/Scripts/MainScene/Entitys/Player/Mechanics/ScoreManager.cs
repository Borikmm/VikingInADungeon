using TMPro;
using UnityEngine;

public class ScoreManager: MonoBehaviour, IEventReceiver<EnemyDead>
{

    [SerializeField] TMP_Text _stageScoreEnd;

    [SerializeField] TMP_Text _finallText;


    [SerializeField] TMP_Text _stageScoreMain;


    private int _stage = 1;
    private int _bossStage;
    private GameObject _skipButton;

    public void ResetStage()
    {
        _stage = 1;
        DisplayStage();
    }

    private void DisplayStage()
    {
        _stageScoreEnd.text = _stage.ToString();
        _stageScoreMain.text = $"ЭТАЖ <color=#FFD279><size=160%><b>{_stage}</b></size></color>";
    }

    public void Win()
    {
        _finallText.text = "Победа!";
    }

    public void Init(GameObject button, int bossStage = 20)
    {
        _bossStage = bossStage;
        _skipButton = button;
        DisplayStage();
        BootStrap.EventBus.Register(this);
    }

    public void PlusStageScore()
    {
        _stage++;
        DisplayStage();
        if (_stage == _bossStage)
        {
            _stageScoreMain.text = "Победи босса";
        }
    }

    public void OnEvent(EnemyDead @event)
    {
        if (@event.Enemy is DungeonBoss)
        {
            DisplayStage();
        }

        var achievements = AchievementsManager.Instance;
        achievements.AddProgress("FirstBlood", 1);
        achievements.AddProgress("Kill20", 1);
        achievements.AddProgress("Kill50", 1);
        achievements.AddProgress("Kill100", 1);
        if (@event.Enemy is Archer)
        {
            achievements.AddProgress("Kill25Archers", 1);
        }

        if (AchievementsManager.Instance.CheckReward("SkipCycle"))
        {
            _skipButton.SetActive(true);
        }


    }
}

