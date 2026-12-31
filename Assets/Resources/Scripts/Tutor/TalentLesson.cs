using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// A read-only view of the existing upgrade. Both the HUD and the book open this same lesson.
internal readonly struct TalentLesson
{
    internal readonly UpgradeInfo Card;
    internal readonly int Rank;
    internal readonly int Left;
    internal readonly bool Armed;
    internal readonly int KillsLeft;
    internal readonly int RunUses;
    private readonly int _readyFloor;
    private readonly HeroPath _path;
    private readonly Feat? _feat;
    private readonly PathTalent? _talent;
    private readonly bool _active;

    private TalentLesson(UpgradeInfo card, int rank, HeroPath path, bool active, int left, bool armed,
        Feat? feat = null, PathTalent? talent = null, int killsLeft = 0, int runUses = -1, int readyFloor = 0)
    {
        Card = card;
        Rank = rank;
        Left = left;
        Armed = armed;
        KillsLeft = killsLeft;
        RunUses = runUses;
        _readyFloor = readyFloor;
        _path = path;
        _feat = feat;
        _talent = talent;
        _active = active;
    }

    internal static string Title => DataBook.Text("Talents.Tab", "Таланты");

    internal string Scope => _path == HeroPath.None ? DataBook.Text("Talents.Shared", "Для всех героев")
        : PathGuide.PathName(_path, _path is HeroPath.Scout or HeroPath.Sniper);

    internal enum State
    {
        Stored, Ready, Spent, Limited, Periodic, Always
    }

    // The book and the tooltip share the same state, regardless of the translated wording.
    internal State Usage
    {
        get
        {
            if (!_active) return State.Stored;
            if (Armed) return State.Ready;
            if (Left == 0) return State.Spent;
            if (Left != int.MaxValue) return State.Limited;
            bool periodic = !_feat.HasValue && (!_talent.HasValue ||
                _path == HeroPath.Thrower && _talent == PathTalent.Support);
            return periodic ? State.Periodic : State.Always;
        }
    }

    private string GrowthStatus()
    {
        if (KillsLeft == 0) return DataBook.Text("Growth.Limit", "Достигнут предел ранга");
        string count = KillsLeft % 10 == 1 && KillsLeft % 100 != 11 ? DataBook.Format("Giant.One", $"{KillsLeft} враг") :
            KillsLeft % 10 is >= 2 and <= 4 && KillsLeft % 100 is not (>= 12 and <= 14) ? DataBook.Format("Giant.Few", $"{KillsLeft} врага") :
            DataBook.Format("Giant.Many", $"{KillsLeft} врагов");
        return _feat == Feat.Giant ? DataBook.Format("Growth.Heart", $"До прибавки здоровья — {count}")
            : DataBook.Format("Growth.Damage", $"До прибавки урона — {count}");
    }

    internal string Status => Usage switch
    {
        State.Stored => DataBook.Text("Talents.Stored", "Изучено в прошлой вылазке"),
        _ when _feat is Feat f && Feats.Unbounded(f) => Feats.LegacyRank(Rank) + " · " +
            DataBook.Format("Deep.Charges", $"Осталось срабатываний — {Left} из {Feats.Uses(f, Rank)}"),
        State.Spent when _feat == Feat.CheatDeath => DataBook.Format("Temple.Ready", $"Снова готов на этаже {_readyFloor}"),
        _ when _feat == Feat.CheatDeath => Card.Duration,
        State.Spent when _feat == Feat.Thor && RunUses > 0 => DataBook.Text("Temple.ThorSpent", "Молния уже использована на этом этаже"),
        _ when _feat == Feat.Thor => DataBook.Format("Temple.ThorLeft", $"Осталось за вылазку — {RunUses}"),
        _ when _feat is Feat.Giant or Feat.Hunger => GrowthStatus(),
        State.Ready => DataBook.Text("Talents.Ready", "Усиление готово"),
        State.Spent => DataBook.Text("Talents.Spent", "До следующего этажа зарядов нет"),
        State.Limited => DataBook.Format("Talents.Left", $"Осталось на этаже — {Left}"),
        State.Periodic => DataBook.Text("Talents.Cadence", "На новом этаже счёт ходов начнётся заново"),
        _ => DataBook.Text("Talents.Always", "Срабатывает каждый раз")
    };

    internal string Effect => _feat.HasValue ? null : Card.Effect;
    internal string Details => string.IsNullOrEmpty(Effect) ? Card.Description
        : GameTextStyle.Derive(Card.Description, Effect.TrimEnd('.') + ". " + Card.Description);

    internal static TalentLesson ForFeat(RunSkills skills, Feat feat)
    {
        int rank = skills?.Rank(feat) ?? 0;
        bool pending = feat switch
        {
            Feat.Charge => skills?.Charged == true,
            Feat.Cover => skills?.Covered == true,
            Feat.Grit => skills?.Grit == true,
            _ => false
        };
        return new TalentLesson(Feats.Info(feat, rank), Math.Max(rank, 1), Feats.Path(feat), rank > 0,
            skills?.Remaining(feat) ?? 0, pending, feat, killsLeft: skills?.UntilGrowth(feat) ?? 0,
            runUses: feat == Feat.Thor ? skills?.ThorLeft ?? 0 : -1, readyFloor: skills?.RescueFloor ?? 0);
    }

    internal static void Collect(List<TalentLesson> entries, Player hero, bool includeHistory)
    {
        entries.Clear();
        var history = includeHistory ? BootStrap.GameInfoManager.Pack.Journey.Talents : null;
        var build = hero ? hero.Build : null;
        if (build != null && build.Path != HeroPath.None)
        {
            AddPath(build.Path);
        }
        foreach (var feat in Feats.All)
        {
            if (includeHistory && Feats.Unbounded(feat)) continue;
            int rank = build?.Skills.Rank(feat) ?? 0;
            if (rank == 0 && history?.Contains(Feats.Id(feat)) != true)
            {
                continue;
            }
            entries.Add(ForFeat(build?.Skills, feat));
        }

        int speed = hero ? Math.Clamp(hero.Model.Speed, 0, SpeedManager.MaxRank) : 0;
        int knownSpeed = speed > 0 ? speed : history?.Contains("speed2") == true ? 2 : history?.Contains("speed1") == true ? 1 : 0;
        if (knownSpeed > 0)
        {
            entries.Add(new TalentLesson(VikingRewardsManager.SpeedInfo(knownSpeed), knownSpeed, HeroPath.None,
                speed > 0, int.MaxValue, false));
        }
        if (history == null)
        {
            return;
        }
        AddOtherPaths(false);
        if (HeroRoster.Archer) AddOtherPaths(true);

        void AddOtherPaths(bool archer)
        {
            foreach (var path in TalentTree.Paths(archer))
            {
                if (path != build?.Path)
                {
                    AddPath(path);
                }
            }
        }

        void AddPath(HeroPath path)
        {
            bool current = build?.Path == path;
            AddTalent(PathTalent.Attack, current ? build.AttackRank : 0);
            AddTalent(PathTalent.Support, current ? build.SupportRank : 0);

            void AddTalent(PathTalent slot, int level)
            {
                bool active = level > 0;
                if (!active && history == null)
                {
                    return;
                }
                if (!active)
                {
                    for (int prior = RunBuild.MaxRank(path, slot); prior >= 1; prior--)
                    {
                        if (history.Contains(VikingRewardsManager.TalentInfo(path, slot, prior).Id))
                        {
                            level = prior;
                            break;
                        }
                    }
                    if (level == 0)
                    {
                        return;
                    }
                }
                var card = VikingRewardsManager.TalentInfo(path, slot, level);
                bool armed = active && slot == PathTalent.Attack && (path switch
                {
                    HeroPath.Scout => build.AfterStep,
                    _ => false
                });
                int left = !active ? 0 : (path, slot) switch
                {
                    (HeroPath.Berserker, PathTalent.Support) => build.Guard,
                    (HeroPath.Berserker, PathTalent.Attack) => build.CanCry ? 1 : 0,
                    (HeroPath.Scout, PathTalent.Support) => build.FreeSteps,
                    (HeroPath.Sniper, PathTalent.Attack) => build.OpeningShots,
                    _ => int.MaxValue
                };
                entries.Add(new TalentLesson(card, level, path, active, left, armed, talent: slot));
            }
        }
    }

    internal void Show(RectTransform page, Action close)
    {
        if (_feat.HasValue && Feats.Unbounded(_feat.Value))
        {
            DeepGuide.Talent(page, _feat.Value, this, close);
            return;
        }
        string rank = DataBook.Format("Talents.Rank", $"Уровень {Rank}");
        string duration = _feat.HasValue ? "  ·  " + Card.Duration : "";
        var slide = new LessonSlide(Card.Name, Scope + "  ·  " + rank + duration, Details, Status, Draw);
        LessonCard.Show(page, new[] { slide }, close);
    }

    private void Draw(RectTransform card)
    {
        var board = LessonCard.Example(card);
        // Long conditions in the book wrap over two lines. Short labels keep their normal weight.
        var body = card.Find("Effect").GetComponent<TMP_Text>();
        body.textWrappingMode = TextWrappingModes.Normal;
        body.fontSizeMax = 36;
        SagaHud.Place(body.transform, .5f, .5f, 930, 103, 0, -150);
        var scope = card.Find("Action").GetComponent<TMP_Text>();
        scope.fontSizeMax = 34;
        SagaHud.Place(scope.transform, .5f, .5f, 930, 55, 0, -65);
        var tip = card.Find("Tip").GetComponent<TMP_Text>();
        tip.color = SagaMenu.Gold;
        tip.fontSizeMax = 34;
        SagaHud.Place(tip.transform, .5f, .5f, 930, 54, 0, -232);

        TalentScene.Draw(board, _path, _feat, _talent, Rank, TalentText.Emphasize(Example()));
    }

    private string Example()
    {
        int power = _feat.HasValue ? Feats.Power(_feat.Value, Rank) : 0;
        int incoming = DataBook.Int("berserker.penalty", 2);
        if (_feat.HasValue)
        {
            return _feat.Value switch
            {
                Feat.Pierce => DataBook.Format("Trial.Pierce", $"Враг ещё не ранен\nУрон оружием +{power}"),
                Feat.Breath => DataBook.Format("Trial.Breath", $"Потеря здоровья\nБроня +{power}"),
                Feat.Gather => DataBook.Text("Trial.Gather", "Шаг к руне\nСобери её на расстоянии"),
                Feat.Finish => DataBook.Format("Trial.Finish", $"Враг уже ранен\nУрон оружием +{power}"),
                Feat.Cover => DataBook.Format("Trial.Cover", $"Броня разбита\nСледующий удар врага слабее на {power}"),
                Feat.Retreat => DataBook.Text("Trial.Retreat", "Ты подобрал руну\nДо хода врагов есть ещё шаг"),
                Feat.Intercept => DataBook.Format("Trial.Intercept", $"Враг подошёл\nУ врага −{power} здоровья"),
                Feat.Split => DataBook.Format("Trial.Split", $"Удар на {power + 1} по врагу с 1 сердцем\nВраг за ним получит {power} урона"),
                Feat.Stock => DataBook.Format("Trial.Stock", $"Ящик разбит\nБроня +{power}"),
                Feat.Charge => DataBook.Format("Trial.Charge", $"Потрачена броня\nУрон оружием +{power}"),
                Feat.Roll => power > 1 ? DataBook.Text("Trial.Roll2", "Два врага в ряд\nТы прыгаешь за спину обоим") :
                    Rank >= 2 ? DataBook.Text("Trial.RollStun", "Перекат к стрелку\nСтрелок пропустит один ход") :
                    DataBook.Text("Trial.Roll", "Враг рядом\nТы прыгаешь ему за спину"),
                Feat.Wall => DataBook.Format("Trial.Wall", $"За врагом скала\nУрон оружием +{power}"),
                Feat.Chase => DataBook.Text("Trial.Chase", "Ты убил врага оружием\nДо хода врагов есть ещё шаг"),
                Feat.Disarm => DataBook.Text("Trial.Disarm", "Ты подошёл к лучнику\nОн пропустит выстрел"),
                Feat.Thorns => DataBook.Format("Trial.Thorns", $"Щит отбил удар\nВрагу вблизи −{power} здоровья"),
                Feat.Dent => DataBook.Format("Trial.Dent", $"Щит отбил удар\nУрон по обидчику +{power}"),
                Feat.Skin => DataBook.Format("Trial.Skin", $"Щит снова в руке\nБроня +{power}"),
                Feat.Chime when Rank == 4 => DataBook.Format("Trial.Chime4", $"Потеряно синее сердце\nОтвет на {RunBuild.Counter + power} без «Отпора»"),
                Feat.Chime => DataBook.Format("Trial.Chime", $"Броня разбита\nОтвет на {RunBuild.Counter + power} без других талантов"),
                Feat.Crowd => DataBook.Format("Trial.Crowd", $"Два врага рядом\nВместо {incoming} получишь {Math.Max(0, incoming - power)} урона"),
                Feat.Grit => DataBook.Format("Trial.Grit", $"Ты потерял красное сердце\nУрон взмахом +{Math.Min(Feats.Cap(Feat.Grit, Rank), power)}"),
                Feat.Press when Rank == 4 => DataBook.Format("Trial.Press", $"Один из двух побеждён\nВторому ещё {5} урона"),
                Feat.Press => DataBook.Format("Trial.Press", $"Один из двух побеждён\nВторому ещё {power} урона"),
                Feat.Overflow => DataBook.Format("Trial.Overflow", $"Двое убиты, все сердца целы\nБроня +{power}"),
                Feat.Pin => power > 1 ? DataBook.Text("Trial.Pin2", "Враг пережил бросок\nОн и его сосед не шагнут") :
                    DataBook.Text("Trial.Pin", "Враг пережил бросок\nОн не шагнёт в ответ"),
                Feat.Rest => DataBook.Format("Trial.Rest", $"Ожидание вдали от врагов\nБроня +{power}"),
                Feat.Chips => DataBook.Format("Trial.Chips", $"Бросок в ящик\nДо двух врагов рядом получат по {power} урона"),
                Feat.Bounce => DataBook.Format("Trial.Bounce", $"Попадание топором при броске\nСлучайный сосед цели получит {power} урона"),
                Feat.Push => power < 0 ? DataBook.Text("Trial.PushMax", "У тебя 7 здоровья\nТолчок нанесёт 3 урона") :
                    DataBook.Format("Trial.Push", $"Толчок врага\nНа { (Rank >= 3 ? 2 : 1) } кл. Урон {power}"),
                Feat.Barrel => DataBook.Format("Trial.Barrel", $"Удар по бочке\nВраг на пути получит {power} урона"),
                Feat.ReturnHit => DataBook.Format("Trial.ReturnHit", $"Топор летит назад\nБлижайший враг получит {power} урона"),
                Feat.Giant => DataBook.Format("Trial.Giant", $"Убийств после изучения — {Feats.Step(Feat.Giant, Rank)}\nЗдоровье и его предел +{Math.Min(power, Feats.Cap(Feat.Giant, Rank))}"),
                Feat.Hunger => DataBook.Format("Trial.Hunger", $"Убийств после изучения — {Feats.Step(Feat.Hunger, Rank)}\nУрон оружием +{Math.Min(power, Feats.Cap(Feat.Hunger, Rank))}"),
                Feat.Lure => DataBook.Text("Trial.Lure", "Щит упал\nСтрела не долетит до Стража"),
                Feat.Call => DataBook.Text("Trial.Call", "Враг убит\nЩит возвращается в руку"),
                Feat.CheatDeath => DataBook.Text("Trial.CheatDeath", "Смертельный удар\nВы спасены"),
                Feat.Thor => DataBook.Format("Trial.Thor", $"Удар молнии\nВраг получает {power} урона"),
                Feat.Hook => DataBook.Text("Trial.Hook", "Руна рядом с топором\nТопор принесёт руну"),
                _ => throw new ArgumentOutOfRangeException()
            };
        }
        return (_path, _talent) switch
        {
            (HeroPath.Berserker, PathTalent.Support) => DataBook.Format("Trial.Guard", $"Удар на 1 удвоится до {incoming}\nБроня примет {Math.Max(0, incoming - RunBuild.GuardReduction(Rank))} вместо {incoming}"),
            (HeroPath.Berserker, PathTalent.Attack) => DataBook.Text("Trial.Fury", "Боевой клич\nПритяни врагов и действуй"),
            (HeroPath.Guardian, PathTalent.Support) when Rank == 3 => DataBook.Format("Trial.Bastion3", $"Щит в руке\nБлоков {RunBuild.ShieldUses}, каждый сдержит весь удар"),
            (HeroPath.Guardian, PathTalent.Support) => DataBook.Format("Trial.Bastion", $"Щит в руке\nБлоков {RunBuild.ShieldUses}, каждый сдержит до {(Rank == 2 ? RunBuild.ShieldBlock : 1)} урона"),
            (HeroPath.Guardian, PathTalent.Attack) => DataBook.Format("Trial.Riposte", $"Страж ранен\nВраг получит {RunBuild.Counter + Rank * RunBuild.ReturnBonus} урона"),
            (HeroPath.Thrower, PathTalent.Attack) => DataBook.Format("Trial.Swing", $"Бросок топора\nУрон +{Rank * RunBuild.ThrowBonus}"),
            (HeroPath.Sniper, PathTalent.Attack) => DataBook.Format("Trial.Ambush", $"Новый этаж\nМетких выстрелов — {Rank * RunBuild.AimCharges}"),
            (HeroPath.Sniper, PathTalent.Support) => DataBook.Format("Trial.Quiver", $"Ожидание\nСтрелы +{RunBuild.WaitArrows + Rank}"),
            (HeroPath.Scout, PathTalent.Attack) => DataBook.Format("Trial.MovingShot", $"Шаг к цели\nУрон выстрелом +{Rank * RunBuild.ScoutBonus}"),
            (HeroPath.Scout, PathTalent.Support) => DataBook.Format("Trial.Agility", $"Новый этаж\nШагов без ответа — {Rank}"),
            (HeroPath.Thrower, PathTalent.Support) => DataBook.Format("Trial.Speed", $"Ход №{SpeedManager.AgilityInterval(Rank)}\nМожно шагнуть и ударить"),
            _ => DataBook.Format("Trial.Speed", $"Ход №{SpeedManager.Interval(Rank)}\nМожно шагнуть и ударить")
        };
    }
}
