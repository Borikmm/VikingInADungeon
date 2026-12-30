using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GuideIllustration;

// Only presentation. All positions and effects belong to the page, even when opened from the hub.
internal sealed class TalentScene
{
    private readonly RectTransform _board;
    private readonly RectTransform _hero;
    private readonly RectTransform _axe;
    private readonly Image[] _tiles;
    private readonly Vector2 _origin;
    private readonly Vector2 _step;
    private readonly bool _bounce;
    private readonly int _power;
    private readonly int _rank;
    private Action<float> _animate;

    internal static void Draw(RectTransform board, HeroPath path, Feat? feat, PathTalent? slot, int rank, string text)
    {
        int power = feat.HasValue ? Feats.Power(feat.Value, rank) : 0;
        int length = feat switch
        {
            Feat.Roll or Feat.Gather => power > 1 ? 4 : 3,
            Feat.Push => rank >= 3 ? 4 : 3,
            Feat.Barrel or Feat.Chips or Feat.Bounce or Feat.Pin or Feat.ReturnHit or Feat.Hook or Feat.Thor => 4,
            _ => path == HeroPath.Scout || feat == Feat.Chase ? 4 : 3
        };
        var scene = new TalentScene(board, length, path, rank, power, feat == Feat.Bounce);
        if (feat.HasValue)
        {
            scene.Skill(feat.Value);
        }
        else
        {
            scene.Path(path, slot);
        }

        var labels = text.Split('\n', 2);
        Label("ConditionLabel", labels[0], -237, SagaMenu.Cream);
        Label("OutcomeLabel", labels.Length > 1 ? labels[1] : "", 237, new Color32(116, 244, 224, 255));
        Loop(board, 4.5f, time => scene._animate(time));

        void Label(string name, string content, int x, Color color)
        {
            var label = SagaHud.Text(board, content, 32);
            label.name = name;
            LessonCard.Readable(label, 32);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.color = color;
            SagaHud.Place(label.transform, .5f, .5f, 452, 90, x, -112);
        }
    }

    private TalentScene(RectTransform board, int length, HeroPath path, int rank, int power, bool bounce)
    {
        _board = board;
        _bounce = bounce;
        _power = power;
        _rank = rank;
        _step = length == 4 ? new Vector2(117, -40) : new Vector2(138, -49);
        _origin = new Vector2(79, 30) - _step * ((length - 1) * .5f);
        _tiles = new Image[length];
        for (int i = 0; i < length; i++)
        {
            var point = Cell(i);
            var tile = SagaHud.Image(board, "Hex", SagaArt.Item(0));
            SagaHud.Place(tile.transform, .5f, .5f, _step.x * 1.36f, -_step.y * 2.08f, point.x, point.y);
            _tiles[i] = tile;
        }
        bool archer = path is HeroPath.Scout or HeroPath.Sniper;
        _hero = Picture(board, "Fighter", archer ? SagaArt.Actor(1) : SagaArt.Viking(path), At(0), 129);
        _animate = _ => _hero.anchoredPosition = At(0);
        if (!archer)
        {
            var hand = GuideIllustration.Palm(path, 129) + GuideIllustration.Handle(69);
            _axe = Picture(_hero, "Weapon", SagaArt.Item(3), hand, 69);
        }
    }

    private Vector2 Cell(int i)
    {
        // The extra target stands off the line of the throw, unlike Split.
        var point = _origin + _step * i;
        if (_bounce && i == 3)
        {
            point.y -= 2 * _step.y;
        }
        return point;
    }
    private Vector2 At(int i) => Cell(i) + Vector2.up * 19;
    private static float Phase(float time, float start, float duration = .48f) =>
        Mathf.SmoothStep(0, 1, (time - start) / duration);

    private RectTransform Enemy(int i, bool ranged = false)
    {
        _tiles[i].color = new Color32(255, 117, 97, 255);
        return Picture(_board, "Target", SagaArt.Actor(ranged ? 3 : 2), At(i), 112);
    }

    private void Walk(int to, float start, bool roll = false, int from = 0)
    {
        var tile = _tiles[to];
        tile.name = "Landing";
        _animate += t =>
        {
            tile.color = t >= start - .96f ? HubUi.Mint : Color.white;
            if (t < start && !roll)
            {
                return;
            }
            float p = Phase(t, start, roll ? .78f : .52f);
            _hero.anchoredPosition = Vector2.Lerp(At(from), At(to), p) + Vector2.up * ((roll ? 304 : 52) * p * (1 - p));
            if (roll)
            {
                _hero.localRotation = Quaternion.Euler(0, 0, -360 * p);
            }
        };
    }

