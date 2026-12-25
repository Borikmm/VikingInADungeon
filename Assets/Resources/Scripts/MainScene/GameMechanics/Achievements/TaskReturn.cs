using UnityEngine;

// The same page is also used from the title menu and from pause, which must stay paused.
internal sealed class TaskReturn : MonoBehaviour
{
    internal Player Hero;

    private void OnDisable()
    {
        if (Hero && Hero.gameObject.activeInHierarchy)
        {
            Hero = null;
            BootStrap.EventBus.Raise(new CanAction());
        }
    }
}
