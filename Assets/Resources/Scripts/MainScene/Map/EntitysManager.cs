using UnityEngine;

/// <summary>
/// Класс для спавна обьектов
/// </summary>
public class EntitysManager : MonoBehaviour
{
    [SerializeField] private BaseEnemysFactory _enemysFactory;


    public Enemy CreateEnemy(EnemyType typeEnemy)
    {
        return _enemysFactory.Get(typeEnemy);
    }
}