    private void Command(int index, Vector2? target = null, Feat? skill = null)
    {
        var point = new Vector2(-325, 36);
        var button = SagaHud.Image(_board, "Command", SagaArt.Plate(index)).rectTransform;
        SagaHud.Place(button, .5f, .5f, 253, 112, point.x, point.y);
        var icon = skill == Feat.Push ? FieldArt.Push : skill.HasValue ? Feats.Icon(skill.Value) : SagaArt.Symbol(index);
        Picture(button, "Icon", icon, new Vector2(-66, 0), 78);
        var title = skill.HasValue ? Feats.Name(skill.Value) : index switch
        {
            0 => DataBook.Text("PlayerUIManager.01", "ШАГ"),
            1 => DataBook.Text("PlayerUIManager.03", "УДАР"),
            2 => DataBook.Text("PlayerUIManager.05", "БРОСОК"),
            _ => DataBook.Text("PlayerUIManager.06", "ЖДАТЬ")
        };
        var label = SagaHud.Text(button, title, 32);
        LessonCard.Readable(label, 32);
        SagaHud.Place(label.transform, .5f, .5f, 137, 64, 41);
        var frame = SagaFocus.Create(button);
        var pointer = LessonCursor.Draw(_board);
        _animate += t =>
        {
            frame.enabled = t >= .65f && t < 1.87f;
            pointer.gameObject.SetActive(t < (target.HasValue ? 1.83f : .92f));
            if (t < .92f)
            {
                pointer.Press(point + Vector2.down * 62, point, Phase(t, .08f, .8f));
            }
            else
            {
                pointer.Press(point, target ?? point, Phase(t, .94f, .84f));
            }
        };
    }

    private void Mark(int i, string value, float start, Sprite icon = null, float end = 4.5f)
    {
        var badge = SagaHud.Image(_board, "Result", SagaArt.Plate(4)).rectTransform;
        var point = new Vector2(Cell(i).x + 60, Mathf.Min(136, Cell(i).y + 111));
        SagaHud.Place(badge, .5f, .5f, icon ? 145 : 110, 60, point.x, point.y);
        if (icon)
        {
            Picture(badge, "Sign", icon, Vector2.left * 35, 42);
        }
        var label = SagaHud.Text(badge, value, 36);
        LessonCard.Readable(label, 36);
        label.color = SagaMenu.Gold;
        SagaHud.Place(label.transform, .5f, .5f, icon ? 73 : 82, 48, icon ? 21 : 0);
        _animate += t =>
        {
            badge.localScale = Vector3.one * (t < end ? Phase(t, start, .18f) : 0);
        };
    }

    private void Hit(RectTransform target, float time, bool killed = false)
    {
        var flash = Picture(_board, "Impact", DeathArt.Spark, target.anchoredPosition, 138);
        _animate += t =>
        {
            float impact = Mathf.Sin(Mathf.PI * Phase(t, time - .13f, .39f));
            flash.anchoredPosition = target.anchoredPosition;
            flash.localScale = Vector3.one * impact;
            target.localScale = Vector3.one * (1 - .18f * impact) * (killed ? 1 - Phase(t, time + .1f, .24f) : 1);
        };
    }

    private void Swing(float time, int from = 0)
    {
        _animate += t =>
        {
            float swing = Phase(t, time - .42f, .29f) - Phase(t, time - .13f, .22f);
            _axe.localRotation = Quaternion.Euler(0, 0, 88 * swing - 48 * Mathf.Sin(Mathf.PI * Phase(t, time - .14f, .43f)));
            if (from == 0 || t >= time - .42f)
            {
                _hero.anchoredPosition = At(from) + Vector2.right * (26 * Mathf.Sin(Mathf.PI * Phase(t, time - .22f, .51f)));
            }
        };
    }

    private void Incoming(RectTransform foe, float time)
    {
        var from = foe.anchoredPosition;
        _animate += t =>
        {
            if (t >= time - .3f && t < time + .3f)
            {
                foe.anchoredPosition = Vector2.Lerp(from, At(0), .49f * Mathf.Sin(Mathf.PI * Phase(t, time - .3f, .6f)));
            }
            else if (t >= time + .3f || time < 2)
            {
                foe.anchoredPosition = from;
            }
        };
        Hit(_hero, time);
    }

