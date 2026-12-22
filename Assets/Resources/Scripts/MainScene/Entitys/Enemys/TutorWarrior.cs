
using Cysharp.Threading.Tasks;
using UnityEngine;

public class TutorWarrior : Warrior
{

    public async override UniTask Action()
    {
        if (!_isDeadOnNextIter)
            await MoveEnemyTowardsPlayer(Map.GetPlayerCell());

        CheckDistanceToPlayer();
    }

    private void CheckDistanceToPlayer()
    {
        var playerCell = Map.GetPlayerCell();
        var player = playerCell.EntityInside;
        float distanceToPlayerFromHere = Vector3.Distance(ThisMapSell.transform.position, playerCell.transform.position);
        if (distanceToPlayerFromHere <= 1.2f)
        {
            BootStrap.EventBus.Raise(new TutorEnemyClosest());
            return;
        }
    }

}

