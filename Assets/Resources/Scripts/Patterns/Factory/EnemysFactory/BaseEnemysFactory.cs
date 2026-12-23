using Patterns.GameObjectFactory;
using UnityEngine;



[CreateAssetMenu(fileName = "BaseEnemysFactory", menuName = "MyAssets/Spawners/BaseEnemysFactory")]
public class BaseEnemysFactory : GameObjectFactory
{
    [SerializeField] private Warrior _warriorPrefub;
    [SerializeField] private TutorWarrior _warriorTutorPrefub;
    [SerializeField] private Archer _archerPrefub;
    [SerializeField] private Mag _magPrefub;
    [SerializeField] private DungeonBoss _bossPrefub;


    public Enemy Get(EnemyType enemyType)
    {
        switch (enemyType)
        {
            case EnemyType.warrior:
                return Get(_warriorPrefub);
            case EnemyType.tank:
                return new GameObject("Tank Skeleton").AddComponent<TankSkeleton>();
            case EnemyType.brute:
                return new GameObject("Skeleton Brute").AddComponent<Brute>();
            case EnemyType.killer:
                return new GameObject("Skeleton Assassin").AddComponent<Assassin>();
            case EnemyType.warriorTutor:
                return Get(_warriorTutorPrefub);
            case EnemyType.archer:
                return Get(_archerPrefub);
            case EnemyType.mag:
                return Get(_magPrefub);
            case EnemyType.Boss:
                return Get(_bossPrefub);
        }
        return null;
    }

    private T Get<T>(T prefub) where T : Enemy
    {
        return CreateGameObjectInstance(prefub);
    }
}
