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
        _stageScoreMain.text =
            DataBook.Format("ScoreManager.01", $"ЭТАЖ <color=#FFD279><size=160%><b>{_stage}</b></size></color>");
    }

    public void Win()
    {
        _finallText.text = DataBook.Text("ScoreManager.02", "Победа!");
    }

    public void Init(GameObject button, int bossStage = 20)
    {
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
        DisplayStage();
        if (_stage == _bossStage || Campaign.IsBoss(_stage))
        {
            _stageScoreMain.text = _stage switch
            {
                50 => DataBook.Text("DungeonBoss.01", "Ледяной ярл"),
                100 => DataBook.Text("DungeonBoss.02", "Владыка пламени"),
                _ => DataBook.Text("ScoreManager.03", "Победи босса")
            };
        }
    }

    internal static int Bounty(int amount, bool rare, bool chandelier)
    {
        if (rare)
        {
            amount *= DataBook.Int("gold.rare", 2);
        }
        if (chandelier)
        {
            amount += DataBook.Int("gold.lamp", 10);
        }
        return amount;
    }

    public void OnEvent(EnemyDead @event)
    {
        var enemy = @event.Enemy;
        if (enemy.Type != EnemyType.warriorTutor)
        {
            int amount = enemy switch
            {
                DungeonBoss => DungeonBoss.Setting("gold", 65, 165, 350),
                ChainHound => DataBook.Int("hound.gold", 65),
                _ => EnemyRanks.Gold(enemy.Type, enemy.Rank)
            };
            if (enemy is not DungeonBoss)
            {
                amount = Bounty(amount, enemy.IsRare, enemy.Map && enemy.Map.Events?.LampTarget == enemy);
                Expedition.Collect(amount);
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

