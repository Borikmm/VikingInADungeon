
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Класс который занимается обработкой определенного BaseLineReward, тоесть класса наград
/// </summary>
public abstract class BaseRewardsHandler
{
    protected List<BaseLineReward> _rewards;

    // Тут не очень круто, т.к это ссылка, а ее можно поменять....

    /// <summary>
    /// Доступные награды этого обработчика. Тоесть все награды, которые игрок сейчас может увидеть в списке наград
    /// </summary>
    public List<BaseLineReward> AccessRewards;


    /// <summary>
    /// Доступные награды этого обработчика, но которым надо подождать state
    /// </summary>
    public Dictionary<BaseLineReward, int> AccessRewardsWithTimer;


    /// <summary>
    /// Словарь наград с их id для удобного доступа к ним
    /// </summary>
    protected Dictionary<int, List<BaseLineReward>> _rewardsDictionary;

    public BaseRewardsHandler(List<BaseLineReward> rewards)
    {
        _rewards = rewards;
        AccessRewards = new List<BaseLineReward>();
        AccessRewardsWithTimer = new();
        _rewardsDictionary = new();
        SetStartRewards();
    }

    /// <summary>
    /// Устанавливаем базовые награды в AccessRewards
    /// </summary>
    private void SetStartRewards()
    {
        foreach (var reward in _rewards)
        {
            // Добавляем все награды с первый id в список доступных для появления в списке наград
            if (reward.IdReward == 1)
            {
                AccessRewards.Add(reward);
            }

            // Добавляем в словарь для быстрого доступа ко всем наградам по их id
            if (!_rewardsDictionary.ContainsKey(reward.IdReward))
            {
                _rewardsDictionary[reward.IdReward] = new List<BaseLineReward>();
            }
            _rewardsDictionary[reward.IdReward].Add(reward);

        }




    }


    public void AddRewardToAccessRewardList(BaseLineReward reward)
    {
        if (!AccessRewards.Contains(reward))
        {
            AccessRewards.Add(reward);
        }
    }

    /// <summary>
    /// Делаем доступными (открываем) награды для тх доступа в списке наград
    /// </summary>
    /// <param name="id"></param>
    public void OpenRewardsWithId(int id)
    {
        if (_rewardsDictionary.ContainsKey(id))
        {

            foreach (var reward in _rewardsDictionary[id])
            {

                if (reward.WaitingTime > 0)
                {
                    AccessRewardsWithTimer.Add(reward, reward.WaitingTime);
                }
                else
                {
                    AccessRewards.Add(reward);
                }
            }


            
        }
        else
        {
            Debug.Log("Id передается не так в handler!");
        }
    }

    public void CloseRewardsWithId(int id)
    {
        AccessRewards.RemoveAll(reward => reward.IdReward == id);
    }


    public abstract void ProcessReward(BaseReward reward);
}