    private void Flight(int to, bool returning = false, bool arrow = false)
    {
        var from = arrow ? _hero.anchoredPosition + Vector2.right * 57 : At(0) + _axe.anchoredPosition;
        var end = At(to);
        var item = Picture(_board, arrow ? "Arrow" : "ThrownAxe", SagaArt.Item(arrow ? 6 : 3), from, arrow ? 97 : 76);
        _animate += t =>
        {
            float p = Phase(t, returning ? 1.2f : 1.78f, returning ? 1.28f : .64f);
            if (arrow)
            {
                from = _hero.anchoredPosition + Vector2.right * 57;
                item.gameObject.SetActive(p > 0 && p < 1);
            }
            else
            {
                _axe.gameObject.SetActive(returning ? p == 1 : p == 0);
                item.gameObject.SetActive(returning ? p < 1 : p > 0);
            }
            item.anchoredPosition = Vector2.Lerp(from, end, returning ? 1 - p : p) +
                Vector2.up * (145 * p * (1 - p) - (returning || arrow ? 0 : 42 * Phase(t, 2.42f, .22f)));
            item.localRotation = Quaternion.Euler(0, 0, arrow ? -19 : -720 * p);
        };
    }

    private void Skill(Feat feat)
    {
        switch (feat)
        {
            case Feat.Giant:
            case Feat.Hunger:
                Swing(2.1f);
                Hit(Enemy(1), 2.1f, true);
                Mark(0, "+" + Math.Min(_power, Feats.Cap(feat, _rank)), 2.42f,
                    feat == Feat.Giant ? SagaArt.Item(8) : SagaArt.Symbol(1));
                Command(1, At(1));
                break;
            case Feat.Call:
                var disc = Picture(_board, "Shield", GuardianShield.Icon, Cell(2), 75);
                Swing(2.1f);
                Hit(Enemy(1), 2.1f, true);
                _animate += t =>
                {
                    float lift = Phase(t, 2.25f, .8f);
                    disc.anchoredPosition = Vector2.Lerp(Cell(2), At(0), lift) + Vector2.up * (200 * lift * (1 - lift));
                    disc.localScale = Vector3.one * (1 - Phase(t, 3.03f, .16f));
                };
                Mark(0, "+" + (1 + _power), 3.08f, GuardianShield.Icon);
                Command(1, At(1));
                break;
            case Feat.Lure:
                Enemy(2, true);
                var lure = Picture(_board, "Shield", GuardianShield.Icon, At(1), 80);
                var arrow = Picture(_board, "Arrow", SagaArt.Item(6), At(2), 86);
                arrow.localRotation = Quaternion.Euler(0, 0, 161);
                _animate += t =>
                {
                    float drop = Phase(t, .35f, .77f);
                    lure.anchoredPosition = Vector2.Lerp(At(0), At(1), drop) + Vector2.up * (168 * drop * (1 - drop));
                    float shot = Phase(t, 1.73f, .74f);
                    arrow.gameObject.SetActive(shot > 0 && shot < 1);
                    arrow.anchoredPosition = Vector2.Lerp(At(2), At(1), shot);
                };
                Hit(lure, 2.47f);
                Mark(0, "−0", 2.6f, SagaArt.Item(8));
                break;
            case Feat.Roll:
                int landing = _tiles.Length - 1;
                for (int i = 1; i < landing; i++)
                {
                    Enemy(i, _rank >= 2 && i == landing - 1);
                }
                if (_rank >= 2) Mark(landing - 1, "−1", 2.61f, HubArt.Star);
                Walk(landing, 1.83f, true);
                _hero.SetAsLastSibling();
                Command(0, Cell(landing));
                break;
            case Feat.Gather:
            case Feat.Retreat:
            case Feat.Skin:
                bool shield = feat == Feat.Skin;
                int source = feat == Feat.Gather ? _tiles.Length - 1 : 1;
                var pickup = Picture(_board, "Pickup", shield ? GuardianShield.Icon : HubArt.Rune(1), Cell(source), 77);
                Walk(1, 1.83f);
                _animate += t =>
                {
                    float collect = Phase(t, 2.25f);
                    pickup.anchoredPosition = Vector2.Lerp(Cell(source), At(1), collect);
                    pickup.localScale = Vector3.one * (1 - collect);
                };
                if (feat == Feat.Gather && _rank == 3 && source == 3)
                {
                    var gatherCrate = Picture(_board, "Crate", SagaArt.Landscape(0), Cell(2), 86);
                    var drop = Picture(_board, "Drop", HubArt.Rune(2), Cell(2), 77);
                    Hit(gatherCrate, 2.76f, true);
                    _animate += t =>
                    {
                        float collect = Phase(t, 3.19f);
                        drop.anchoredPosition = Vector2.Lerp(Cell(2), At(1), collect);
                        drop.localScale = Vector3.one * Phase(t, 2.92f, .18f) * (1 - collect);
                    };
                    Mark(1, "+1", 2.65f, HubArt.Rune(1), 3.5f);
                    Mark(1, "+1", 3.56f, HubArt.Rune(2));
                }
                else if (feat == Feat.Retreat)
                {
                    Walk(2, 3.34f, from: 1);
                }
                else
                {
                    Mark(1, shield ? "+" + _power : "+1", 2.65f, shield ? RewardArt.Armor : HubArt.Rune(1));
                }
                Command(0, Cell(1));
                break;
            case Feat.Disarm:
                Walk(1, 1.83f);
                Enemy(2, true);
                Mark(2, "×", 2.4f, SagaArt.Symbol(7));
                Command(0, Cell(1));
                break;
            case Feat.Intercept:
                var approaching = Enemy(2);
                _animate += t => approaching.anchoredPosition = Vector2.Lerp(At(2), At(1), Phase(t, .73f, .8f));
                Hit(approaching, 1.56f);
                Mark(1, "−" + _power, 1.56f, SagaArt.Item(8));
                break;
            case Feat.Push:
                var pushed = Enemy(1);
                int finish = _tiles.Length - 1;
                _animate += t => pushed.anchoredPosition = Vector2.Lerp(At(1), At(finish), Phase(t, 1.8f, .67f));
                Hit(pushed, 1.84f);
                if (_power != 0)
                {
                    Mark(finish, "−" + (_power < 0 ? 3 : _power), 2.5f, SagaArt.Item(8));
                }
                Command(1, At(1), Feat.Push);
                break;
            case Feat.Thor:
                Command(1, At(3), Feat.Thor);
                Hit(Enemy(3), 1.9f, true);
                Mark(3, "−" + _power, 1.9f, Feats.Icon(Feat.Thor));
                break;
            case Feat.CheatDeath:
                Incoming(Enemy(1), 1.2f);
                Hit(_hero, 1.23f);
                Mark(0, "1", 0, SagaArt.Item(8), 1.2f);
                Mark(0, _rank == 1 ? _power.ToString() : _power + "%", 1.3f, Feats.Icon(Feat.CheatDeath));
                break;
            case Feat.Barrel:
                var barrel = Picture(_board, "Barrel", FieldArt.Barrel, At(1), 91);
                Swing(2.1f);
                _animate += t =>
                {
                    float p = Phase(t, 2.1f, .87f);
                    barrel.anchoredPosition = Vector2.Lerp(At(1), At(3), p);
                    barrel.localRotation = Quaternion.Euler(0, 0, -580 * p);
                    barrel.localScale = Vector3.one * (1 - Phase(t, 2.94f, .2f));
                };
                Hit(Enemy(3), 2.97f);
                Mark(3, "−" + _power, 3, SagaArt.Item(8));
                Command(1, At(1));
                break;
            case Feat.Hook:
            case Feat.ReturnHit:
                if (feat == Feat.Hook)
                {
                    var rune = Picture(_board, "Rune", HubArt.Rune(1), Cell(3), 66);
                    _animate += t =>
                    {
                        rune.anchoredPosition = Vector2.Lerp(Cell(3), At(0), Phase(t, 1.2f, 1.28f));
                        rune.localScale = Vector3.one * (1 - Phase(t, 2.42f, .23f));
                    };
                    Mark(0, "+1", 2.53f, HubArt.Rune(1));
                }
                else
                {
                    Hit(Enemy(1), 2);
                    Enemy(2);
                    Mark(1, "−" + _power, 2, SagaArt.Item(8));
                }
                Flight(3, returning: true);
                Command(3);
                break;
            case Feat.Rest:
                Enemy(2);
                Command(3);
                Mark(0, "+" + _power, 1.2f, RewardArt.Armor);
                break;
            case Feat.Pin:
            case Feat.Chips:
            case Feat.Bounce:
                bool crate = feat == Feat.Chips;
                Hit(crate ? Picture(_board, "Crate", SagaArt.Landscape(0), At(2), 87) : Enemy(2), 2.41f, crate);
                Flight(2);
                if (feat == Feat.Pin)
                {
                    Mark(2, "×", 2.6f, SagaArt.Symbol(0));
                    if (_power > 1)
                    {
                        Enemy(3);
                        Mark(3, "×", 2.8f, SagaArt.Symbol(0));
                    }
                }
                else
                {
                    Hit(Enemy(3), 2.84f);
                    Mark(3, "−" + _power, 2.84f, SagaArt.Item(8));
                    if (crate)
                    {
                        Hit(Enemy(1), 2.84f);
                        Mark(1, "−" + _power, 2.84f, SagaArt.Item(8));
                    }
                }
                Command(2, At(2));
                break;
            case Feat.Press:
            case Feat.Overflow:
            case Feat.Crowd:
                Pair(feat);
                break;
            case Feat.Wall:
            case Feat.Finish:
            case Feat.Pierce:
            case Feat.Stock:
            case Feat.Chase:
            case Feat.Split:
                Strike(feat);
                break;
            case Feat.Breath:
            case Feat.Cover:
            case Feat.Charge:
            case Feat.Grit:
            case Feat.Thorns:
            case Feat.Dent:
            case Feat.Chime:
                Defend(feat);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(feat));
        }
    }

    private void Strike(Feat feat)
    {
        if (feat == Feat.Wall)
        {
            Picture(_board, "Wall", SagaArt.Landscape(3), At(2), 128);
        }
        if (feat is Feat.Pierce or Feat.Finish or Feat.Split)
        {
            Mark(1, feat == Feat.Pierce ? "3/3" : "1/3", 0, SagaArt.Item(8), 2.05f);
        }
        var target = feat == Feat.Stock ? Picture(_board, "Crate", SagaArt.Landscape(0), At(1), 89) : Enemy(1);
        Swing(2.11f);
        Hit(target, 2.11f, feat is Feat.Split or Feat.Stock or Feat.Chase);
        switch (feat)
        {
            case Feat.Split:
                Hit(Enemy(2), 2.55f);
                Mark(2, "−" + _power, 2.55f, SagaArt.Item(8));
                break;
            case Feat.Stock:
                Mark(0, "+" + _power, 2.34f, RewardArt.Armor);
                break;
            case Feat.Chase:
                Enemy(3);
                Walk(1, 3.12f);
                break;
            default:
                Mark(1, "+" + _power, 2.11f, SagaArt.Symbol(1));
                break;
        }
        Command(1, At(1));
    }

    private void Pair(Feat feat)
    {
        // The second target stands on the other hex adjacent to both the hero and the first target.
        var first = Enemy(1);
        var point = Cell(1) - Vector2.up * (2 * _step.y);
        var tile = SagaHud.Image(_board, "SecondHex", SagaArt.Item(0));
        tile.transform.SetAsFirstSibling();
        tile.color = _tiles[1].color;
        SagaHud.Place(tile.transform, .5f, .5f, _step.x * 1.36f, -_step.y * 2.08f, point.x, point.y);
        var other = Picture(_board, "SecondTarget", SagaArt.Actor(2), point + Vector2.up * 19, 112);
        other.SetSiblingIndex(_hero.GetSiblingIndex());
        if (feat == Feat.Crowd)
        {
            Incoming(first, 1.53f);
            int incoming = DataBook.Int("berserker.penalty", 2);
            Mark(0, "−" + Math.Max(0, incoming - _power), 1.57f, SagaArt.Item(8));
            return;
        }
        Swing(2.1f);
        Hit(other, 2.05f, true);
        Hit(first, 2.18f, feat == Feat.Overflow);
        if (feat == Feat.Press)
        {
            Hit(first, 2.86f);
            Mark(1, "−" + (_rank == 4 ? 5 : _power), 2.89f, SagaArt.Item(8));
            if (_rank == 4) Mark(1, "−5", 2.17f, SagaArt.Item(8), 2.83f);
            if (_rank == 3) Mark(1, "−1", 3.55f, HubArt.Star);
        }
        else
        {
            Mark(0, "3/3", 2.24f, SagaArt.Item(8), 3.05f);
            Mark(0, "+" + _power, 3.05f, RewardArt.Armor);
        }
        Command(1, At(1));
    }

    private void Defend(Feat feat)
    {
        var foe = Enemy(1);
        Incoming(foe, 1.2f);
        bool shield = feat is Feat.Thorns or Feat.Dent;
        bool ward = feat is Feat.Chime or Feat.Cover or Feat.Charge;
        const int loss = 1; // The Grit example starts with one red heart actually lost.
        Mark(0, shield ? "1" : "−" + loss, shield ? 0 : 1.12f,
            shield ? GuardianShield.Icon : ward ? RewardArt.Armor : SagaArt.Item(8), 2.22f);
        switch (feat)
        {
            case Feat.Breath:
                Mark(0, "+" + _power, 2.22f, RewardArt.Armor);
                break;
            case Feat.Cover:
                Incoming(foe, 2.95f);
                Mark(0, "−" + _power, 2.88f, SagaArt.Symbol(1));
                break;
            case Feat.Chime:
            case Feat.Thorns:
                Hit(foe, 2.08f);
                Mark(1, "−" + (_power + (feat == Feat.Chime ? RunBuild.Counter : 0)), 2.1f, SagaArt.Item(8));
                break;
            default:
                Swing(2.78f);
                Hit(foe, 2.78f);
                Mark(1, "+" + (feat == Feat.Grit ? Math.Min(Feats.Cap(feat, _rank), _power) : _power), 2.78f, SagaArt.Symbol(1));
                break;
        }
    }

    private void Path(HeroPath path, PathTalent? slot)
    {
        bool support = slot == PathTalent.Support;
        switch (path)
        {
            case HeroPath.Berserker:
                if (support)
                {
                    var foe = Enemy(1);
                    Incoming(foe, 1.18f);
                    int incoming = DataBook.Int("berserker.penalty", 2);
                    Mark(0, "−" + Math.Max(0, incoming - RunBuild.GuardReduction(_rank)), 1.22f, RewardArt.Armor);
                }
                else
                {
                    var foe = Enemy(2);
                    _animate += t => foe.anchoredPosition = Vector2.Lerp(At(2), At(1), Phase(t, .88f));
                    Mark(0, "!", .38f, TalentArt.Get("fury"), 1.32f);
                    if (_rank == 4) Mark(1, "−1", 1.38f, HubArt.Star, 2.36f);
                    Swing(2.7f);
                    Hit(foe, 2.7f);
                }
                break;
            case HeroPath.Guardian:
                var attacker = Enemy(1);
                Incoming(attacker, 1.25f);
                if (support)
                {
                    Mark(0, RunBuild.ShieldUses.ToString(), 0, GuardianShield.Icon, 1.32f);
                    Mark(0, (RunBuild.ShieldUses - 1).ToString(), 1.32f, GuardianShield.Icon);
                }
                else
                {
                    Mark(0, "−1", 1.25f, SagaArt.Item(8), 2.36f);
                    Hit(attacker, 2.1f);
                    Mark(1, "−" + (RunBuild.Counter + _rank * RunBuild.ReturnBonus), 2.1f, SagaArt.Item(8));
                }
                break;
            case HeroPath.Sniper when support:
                Enemy(2);
                Command(3);
                Mark(0, "+" + (RunBuild.WaitArrows + _rank), 1.17f, SagaArt.Item(6));
                break;
            case HeroPath.Sniper:
            case HeroPath.Scout when !support:
                bool scout = path == HeroPath.Scout;
                int target = scout ? 3 : 2;
                if (scout)
                {
                    Walk(1, 1.07f);
                    Command(0);
                }
                else
                {
                    Mark(0, "×" + _rank * RunBuild.AimCharges, 0, SagaArt.Symbol(7), 1.92f);
                }
                Flight(target, arrow: true);
                Hit(Enemy(target), 2.41f);
                Mark(target, "+" + (scout ? _rank * RunBuild.ScoutBonus : RunBuild.AimDamage), 2.41f, SagaArt.Symbol(7));
                break;
            case HeroPath.Scout:
                Enemy(3);
                Walk(1, 1.83f);
                if (_rank > 1)
                {
                    Walk(2, 3.21f, from: 1);
                }
                Command(0, Cell(1));
                break;
            case HeroPath.Thrower when !support:
                Hit(Enemy(2), 2.41f);
                Flight(2);
                Mark(2, "+" + _rank * RunBuild.ThrowBonus, 2.41f, SagaArt.Symbol(2));
                Command(2, At(2));
                break;
            default:
                Walk(1, 1.83f);
                Swing(3.12f, 1);
                Hit(Enemy(2), 3.12f);
                Mark(1, "×2", 2.22f, SagaArt.Symbol(0));
                Command(0, Cell(1));
                break;
        }
    }
}
