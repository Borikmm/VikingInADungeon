using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class BossMotion : MonoBehaviour
{
    private readonly List<BossMark.Signal> _signals = new();
    private readonly List<BossMark.Signal> _trail = new();
    private readonly List<Vector3> _path = new();
    private BossBatch _body, _ground, _back, _front, _badges, _weapon, _shade;
    private BossAtlas _atlas;
    private DungeonBoss _boss;
    private int _floor, _armor, _armorLimit, _phase, _version, _previousArmor;
    private string _role, _warning, _action;
    private MapCell _aim, _destination, _impact;
    private float _clock, _prepared, _elapsed, _flip = 1;
    private bool _hidden, _miss;
    private Shot _shot;
    private bool IsLord => _floor == 100;
    private bool IsIce => _floor == 50;

    internal string Title => _role switch
    {
        "crown" => DataBook.Text("Boss.Crown", "Корона"),
        "axe" => DataBook.Text("Boss.Axe", "Секира"),
        _ when IsLord => DataBook.Text("DungeonBoss.02", "Владыка пламени"),
        _ when IsIce => DataBook.Text("DungeonBoss.01", "Ледяной ярл"),
        _ => DataBook.Text("EnemyAlmanac.26", "Страж подземелья")
    };

    internal static Sprite Portrait(int floor) => floor switch
    {
        50 => SagaArt.Slice("Lords", 50, new Rect(0, 0, 878, 887), 1774, 887),
        100 => SagaArt.Slice("Lords", 100, new Rect(878, 0, 896, 887), 1774, 887),
        _ => SagaArt.Actor(5)
    };

    internal static void Arena(Image background, Map map, int floor)
    {
        FireReport.Clear();
        FireHall.Set(background, map, floor);
    }

    internal static void Rock(MapCell cell, int variant, bool visible)
    {
        var old = cell.transform.Find("Glacier");
        if (!visible)
        {
            if (old)
            {
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            if (cell.TryGetComponent<BossMark>(out var marker)) marker.Refresh();
            return;
        }
        var view = old ? old.GetComponent<SpriteRenderer>() : new GameObject("Glacier").AddComponent<SpriteRenderer>();
        view.transform.SetParent(cell.transform, false);
        var rock = BossAtlas.Current["rock" + variant];
        SagaArt.Fit(view, rock.Sprite, rock.Width * BossAtlas.Unit, rock.Height * BossAtlas.Unit, 5);
        BossMark.On(cell);
    }

    internal static BossMotion Attach(DungeonBoss boss)
    {
        var motion = boss.gameObject.AddComponent<BossMotion>();
        motion.Init(boss);
        return motion;
    }

    private void Init(DungeonBoss boss)
    {
        _boss = boss;
        _floor = Campaign.CurrentFloor;
        _armorLimit = DungeonBoss.Setting("armor", 2, 4, 0);
        _atlas = BossAtlas.Current;
        var old = transform.Find("Saga");
        if (old) old.GetComponent<SpriteRenderer>().enabled = false;
        string effects = IsLord ? "Inferno" : "Impacts";
        _ground = new BossBatch(transform, "Danger", effects, 1);
        _shade = new BossBatch(transform, "FootShadow", IsLord ? "Actors" : "Impacts", 8);
        _back = new BossBatch(transform, "Wake", effects, 12);
        _body = new BossBatch(transform, "BossRig", "Actors", 40);
        _weapon = new BossBatch(transform, "FlyingAxe", "Actors", 90);
        _front = new BossBatch(transform, "Impacts", effects, 70);
        _badges = new BossBatch(transform, "Force", "Impacts", 89);
        if (boss.Map) Face(boss.Map.GetPlayerCell());
    }

    internal void Pose(int phase, int armor, string role = "")
    {
        _phase = phase;
        _previousArmor = _armor;
        _armor = armor;
        _role = role;
        if (IsLord)
        {
            if (FireHall.Current) FireHall.Current.Phase(phase);
            BootStrap.MusicManager.SiegePhase(phase);
        }
        Render();
    }

    internal void Warn(string clip, IEnumerable<MapCell> cells, int damage, bool restored = false, MapCell target = null)
    {
        var previous = _boss.ThisMapSell;
        foreach (var cell in cells)
        {
            if (!cell) continue;
            var from = previous ? previous.transform.position : transform.position;
            var delta = Screen(cell.transform.position - from);
            _signals.Add(BossMark.On(cell).Add(this, clip, damage, Mathf.Atan2(delta.y, delta.x)));
            if (clip == "ram") previous = cell;
        }
        if (clip != "echo" || _warning == null)
        {
            _warning = clip;
            _aim = target;
            _prepared = restored ? 10 : 0;
            Face(target);
            if (!restored) Sound(clip is "jump" or "chase" or "echo" or "rays" ? "Magic" : "BossArmor", .46f);
        }
        Render();
    }

    internal void Trail(IEnumerable<MapCell> cells)
    {
        Clear(_trail);
        foreach (var cell in cells)
            if (cell) _trail.Add(BossMark.On(cell).Add(this, "trail", 0, 0));
        Render();
    }

    private static void Clear(List<BossMark.Signal> list)
    {
        foreach (var signal in list)
            if (signal.Mark) signal.Mark.Remove(signal);
        list.Clear();
    }

    internal void ClearWarning()
    {
        Clear(_signals);
        _warning = null;
        _aim = null;
        Render();
    }

    private void Face(MapCell target)
    {
        if (!target) return;
        float dx = target.transform.position.x - transform.position.x;
        if (Mathf.Abs(dx) > .01f) _flip = dx > 0 ? -1 : 1;
    }

    private static Vector2 Screen(Vector3 delta) => new(delta.x / BossAtlas.Unit, -delta.y / BossAtlas.Unit);
    private Vector2 At(MapCell cell) => cell ? Screen(cell.transform.position - transform.position) : Vector2.zero;
    private static void Sound(string key, float volume) => BootStrap.MusicManager.PlaySound(key, volume);

    public void Cancel()
    {
        _version++;
        _action = null;
        _warning = null;
        _aim = _destination = _impact = null;
        Clear(_signals);
        Clear(_trail);
        Render();
    }

    private void OnDestroy()
    {
        _version++;
        Clear(_signals);
        Clear(_trail);
        _body?.Dispose();
        _weapon?.Dispose();
        _ground?.Dispose();
        _shade?.Dispose();
        _back?.Dispose();
        _front?.Dispose();
        _badges?.Dispose();
    }

    // Only the driver calls the logical contact. Pose sampling and GPU redraw are side-effect free.
    internal UniTask Die(bool final = true)
    {
        if (final && IsLord && FireHall.Current) FireHall.Current.Victory();
        return Play(final ? "death" : "spent");
    }

    internal async UniTask Play(string clip, MapCell target = null, Action contact = null)
    {
        if (!this || _hidden) return;
        int token = ++_version;
        _action = clip;
        _shot = Sequence(clip);
        _destination = target;
        _impact = clip is "ram" or "chase" or "jump" ? _aim : target;
        if (clip is not ("split" or "jump" or "chase")) Face(target);
        _miss = clip == "shield" && _boss.Map.GetPlayerCell() != target;
        bool travel = target && (clip is "step" or "ram" or "jump" or "chase") && !_boss.Rooted;
        _path.Clear();
        _path.Add(transform.position);
        if (clip == "ram") TraceRam(target);
        else if (travel) _path.Add(target.transform.position);
        var pace = BossClock.For(clip, IsIce, IsLord, _shot.Duration);
        float actionSeconds = 0f;
        _elapsed = 0;
        float last = -1;
        bool fired = false;
        while (this && token == _version)
        {
            if (travel && !fired) transform.position = PathAt(_elapsed / _shot.Contact);
            PlaySounds(last);
            if (!fired && _elapsed >= _shot.Contact)
            {
                fired = true;
                contact?.Invoke();
                if (!this || token != _version) return;
            }
            Render();
            if (_elapsed >= _shot.Duration) break;
            last = _elapsed;
            do
            {
                await UniTask.Yield(PlayerLoopTiming.Update);
                if (!this || token != _version) return;
            } while (Time.deltaTime <= 0);
            actionSeconds += Time.deltaTime;
            _elapsed = pace.Source(actionSeconds, _shot.Duration);
            // Shot.Contact is the difference of two authored float constants.
            if (_elapsed < _shot.Contact && _shot.Contact - _elapsed < .000001f)
                _elapsed = _shot.Contact;
        }
        if (!this || token != _version) return;
        _hidden = clip is "death" or "spent";
        _action = null;
        _destination = _impact = null;
        if (clip == "split") _warning = null;
        Render();
    }

    private void TraceRam(MapCell end)
    {
        bool stopped = end == _boss.ThisMapSell;
        _impact = null;
        foreach (var s in _signals)
        {
            if (!s.Mark || s.Clip != "ram") continue;
            if (stopped)
            {
                _impact = s.Cell;
                break;
            }
            _path.Add(s.Cell.transform.position);
            stopped = s.Cell == end;
        }
        if (!stopped && end) _path.Add(end.transform.position);
    }

    private Vector3 PathAt(float progress)
    {
        if (_path.Count < 2) return _path[0];
        float f = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress)) * (_path.Count - 1);
        int i = Mathf.Min((int)f, _path.Count - 2);
        return Vector3.Lerp(_path[i], _path[i + 1], f - i);
    }

    private void LateUpdate()
    {
        if (_hidden || Time.deltaTime <= 0) return;
        int previous = (int)(_clock * 30);
        _clock += Time.deltaTime;
        if (_action != null) return;
        bool rising = false;
        if (_warning != null)
        {
            var held = Sequence(_warning);
            rising = _prepared < held.Hold - held.Start;
            if (rising)
                _prepared += Time.deltaTime * BossClock.For(_warning, IsIce, IsLord).PrepareRate;
        }
        if (rising || (int)(_clock * 30) != previous) Render();
    }

    private void Render()
    {
        if (_body == null) return;
        _body.Clear();
        _ground.Clear();
        _shade.Clear();
        _front.Clear();
        _weapon.Clear();
        _back.Clear();
        _badges.Clear();
        if (!_hidden)
        {
            DrawMarks();
            Figure();
            if (_action != null) Impacts();
        }
        _body.Show();
        _ground.Show();
        _shade.Show();
        _front.Show();
        _weapon.Show();
        _back.Show();
        _badges.Show();
    }
}
