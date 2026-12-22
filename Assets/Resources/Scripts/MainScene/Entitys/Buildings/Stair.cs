using System.Collections;
using UnityEngine;

public class Stair : BaseBuilding
{
    private void Start()
    {
        SagaArt.Fit(GetComponent<SpriteRenderer>(), SagaArt.Item(2), 0.82f, 0.79f, 12);
    }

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
