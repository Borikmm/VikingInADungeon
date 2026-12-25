using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

// A read-only view of the existing upgrade. Both the HUD and the book open this same lesson.
internal readonly struct TalentLesson
{
    internal readonly UpgradeInfo Card;
    internal readonly int Rank;
    internal readonly int Left;
    internal readonly bool Armed;
    private readonly HeroPath _path;
    private readonly Feat? _feat;
    private readonly PathTalent? _talent;
    private readonly bool _active;

    private TalentLesson(UpgradeInfo card, int rank, HeroPath path, bool active, int left, bool armed,
        Feat? feat = null, PathTalent? talent = null)
    {
        Card = card;
        Rank = rank;
        Left = left;
        Armed = armed;
        _path = path;
        _feat = feat;
        _talent = talent;
        _active = active;
    }

    internal static string Title => DataBook.Text("Talents.Tab", "Таланты");

    internal string Scope => _path == HeroPath.None ? DataBook.Text("Talents.Shared", "Для всех героев")
        : PathGuide.PathName(_path, _path is HeroPath.Scout or HeroPath.Sniper);

    internal string Status
    {
        get
        {
            if (!_active)
            {
                return DataBook.Text("Talents.Stored", "Изучено в прошлой вылазке");
            }
            if (Armed)
            {
                return DataBook.Text("Talents.Ready", "Усиление готово");
            }
            if (Left == 0)
            {
                return DataBook.Text("Talents.Spent", "До следующего этажа зарядов нет");
            }
            if (Left != int.MaxValue)
            {
                return DataBook.Format("Talents.Left", $"Осталось на этаже — {Left}");
            }
            return DataBook.Text("Talents.Always", "Срабатывает каждый раз");
        }
    }

    internal string Details => _feat.HasValue ? Card.Description : Card.Effect.TrimEnd('.') + ". " + Card.Description;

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
            int rank = build?.Skills.Rank(feat) ?? 0;
            if (rank == 0 && history?.Contains(Feats.Id(feat)) != true)
            {
                continue;
            }
            var skills = build?.Skills;
            bool pending = feat switch
            {
                Feat.Charge => skills?.Charged == true,
                Feat.Cover => skills?.Covered == true,
                Feat.Grit => skills?.Grit == true,
                _ => false
            };
            entries.Add(new TalentLesson(Feats.Info(feat, rank), Math.Max(rank, 1), Feats.Path(feat), rank > 0,
                skills?.Remaining(feat) ?? 0, pending, feat));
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
        AddOtherPaths(true);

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
                    for (int prior = 2; prior >= 1; prior--)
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
                    HeroPath.Berserker => build.Fury > 0,
                    HeroPath.Scout => build.AfterStep,
                    _ => false
                });
                int left = !active ? 0 : (path, slot) switch
                {
                    (HeroPath.Berserker, PathTalent.Support) => build.Guard > 0 ? 1 : 0,
                    (HeroPath.Thrower or HeroPath.Scout, PathTalent.Support) => build.FreeSteps,
                    (HeroPath.Sniper, PathTalent.Attack) => build.OpeningShots,
                    _ => int.MaxValue
                };
                entries.Add(new TalentLesson(card, level, path, active, left, armed, talent: slot));
            }
        }
    }

    internal void Show(RectTransform page, Action close)
    {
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

        var (before, after, text) = Example();
        var labels = text.Split('\n', 2);
        var start = Stage("Condition", before, labels[0], -246);
        var end = Stage("Outcome", after, labels.Length > 1 ? labels[1] : Card.Effect, 246);
        var arrow = GuideIllustration.Picture(board, "Arrow", SagaArt.Item(6), new Vector2(0, 23), 177);
        var token = GuideIllustration.Picture(board, "Emblem", TreeArt.Ring(true, true), new Vector2(0, 26), 104);
        GuideIllustration.Picture(token, "Icon", Card.Icon(), Vector2.zero, 77);
        DOTween.Sequence().SetLink(board.gameObject, LinkBehaviour.KillOnDisable)
            .Append(start.DOPunchScale(Vector3.one * .12f, .43f, 1))
            .Append(arrow.DOAnchorPosX(16, .33f)).Join(token.DOScale(1.13f, .33f))
            .Append(end.DOPunchScale(Vector3.one * .18f, .5f, 1))
            .Join(token.DOScale(1, .32f)).Join(arrow.DOAnchorPosX(0, .32f))
            .AppendInterval(1.6f).SetLoops(-1);

        RectTransform Stage(string id, Sprite art, string label, int x)
        {
            var symbol = GuideIllustration.Picture(board, id, art, new Vector2(x, 47), 179);
            var caption = SagaHud.Text(board, label, 33);
            caption.name = id + "Label";
            LessonCard.Readable(caption, 33);
            caption.color = x < 0 ? SagaMenu.Cream : new Color32(116, 244, 224, 255);
            caption.textWrappingMode = TextWrappingModes.Normal;
            SagaHud.Place(caption.transform, .5f, .5f, 422, 92, x, -97);
            return symbol;
        }
    }

    private (Sprite before, Sprite after, string text) Example()
    {
        int power = _feat.HasValue ? Feats.Power(_feat.Value, Rank) : 0;
        Sprite heart = SagaArt.Item(8);
        Sprite blue = RewardArt.Armor;
        Sprite axe = SagaArt.Symbol(1);
        Sprite step = SagaArt.Symbol(0);
        Sprite thrown = SagaArt.Symbol(2);
        Sprite bow = SagaArt.Symbol(7);
        Sprite wait = SagaArt.Symbol(3);
        Sprite enemy = SagaArt.Actor(2);
        Sprite crate = SagaArt.Landscape(0);
        Sprite rune = HubArt.Rune(1);
        Sprite shield = GuardianShield.Icon;
        int incoming = DataBook.Int("berserker.penalty", 2);
        if (_feat.HasValue)
        {
            return _feat.Value switch
            {
                Feat.Pierce => (heart, axe, DataBook.Format("Trial.Pierce", $"Враг ещё не ранен\nУрон оружием +{power}")),
                Feat.Breath => (heart, blue, DataBook.Format("Trial.Breath", $"Потеря здоровья\nБроня +{power}")),
                Feat.Gather => (step, rune, DataBook.Text("Trial.Gather", "Шаг рядом с руной\nРуна уже у тебя")),
                Feat.Finish => (enemy, axe, DataBook.Format("Trial.Finish", $"Враг уже ранен\nУрон оружием +{power}")),
                Feat.Cover => (blue, shield, DataBook.Format("Trial.Cover", $"Броня разбита\nСледующий удар врага слабее на {power}")),
                Feat.Retreat => (rune, step, DataBook.Text("Trial.Retreat", "Подбор руны\nЕщё один шаг")),
                Feat.Intercept => (enemy, heart, DataBook.Format("Trial.Intercept", $"Враг подошёл\nУ врага −{power} здоровья")),
                Feat.Split => (axe, enemy, DataBook.Format("Trial.Split", $"Удар на {power + 1} по цели с 1 здоровьем\nЗа ней враг получит {power} урона")),
                Feat.Stock => (crate, blue, DataBook.Format("Trial.Stock", $"Ящик разбит\nБроня +{power}")),
                Feat.Charge => (blue, axe, DataBook.Format("Trial.Charge", $"Потрачена броня\nУрон оружием +{power}")),
                Feat.Roll => (enemy, step, power > 1 ? DataBook.Text("Trial.Roll2", "Двое врагов в ряд\nПрыжок за спину обоим") :
                    DataBook.Text("Trial.Roll", "Один враг рядом\nПрыжок за его спину")),
                Feat.Wall => (SagaArt.Landscape(3), axe, DataBook.Format("Trial.Wall", $"За врагом скала\nУрон оружием +{power}")),
                Feat.Chase => (enemy, step, DataBook.Text("Trial.Chase", "Победа оружием\nЕщё один шаг")),
                Feat.Disarm => (SagaArt.Actor(3), bow, DataBook.Text("Trial.Disarm", "Шаг к лучнику\nВыстрел сорван")),
                Feat.Thorns => (shield, enemy, DataBook.Format("Trial.Thorns", $"Щит отбил удар\nВрагу вблизи −{power} здоровья")),
                Feat.Dent => (shield, axe, DataBook.Format("Trial.Dent", $"Щит отбил удар\nУрон по обидчику +{power}")),
                Feat.Skin => (shield, blue, DataBook.Format("Trial.Skin", $"Щит снова в руке\nБроня +{power}")),
                Feat.Chime => (blue, enemy, DataBook.Format("Trial.Chime", $"Броня разбита\nОтвет на {RunBuild.Counter + power} без других талантов")),
                Feat.Crowd => (enemy, heart, DataBook.Format("Trial.Crowd", $"Два врага рядом\nВместо {incoming} получишь {Math.Max(0, incoming - power)} урона")),
                Feat.Grit => (heart, axe, DataBook.Format("Trial.Grit", $"Потеряно здоровье\nУрон взмахом +{power}")),
                Feat.Press => (axe, enemy, DataBook.Format("Trial.Press", $"Один из двух побеждён\nВторому ещё {power} урона")),
                Feat.Overflow => (heart, blue, DataBook.Format("Trial.Overflow", $"Лечение сверх запаса\nБроня +{power}")),
                Feat.Pin => (thrown, enemy, power > 1 ? DataBook.Text("Trial.Pin2", "Враг пережил бросок\nОн и его сосед не шагнут") :
                    DataBook.Text("Trial.Pin", "Враг пережил бросок\nОн не шагнёт в ответ")),
                Feat.Rest => (wait, blue, DataBook.Format("Trial.Rest", $"Ожидание вдали от врагов\nБроня +{power}")),
                Feat.Chips => (crate, enemy, DataBook.Format("Trial.Chips", $"Бросок в ящик\nДо двух врагов рядом получат по {power} урона")),
                Feat.Bounce => (thrown, enemy, DataBook.Format("Trial.Bounce", $"Бросок в цель\nЗа ней враг получит {power} урона")),
                Feat.Push => (FieldArt.Push, enemy, power < 0 ? DataBook.Text("Trial.PushMax", "У тебя 7 здоровья\nТолчок нанесёт 3 урона") :
                    DataBook.Format("Trial.Push", $"Толчок врага\nНа { (Rank >= 3 ? 2 : 1) } кл. Урон {power}")),
                Feat.Barrel => (FieldArt.Barrel, enemy, DataBook.Format("Trial.Barrel", $"Удар по бочке\nВраг на пути получит {power} урона")),
                Feat.ReturnHit => (wait, thrown, DataBook.Format("Trial.ReturnHit", $"Топор летит назад\nБлижайшему к герою −{power} здоровья")),
                Feat.Hook => (wait, rune, DataBook.Text("Trial.Hook", "Руна рядом с топором\nТопор принесёт руну")),
                _ => throw new ArgumentOutOfRangeException()
            };
        }
        return (_path, _talent) switch
        {
            (HeroPath.Berserker, PathTalent.Support) => (enemy, blue,
                DataBook.Format("Trial.Guard", $"Удар на 1 удвоится до {incoming}\nБроня примет {Math.Max(0, incoming - Rank * RunBuild.GuardBonus)} вместо {incoming}")),
            (HeroPath.Berserker, PathTalent.Attack) => (heart, axe,
                DataBook.Format("Trial.Fury", $"Берсерк ранен\nУрон топором +{Rank * RunBuild.FuryBonus}")),
            (HeroPath.Guardian, PathTalent.Support) => (shield, shield,
                DataBook.Format("Trial.Bastion", $"Щит в руке\nБлоков {RunBuild.ShieldUses}, каждый сдержит до {(Rank == 2 ? RunBuild.ShieldBlock : 1)} урона")),
            (HeroPath.Guardian, PathTalent.Attack) => (heart, enemy,
                DataBook.Format("Trial.Riposte", $"Страж ранен\nВраг получит {RunBuild.Counter + Rank * RunBuild.ReturnBonus} урона")),
            (HeroPath.Thrower, PathTalent.Attack) => (thrown, enemy,
                DataBook.Format("Trial.Swing", $"Бросок топора\nУрон +{Rank * RunBuild.ThrowBonus}")),
            (HeroPath.Sniper, PathTalent.Attack) => (SagaArt.Item(2), bow,
                DataBook.Format("Trial.Ambush", $"Новый этаж\nМетких выстрелов — {Rank * RunBuild.AimCharges}")),
            (HeroPath.Sniper, PathTalent.Support) => (wait, SagaArt.Item(6),
                DataBook.Format("Trial.Quiver", $"Ожидание\nСтрелы +{RunBuild.WaitArrows + Rank}")),
            (HeroPath.Scout, PathTalent.Attack) => (step, bow, DataBook.Format("Trial.MovingShot", $"Шаг к цели\nУрон выстрелом +{Rank * RunBuild.ScoutBonus}")),
            (HeroPath.Thrower or HeroPath.Scout, PathTalent.Support) => (SagaArt.Item(2), step,
                DataBook.Format("Trial.Agility", $"Новый этаж\nШагов без ответа — {Rank}")),
            _ => (step, axe, DataBook.Format("Trial.Speed", $"Ход №{SpeedManager.Interval(Rank)}\nМожно шагнуть и ударить"))
        };
    }
}
