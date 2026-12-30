using TMPro;
using UnityEngine;

public class ScoreManager: MonoBehaviour, IEventReceiver<EnemyDead>
{

    [SerializeField] TMP_Text _stageScoreEnd;

    [SerializeField] TMP_Text _finallText;


    [SerializeField] TMP_Text _stageScoreMain;


    private ForgeFloor _floor;
    private int _stage = 1;
    private int _bossStage;
    private GameObject _skipButton;

    public void ResetStage()
    {
        _stage = 1;
        DisplayStage();
    }

    private void DisplayStage(bool boss = false)
    {
        _stageScoreEnd.text = DataBook.Text("SagaHud.08", "Этаж") + " " + _stage;
        _floor.Display(_stage, boss);
    }

    public void Win()
    {
        _finallText.text = DataBook.Text("ScoreManager.02", "Победа!");
    }

    public void Init(GameObject button, int bossStage = 20)
    {
        _floor = new ForgeFloor(_stageScoreMain);
        _bossStage = bossStage;
        _stage = Campaign.CurrentFloor;
        _skipButton = button;
        ShowGoal();
        BootStrap.EventBus.Register(this);
    }

    public void PlusStageScore()
    {
        _stage++;
        ShowGoal();
    }

    private void ShowGoal()
    {
        bool boss = _stage == _bossStage || Campaign.IsBoss(_stage);
        DisplayStage(boss);
        if (boss)
        {
            _stageScoreMain.text = _stage switch
            {
                50 => DataBook.Text("DungeonBoss.01", "Ледяной ярл"),
                100 => DataBook.Text("DungeonBoss.02", "Владыка пламени"),
                _ => DataBook.Text("ScoreManager.03", "Победи босса")
            };
        }
    }

    public void OnEvent(EnemyDead @event)
    {
        var enemy = @event.Enemy;
        if (enemy is DungeonBoss { IsFinalDeath: false }) return;
        if (enemy.Type != EnemyType.warriorTutor)
        {
            BootStrap.GameInfoManager.Pack.Stats.Kill(enemy);
            int amount = enemy switch
            {
                DungeonBoss => DungeonBoss.Setting("gold", 65, 165, 350),
                ChainHound => DataBook.Int("hound.gold", 65),
                _ => EnemyRanks.Gold(enemy.Type, enemy.Rank)
            };
            if (enemy is not DungeonBoss)
            {
                amount = BootStrap.GameInfoManager.Pack.CreditEnemy(amount, enemy.IsRare,
                    enemy.Map && enemy.Map.Events?.LampTarget == enemy);
                Expedition.Save();
            }
            CombatFloat.Coin(enemy, amount);
        }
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
