using UnityEngine;
using UnityEngine.UI;

// Only the background is shaded. No particles or colliders are added to the playable cells.
internal sealed class ArenaLight : MonoBehaviour
{
    private Material _light;
    private Map _map;
    private DungeonBoss _boss;
    private int _health = -1;

    internal static void Set(Image background, Map map, int floor)
    {
        if (background.TryGetComponent<ArenaLight>(out var previous))
        {
            previous.enabled = false;
            background.material = null;
            Destroy(previous);
        }
        if (floor is not (20 or 50)) return;
        var shader = Resources.Load<Shader>("Shaders/Arena");
        if (!shader || !shader.isSupported) return;
        var lighting = background.gameObject.AddComponent<ArenaLight>();
        lighting._map = map;
        lighting._light = new Material(shader);
        lighting._light.SetFloat("_Ice", floor == 50 ? 1 : 0);
        lighting._light.SetFloat("_Entry", Time.timeSinceLevelLoad);
        background.material = lighting._light;
    }

    private void Start()
    {
        foreach (var actor in _map.entitiesOnMap)
            if (actor is DungeonBoss boss) _boss = boss;
    }

    private void LateUpdate()
    {
        int health = _boss ? _boss.XP : 0;
        if (_health == health) return;
        _health = health;
        if (health == 0) _light.SetFloat("_Victory", Time.timeSinceLevelLoad);
        else _light.SetFloat("_Phase", DungeonBoss.PhaseAt(health) switch
        {
            StagesBoss.Tank => 2,
            StagesBoss.Killer => 3,
            _ => 1
        });
    }

    private void OnDestroy()
    {
        if (_light) Destroy(_light);
    }
}
