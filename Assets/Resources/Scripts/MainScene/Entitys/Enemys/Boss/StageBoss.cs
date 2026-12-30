using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class StageBoss : MonoBehaviour
{
    protected DungeonBoss Boss;
    internal void Init(DungeonBoss boss) => Boss = boss;
    public abstract UniTask Action();
}
