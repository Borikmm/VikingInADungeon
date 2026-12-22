
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class VikingRewardsManager : BaseRewardsManager, IEventReceiver<NextLevel>
{
    public List<BaseLineReward> BerserlRewards = new List<BaseLineReward>();

    private List<BaseLineReward> StartBerserlRewards;

    public void OnEvent(NextLevel @event)
    {
        ChangeTimerRemainigRewards();
    }

    private void ChangeTimerRemainigRewards()
    {
        Dictionary<BaseLineReward, int> rewardsDict = new Dictionary<BaseLineReward, int>();

        foreach (var item in _rewardsHandler.AccessRewardsWithTimer)
        {
            if (item.Value == 0)
            {
                _rewardsHandler.AddRewardToAccessRewardList(item.Key);
                continue;
            }

            var value = item.Value - 1;


            rewardsDict.Add(item.Key, value);
        }

        _rewardsHandler.AccessRewardsWithTimer = rewardsDict;
    }


    public override void ResetRewards()
    {
        BerserlRewards = new List<BaseLineReward>(StartBerserlRewards);
        base.ResetRewards();


        InitHandlers();

    }

    public override void Init(Player player)
    {
        StartBerserlRewards = new List<BaseLineReward>(BerserlRewards);

        CheckArchivment();

        base.Init(player);

        BootStrap.EventBus.Register(this as IEventReceiver<NextLevel>);
    }

    /// <summary>
    /// Убираем все награды, которые не открыты
    /// </summary>
    private void CheckArchivment()
    {
        Debug.Log(BerserlRewards.Count);

        if (!AchievementsManager.Instance.CheckReward("Speed"))
        {
            CommonRewards = CommonRewards.Where(a => a.Name != "Скорость").ToList();
        }

        if (!AchievementsManager.Instance.CheckReward("KillerClass"))
        {
            BerserlRewards = BerserlRewards.Where(a => a.IdName != "KillerFirst").ToList();
        }
        else 
        {
            if (AchievementsManager.Instance.CheckReward("KillerClass2"))
            {
                BerserlRewards = BerserlRewards.Where(a => a.Name != "Rage!").ToList();
                BerserlRewards = BerserlRewards.Where(a => a.Name != "Pro Killer").ToList();
            }
        }

        if (!AchievementsManager.Instance.CheckReward("TankClass"))
        {
            Debug.Log(BerserlRewards.Count);
            Debug.Log("Убираю танка ");
            BerserlRewards = BerserlRewards.Where(a => a.IdName != "TankOpen").ToList();
            Debug.Log(BerserlRewards.Count);
        }
        else
        {
            if (!AchievementsManager.Instance.CheckReward("TankClass2"))
            {
                BerserlRewards = BerserlRewards.Where(a => a.Name != "Ежик").ToList();
                BerserlRewards = BerserlRewards.Where(a => a.Name != "БерсеркТанк").ToList();
            }
        }

    }

    protected override List<BaseReward> GetRewardsForSet()
    {
        List<BaseReward> list = new List<BaseReward>();

        int col_retry = 0;


        while (list.Count < _colReward)
        {
            // С n% берем берсерка или нет
            if (GetChance(45f))
            {
                var value = GetRandomValueFromList(_rewardsHandler.AccessRewards);
                if (value != null && !list.Contains(value))
                    list.Add(value);
                else
                {
                    //Debug.Log("В списке берсерка нет наград!");
                    col_retry++;

                    if (col_retry >= 100)
                    {
                        return list;
                    }
                }
            }
            else
            {
                var val = GetRandomBaseRewardWithRarity(CommonRewards);
                // Добавляем рандомное из общего списка наград
                if (val != null)
                {
                    list.Add(val);
                }
            }
        }
        Shuffle(list);
        return list;
    }

    protected override void InitHandlers()
    {
        _rewardsHandler = new BerserkRewardsHandler(BerserlRewards, _player);
    }
}

