using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class PartyHud
{
    private readonly Transform _canvas;
    private readonly Player _hero;
    private readonly RectTransform _summon;
    private readonly TMP_Text _command;
    private readonly RectTransform _event;
    private readonly TMP_Text _title;
    private readonly int _id;
    private readonly List<Enemy> _rare;
    private RectTransform _page;
    private bool _cleared;
    private int _lastState = int.MinValue;
    private float _retry;

    internal PartyHud(Player hero, int id, List<Enemy> rare, Action call)
    {
        _hero = hero;
        _canvas = GameObject.Find("Canvas").transform;
        _id = id;
        _rare = rare;
        int selected = Fellowship.Selected;
        if (selected >= 0)
        {
            _summon = HubUi.Plate(_canvas, "CallAlly", 7, 0, 0, 313, 122);
            SagaHud.Place(_summon, 1, 0, 313, 122, -166, 78);
            HubUi.Art(_summon, "Partner", Allies.Portrait(selected), 71, 59, 96, 96);
            _command = HubUi.Text(_summon, "Status", DataBook.Text("PartyHud.01", "Позвать"), 36,
                198, 60, 164, 83, HubUi.Pale);
            HubUi.Bind(_summon, () => call());
            SagaFocus.Create(_summon);
            _summon.SetAsFirstSibling();
        }
        if (id < 0 && rare.Count == 0)
        {
            return;
        }

        _event = ForgeFloor.Report(_canvas, "FieldReport");
        bool keeper = rare.Any(enemy => enemy.IsKeeper);
        var icon = id < 0 ? keeper ? RareDrop.Crown : ForgeHud.Get("buttons/crystal") : Allies.Portrait(id);
        float size = id < 0 && !keeper ? 44.4f : 52;
        HubUi.Art(_event, "Who", icon, 36, 47.5f, size, size * 1.1f);
        if (id >= 0 && rare.Count > 0)
        {
            HubUi.Art(_event, "Stone", keeper ? RareDrop.Crown : Allies.Gem, 52, 65, 26, 26);
        }
        _title = ForgeHud.Label(_event, id < 0 ? RareName(keeper) : Fellowship.Name(id), 114, 47.5f, 98, 68, 24);
        _title.name = "Situation";
        _title.color = new Color32(255, 207, 81, 255);
        _title.textWrappingMode = id < 0 && !keeper ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        _title.lineSpacing = -20;
        _title.fontSizeMin = 14;
        ForgeHud.Part(_event, "buttons/question", 179, 47, 31.36f, 43.12f);
        HubUi.Bind(_event, Briefing);
    }

    internal void Refresh(int floor, AllyUnit unit, bool used, bool cleared)
    {
        if (cleared && !_cleared)
        {
            _cleared = true;
            if (_event && !Allies.ExitLocked)
            {
                _event.gameObject.SetActive(false);
            }
            if (_summon)
            {
                _summon.gameObject.SetActive(false);
            }
        }
        if (!_summon || cleared || Time.time < _retry)
        {
            return;
        }
        int state = used ? (unit && unit.IsAlife ? unit.XP : 0) : Mathf.Min(-1, floor - Fellowship.ReadyFloor - 1);
        if (state == _lastState)
        {
            return;
        }
        _lastState = state;
        bool ready = state == -1;
        _summon.GetComponent<Button>().interactable = ready;
        _summon.GetComponentInChildren<SagaFocus>(true).gameObject.SetActive(ready);
        _command.color = ready ? HubUi.Mint : HubUi.Pale;
        _command.text = state switch
        {
            -1 => DataBook.Text("PartyHud.01", "Позвать"),
            < -1 => DataBook.Format("PartyHud.03", $"Этаж {Fellowship.ReadyFloor}"),
            0 => DataBook.Text("PartyHud.04", "Устал"),
            _ => DataBook.Format("PartyHud.05", $"В бою\n{state} ОЗ")
        };
    }

    internal void NoRoom()
    {
        _command.text = DataBook.Text("PartyHud.06", "Нет места");
        _command.color = HubUi.Ember;
        _command.transform.DOPunchScale(Vector3.one * .15f, .29f, 3).SetLink(_command.gameObject);
        _lastState = int.MinValue;
        _retry = Time.time + 1.2f;
    }

    internal void Approach(int id)
    {
        if (!_event)
        {
            return;
        }
        _title.textWrappingMode = TextWrappingModes.NoWrap;
        _title.text = DataBook.Text("PartyHud.07", "Подойди!");
        _title.color = HubUi.Mint;
        SagaFocus.Create(_event);
    }

    private void Briefing()
    {
        if (!_hero.CanAction || _hero.IsBusy || _hero.Map.Presenter.ReadingStory ||
            AchievementsManager.Instance.IsRevealing || _page)
        {
            return;
        }
        _hero.Map.Presenter.ReadingStory = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        _page = SagaMenu.Create(_canvas, "FieldDetails");
        var slides = new List<LessonSlide>();
        if (_id >= 0)
        {
            slides.Add(Report(_id));
        }
        foreach (var enemy in _rare.Select(e => (e.Type, e.IsKeeper)).Distinct().OrderByDescending(e => e.IsKeeper))
        {
            slides.Add(Special(enemy.Type, enemy.IsKeeper));
        }
        LessonCard.Show(_page, slides.ToArray(), () =>
        {
            _hero.Map.Presenter.ReadingStory = false;
            BootStrap.EventBus.Raise(new CanAction());
            Remove(_page);
            foreach (var actor in _hero.Map.GetComponentsInChildren<AllyUnit>())
            {
                actor.RefreshCaption();
            }
        }, "CloseFieldReport");
    }

    private static void Draw(RectTransform art, Sprite sprite)
    {
        var image = SagaHud.Image(art, "Example", sprite);
        image.preserveAspect = true;
        SagaHud.Place(image.transform, .5f, .5f, 337, 256, 0, 139);
        image.transform.DOLocalMoveY(image.transform.localPosition.y + 13, .57f)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(image.gameObject);
    }

    internal static LessonSlide Report(int id)
    {
        string after = DataBook.Text("PartyHud.08", "После боя подойди к нему и поговори.");
        return id switch
        {
            0 => new LessonSlide(Fellowship.Name(id),
                DataBook.Text("PartyHud.09", "Викинг попал в засаду!"),
                DataBook.Text("PartyHud.10", "Если он потеряет сознание, добей скелетов."),
                after, art => Draw(art, Allies.Portrait(0))),
            1 => new LessonSlide(DataBook.Text("PartyHud.11", "Цепной пёс"),
                DataBook.Format("PartyHud.12", $"Подойдёшь на {ChainHound.Radius} клетки — пёс наметит рывок."),
                DataBook.Format("PartyHud.13", $"Красный путь — урон {ChainHound.Impact}. По краям — {ChainHound.Splash}."),
                DataBook.Text("PartyHud.14", "Уйди за два шага. Победи пса и освободи лучника."),
                art => Draw(art, Allies.Portrait(3)), true),
            _ when Fellowship.HasBone => new LessonSlide(Fellowship.Name(id),
                DataBook.Text("PartyHud.15", "У тебя кость босса."),
                DataBook.Text("PartyHud.16", "Скелет в шляпе узнал её и опустил меч."),
                after, art => Draw(art, Allies.Portrait(2))),
            _ => new LessonSlide(Fellowship.Name(id),
                DataBook.Text("PartyHud.17", "Сейчас этот скелет — враг."),
                DataBook.Text("PartyHud.18", "С костью босса он станет другом."),
                DataBook.Text("PartyHud.19", "Кость иногда падает с босса на 50-м этаже."),
                art => Draw(art, Allies.Portrait(2)))
        };
    }

    private static string RareName(bool keeper) => keeper
        ? DataBook.Text("Temple.Hunter", "Хранитель")
        : DataBook.Text("PartyHud.02", "Редкий враг");

    internal static LessonSlide Special(EnemyType type, bool keeper = false)
    {
        string action = type switch
        {
            EnemyType.warrior => DataBook.Format("PartyHud.20", $"Воин раз за бой бросает кость на {DataBook.Int("rare.boneRange", 3)} клетки."),
            EnemyType.killer => DataBook.Format("PartyHud.21", $"Убийца проходит на {DataBook.Int("rare.extraStep", 1)} клетку больше."),
            EnemyType.tank => DataBook.Format("PartyHud.22", $"Танк снижает урон первого удара на {DataBook.Int("rare.armour", 2)}."),
            EnemyType.brute => DataBook.Format("PartyHud.23",
                $"Громила толкает на 1 клетку, даже в бездну. Следующий удар ×{DataBook.Int("brute.factor", 2)}."),
            EnemyType.archer => DataBook.Text("PartyHud.24", "Первый выстрел лучника — двойной."),
            _ => DataBook.Format("PartyHud.25", $"Впервые ранив тебя, маг получит {DataBook.Int("rare.leech", 2)} ОЗ.")
        };
        if (keeper)
        {
            return new LessonSlide(RareName(true), action,
                DataBook.Text("Temple.Crown", "Хранитель носит золотую корону со знаком самоцвета."),
                DataBook.Text("Temple.Stone", "За победу над ним ты всегда получаешь самоцвет."),
                art => Draw(art, RareDrop.Crown));
        }
        return new LessonSlide(RareName(false), action,
            DataBook.Text("PartyHud.26", "Ищи синего врага со знаком камня."),
            DataBook.Text("PartyHud.27", "За победу можно получить камень для помощника."),
            art => Draw(art, Allies.Gem));
    }

    internal void Talk(int id, Action recruit)
    {
        _event.gameObject.SetActive(false);
        _page = SagaMenu.Place(SagaMenu.Create(_canvas, "Recruitment"));
        var shade = SagaMenu.Art(_page, null, true);
        shade.color = new Color32(2, 12, 14, 224);
        var frame = SagaHud.Image(_page, "Dialogue", SagaArt.Frame(1)).rectTransform;
        SagaHud.Place(frame, .5f, .5f, 1340, 548);
        var face = HubUi.Art(frame, "Companion", Allies.Portrait(id), 303, 270, 370, 354);
        var actor = HubUi.Text(frame, "Speaker", "", 65, 833, 137, 666, 90, SagaMenu.Gold, true);
        var line = HubUi.Text(frame, "Speech", "", 45, 827, 283, 676, 195, HubUi.Pale, false, true);
        var name = Fellowship.Name(id);
        string[] script = id switch
        {
            0 => new[]
            {
                DataBook.Text("PartyHud.28", "Ох… Где я? Кто я?"),
                DataBook.Text("PartyHud.29", "А, вспомнил! Я просто прилёг. Эти четверо и без тебя бы разбежались."),
                DataBook.Text("PartyHud.30", "А топором ты машешь славно. В следующий раз позови меня!")
            },
            1 => new[]
            {
                DataBook.Text("PartyHud.31", "Наконец-то руки свободны! Слышишь? Даже цепь стихла."),
                DataBook.Text("PartyHud.32", "За спасение я тебя прикрою. Встретимся в хабе!")
            },
            _ => new[]
            {
                "…",
                DataBook.Text("PartyHud.33", "Роджер берёт кость, прячет её под шляпу и молча кивает.")
            }
        };
        int index = 0;
        TMP_Text caption = null;
        var next = HubUi.Action(_page, "ContinueDialogue", 7, "", 0, 0, 492, 134, Advance);
        SagaHud.Place(next.transform, .5f, .5f, 492, 134, 0, -332);
        caption = next.GetComponentInChildren<TMP_Text>();
        Render();

        void Render()
        {
            bool joined = index == script.Length;
            bool silence = id == 2 && index == 1;
            actor.text = joined ? DataBook.Text("PartyHud.34", "Новый помощник!") : silence ? "…" : name;
            line.text = !joined ? script[index] : id == 1
                ? DataBook.Text("PartyHud.38", "Открыт класс «Лучник»! Теперь можно играть за него или взять лучника в хабе как помощника.")
                : DataBook.Format("PartyHud.35", $"{name} ждёт тебя в хабе. Поговори с ним там, чтобы позвать в бой.");
            caption.text = joined ? DataBook.Text("PartyHud.36", "Вперёд!") : DataBook.Text("PartyHud.37", "Дальше");
            face.transform.DOPunchScale(Vector3.one * .09f, .28f, 2).SetLink(_page.gameObject);
        }

        void Advance()
        {
            if (++index <= script.Length)
            {
                Render();
                return;
            }
            Remove(_page);
            recruit();
        }
    }

    private static void Remove(Transform element)
    {
        if (element)
        {
            element.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(element.gameObject);
        }
    }

    internal void Clear()
    {
        Remove(_summon);
        Remove(_event);
        Remove(_page);
    }
}
