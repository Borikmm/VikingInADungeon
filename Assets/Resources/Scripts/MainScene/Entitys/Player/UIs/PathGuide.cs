using UnityEngine;

public sealed class PathGuide : MonoBehaviour
{
    internal static string Key(HeroPath path, bool archer) => path != HeroPath.None
        ? path.ToString() : archer ? "Archer" : "Viking";

    public static string Title(Player player) => PathName(player.Build.Path, player is PlayerArcher);

    internal static string PathName(HeroPath path, bool archer) => path switch
    {
        HeroPath.Berserker => DataBook.Text("PathGuide.01", "Берсерк"),
        HeroPath.Guardian => DataBook.Text("PathGuide.02", "Страж"),
        HeroPath.Thrower => DataBook.Text("PathGuide.03", "Метатель"),
        HeroPath.Sniper => DataBook.Text("PathGuide.04", "Снайпер"),
        HeroPath.Scout => DataBook.Text("PathGuide.05", "Следопыт"),
        _ => archer ? DataBook.Text("PathGuide.06", "Лучник") : DataBook.Text("PathGuide.07", "Викинг")
    };

    public void Show(Player player, System.Action close)
    {
        // Both the portrait and the reward preview can introduce a class.
        var path = player.Build.Path;
        bool archer = player is PlayerArcher;
        ShowPath(path, archer, player, () =>
        {
            BootStrap.GameInfoManager.MarkRead(Key(path, archer));
            close();
        });
    }

    internal void ShowPath(HeroPath path, bool archer, Player player, System.Action close)
    {
        var build = player && player.Build.Path == path ? player.Build : null;
        string title = PathName(path, archer);
        int refill = DataBook.Int("archer.descent", 3);
        LessonSlide First(string verb, string effect, string tip, bool danger = false) =>
            new(title, verb, effect, tip, card => GuideIllustration.Draw(card, path, archer, false), danger);
        LessonSlide Second(string verb, string effect, string tip, bool danger = false) =>
            new(title, verb, effect, tip, card => GuideIllustration.Draw(card, path, archer, true), danger);

        LessonSlide[] pages = path switch
        {
            HeroPath.Guardian => new[]
            {
                First(build?.FullBlock == true ? DataBook.Text("PathGuide.Bastion3", "Щит полностью блокирует удар.") :
                    build == null || build.MaxArmor == 1 ? DataBook.Text("PathGuide.08", "Щит смягчает первый удар.") :
                    DataBook.Format("PathGuide.09", $"Каждый блок снизит урон на {build.BlockPower}."),
                    ShieldHint.DropRule(build?.DropsEachBlock == true),
                    DataBook.Text("PathGuide.11", "Шагни на щит, чтобы снова защищаться.")),
                Second(DataBook.Text("PathGuide.12", "Ответный удар"), DataBook.Text("PathGuide.13", "Если тебя ранили, враг тоже получит урон."),
                    build == null ? DataBook.Text("PathGuide.14", "Талант «Отпор» усиливает ответный удар.") :
                        DataBook.Format("PathGuide.15", $"Сейчас ответный удар наносит {build.Reflection} урона."))
            },
            HeroPath.Berserker => new[]
            {
                First(DataBook.Text("PathGuide.16", "Взмах топором"), DataBook.Text("PathGuide.17", "Атакуй, когда рядом два врага."),
                    DataBook.Text("PathGuide.18", "Топор заденет обоих. Без него бей одного.")),
                Second(DataBook.Text("PathGuide.19", "Двойная победа"), DataBook.Text("PathGuide.20", "Победи двоих за удар и верни 2 сердца."),
                    DataBook.Text("PathGuide.21", "Урон по игроку УДВОЕН."), true)
            },
            HeroPath.Thrower => new[]
            {
                First(DataBook.Text("PathGuide.22", "Дальний бросок"), DataBook.Text("PathGuide.23", "Дальность броска — до трёх клеток."),
                    DataBook.Format("PathGuide.24", $"Бонус +{RunBuild.PathDamage} к урону действует только при броске.")),
                Second(DataBook.Text("PathGuide.25", "Возврат топора"), DataBook.Text("PathGuide.26", "Нажми «Ждать», и топор вернётся в руку."),
                    DataBook.Text("PathGuide.27", "За это время враги сделают ход."))
            },
            HeroPath.Sniper => new[]
            {
                First(DataBook.Text("PathGuide.28", "Прицел"), DataBook.Text("PathGuide.29", "Нажми «Ждать», чтобы прицелиться."),
                    DataBook.Format("PathGuide.30", $"Следующий выстрел станет сильнее на {RunBuild.AimDamage}.")),
                Second(DataBook.Text("PathGuide.31", "Пополнение колчана"), DataBook.Text("PathGuide.32", "Пока ты ждёшь, враги сделают ход."),
                    build == null || build.SupportRank == 0 ? DataBook.Text("PathGuide.33", "За ожидание ты получишь одну стрелу.") :
                        DataBook.Format("PathGuide.34", $"За ожидание получишь {RunBuild.WaitArrows + build.SupportRank} стрелы."))
            },
            HeroPath.Scout => new[]
            {
                First(DataBook.Text("PathGuide.35", "Стрелы на ходу"), DataBook.Format("PathGuide.36", $"Каждые {RunBuild.ScoutSteps} шага в бою дают стрелу."),
                    DataBook.Text("PathGuide.37", "После победы шаги не считаются.")),
                Second(DataBook.Text("PathGuide.38", "Выстрел после шага"), DataBook.Text("PathGuide.39", "Отойди от врага и сразу стреляй."),
                    DataBook.Text("PathGuide.40", "Талант «На бегу» усиливает такой выстрел."))
            },
            _ when archer => new[]
            {
                First(DataBook.Text("PathGuide.41", "Выстрел"), DataBook.Text("PathGuide.42", "Стреляй на одну или две клетки."),
                    DataBook.Text("PathGuide.43", "Каждый выстрел тратит стрелу.")),
                Second(DataBook.Text("PathGuide.44", "Пополнение колчана"), DataBook.Text("PathGuide.45", "Нажми «Ждать», чтобы вернуть стрелу."),
                    DataBook.Format("PathGuide.46", $"После спуска +{refill}. В колчане до {RunBuild.Capacity} стрел."))
            },
            _ => new[]
            {
                First(DataBook.Text("PathGuide.47", "Удар"), DataBook.Text("PathGuide.48", "Выбери «Удар» и нажми на врага рядом."),
                    DataBook.Text("PathGuide.49", "С топором сражаться легче.")),
                Second(DataBook.Text("PathGuide.50", "Возврат оружия"), DataBook.Text("PathGuide.51", "После броска топор остаётся у цели."),
                    DataBook.Text("PathGuide.52", "Шагни на него, чтобы снова вооружиться."))
            }
        };
        LessonCard.Show((RectTransform)transform, pages, close, "GuideOK");
    }
}
