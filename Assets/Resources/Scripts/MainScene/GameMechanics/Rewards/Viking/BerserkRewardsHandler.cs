
using System.Collections.Generic;

public class BerserkRewardsHandler : BaseRewardsHandler
{

    private Player player;

    public BerserkRewardsHandler(List<BaseLineReward> rewards, Player player) : base(rewards)
    {
        this.player = player;
    }

    public override void ProcessReward(BaseReward reward)
    {

        var berRe = ((BaseBerserkReward)reward);
        var id = berRe.IdReward;
        var name = berRe.IdName;

        if (reward is BerserkFirst ber0)
        {
            ber0.InitPlayer(player);
            OpenRewardsWithId(ber0.IdReward + 1);


        }

        else if (reward is BerserkKillerFirst ber1)
        {
            ber1.InitPlayer(player);
            OpenRewardsWithId(ber1.IdReward + 1);
            // Тут надо запретить танка

            // Закрываем награды справа класса, тоесть RageBar
            CloseRewardsWithId(ber1.IdReward);
        }

        else if(reward is BerserkTank1 tank1)
        {
            tank1.InitPlayer(player);

            // Закрываем награды справа класса, тоесть Killer
            CloseRewardsWithId(tank1.IdReward);

            OpenRewardsWithId(8);
        }

        else if (reward is BerserkTank2 tank2)
        {
            tank2.InitPlayer(player);
            OpenRewardsWithId(tank2.IdReward + 1);
        }

        else if (reward is BerserkTank3 tank3)
        {
            tank3.InitPlayer(player);

            OpenRewardsWithId(tank3.IdReward + 1);
        }

        else if (reward is BerserkTank4 tank4)
        {
            tank4.InitPlayer(player);

            CloseRewardsWithId(tank4.IdReward);

            OpenRewardsWithId(tank4.IdReward + 1);
        }

        else if (reward is BerserkTank5 tank5)
        {
            tank5.InitPlayer(player);

            CloseRewardsWithId(tank5.IdReward);

            OpenRewardsWithId(tank5.IdReward + 1);
        }

        else if (reward is BerserkTank6 tank6)
        {
            tank6.InitPlayer(player);
        }

        else if (reward is BerserkTank7 tank7)
        {
            tank7.InitPlayer(player);
        }


        else if (reward is BerserkKiller2 ber2)
        {
            ber2.InitPlayer(player);
            OpenRewardsWithId(ber2.IdReward + 1);
        }

        else if (reward is BerserkKiller3 ber3)
        {
            ber3.InitPlayer(player);
            OpenRewardsWithId(ber3.IdReward + 1);
        }

        else if (reward is BerserkKiller4 ber4)
        {
            ber4.InitPlayer(player);
            OpenRewardsWithId(ber4.IdReward + 1);

            // Закрываем награды справа класса, тоесть RageBar
            CloseRewardsWithId(ber4.IdReward);
        }

        else if (reward is BerserkKiller5 ber5)
        {
            ber5.InitPlayer(player);
        }

        else if (reward is BerserkKillerRageBar bar)
        {
            bar.InitPlayer(player);
            OpenRewardsWithId(7);
            // Закрываем награды слева класса, тоесть Kill timers
            CloseRewardsWithId(bar.IdReward);
        }

        else if (reward is BerserkKillerRageBar2 bar2)
        {
            bar2.InitPlayer(player);
        }




        reward.Action();



        if (berRe.Reload)
        {
            AccessRewards.Remove(berRe);
            AccessRewardsWithTimer[berRe] = berRe.WaitingTime;
            berRe.UnReloadThisReward();
        }


        if (!berRe.CanSuccess)
        {
            AccessRewards.Remove(berRe);
        }
    }
}

