using System.Collections;
using UnityEngine;

public class Stair : BaseBuilding
{
    public override void Interact()
    {
        if ((bool)BootStrap.GameInfoManager.GetProperty("newGame"))
        {
            return;
        }
        MainGameLoopMechanic.CanIter = false;
        BootStrap.EventBus.Raise(new GiveRewards());
        //StartCoroutine(GiveRewards());
    }

    IEnumerator GiveRewards()
    {

        yield return new WaitForSeconds(0.1f);
        BootStrap.EventBus.Raise(new GiveRewards());
    }
}
