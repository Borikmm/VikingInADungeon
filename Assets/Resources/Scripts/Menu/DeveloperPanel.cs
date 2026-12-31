#if UNITY_EDITOR || VIKING_PLAYTEST
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal sealed class DeveloperPanel : MonoBehaviour
{
    private enum Section { Quick, Late, Achievements, Talents }
    private const int PageSize = 8;
    private static readonly int[] Presets = { 1, 4, 5, 20, 50, Campaign.Last };

    private TMP_Text _settings;
    private RectTransform _layout;
    private Section _section;
    private int _floor = 1;
    private int _page;
    private DeveloperRanks _talents = new();
    private DeveloperTalent _selected;
    private HeroPath _path;
    private bool _archer;
    private bool _strong;
    private string _message;

    private static string Caption => DeveloperMode.Enabled
        ? "Тестовый профиль"
        : "Разработчик";

    internal static void Install(Transform page)
    {
        var entry = SagaMenu.Place(SagaMenu.Create(page, "DeveloperSettings"), .292f, .175f, .708f, .314f);
        var label = SagaMenu.Action(entry, Caption, 1);
        entry.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (page.Find("DeveloperWindow"))
            {
                return;
            }

            var root = SagaMenu.Place(SagaMenu.Create(page, "DeveloperWindow"));
            SagaMenu.Art(root, SagaArt.Background(false), true).color = new Color32(95, 116, 128, 255);
            var view = root.gameObject.AddComponent<DeveloperPanel>();
            view._settings = label;
            view.Draw();
        });
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_layout)
        {
            var size = ((RectTransform)transform).rect.size;
            _layout.localScale = Vector3.one * Mathf.Min(size.x / 1920f, size.y / 1080f);
        }
    }

    private void Draw()
    {
        if (_layout)
        {
            _layout.gameObject.SetActive(false);
            Destroy(_layout.gameObject);
        }
        _layout = HubUi.Box(transform, "DeveloperLayout", 0, 0, 1920, 1080);
        _layout.anchorMin = _layout.anchorMax = Vector2.one * .5f;
        OnRectTransformDimensionsChange();

        bool testing = DeveloperMode.Enabled;
        _settings.text = Caption;
        if (testing && _section == Section.Talents)
        {
            Talents();
            return;
        }
        var title = HubUi.Art(_layout, "Title", SagaArt.Trim(1), 960, 82, 671, 129);
        HubUi.Text(title.transform, "Heading", "Разработчик",
            65, 335, 62, 396, 82, SagaMenu.Cream, true);
        Control("DeveloperClose", "Назад", 211, 81, 310, 101, () =>
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        });
        var toggle = HubUi.Plate(_layout, "DeveloperToggle", testing ? 0 : 4, 1595, 81, 542, 106);
        HubUi.Text(toggle, "Label", "Тестовый профиль",
            33, 212, 53, 318, 81, SagaMenu.Cream);
        HubUi.Plate(toggle, "Track", testing ? 4 : 2, 448, 53, 112, 52);
        HubUi.Art(toggle, "Switch", SagaArt.Insignia(testing ? 3 : 2), testing ? 473 : 423, 53, 63, 63);
        HubUi.Bind(toggle, () =>
        {
            DeveloperMode.Switch(!testing);
            _section = Section.Quick;
            _talents = new DeveloperRanks();
            _message = null;
            Draw();
        });
        if (!testing)
        {
            HubUi.Art(_layout, "Lock", SagaArt.Insignia(2), 960, 375, 262, 262);
            Label("Проверяй игру в отдельном профиле", 960, 597, 1440, 55, SagaMenu.Gold);
            Label("Включи его вверху справа. Можно будет выбрать этаж, встретить помощников",
                960, 708, 1640, 38, HubUi.Pale);
            Label("и открыть квесты. Твой обычный прогресс сохранится.",
                960, 770, 1600, 38, HubUi.Pale);
            return;
        }

        Label("Изменения остаются в тестовом профиле. Выключи его, чтобы вернуться в свою игру.",
            960, 180, 1720, 34, HubUi.Mint);
        Tab("DevQuick", "Быстрый старт", 365, Section.Quick);
        Tab("DevLate", "Поздние события", 960, Section.Late);
        Tab("DevAchievements", "Квесты", 1555, Section.Achievements);
        switch (_section)
        {
            case Section.Quick:
                Quick();
                break;
            case Section.Late:
                Late();
                break;
            case Section.Achievements:
                Achievements();
                break;
        }
    }

    private void Tab(string key, string name, float x, Section target)
    {
        Control(key, name, x, 280, 574, 103, () =>
        {
            _message = null;
            _section = target;
            Draw();
        }, _section == target ? 0 : 4);
    }

    private void Quick()
    {
        Label($"Этаж {_floor}", 490, 411, 670, 52, SagaMenu.Gold);
        foreach (int step in new[] { -10, -1, 1, 10 })
        {
            float x = 490 + Mathf.Sign(step) * (Mathf.Abs(step) == 1 ? 103 : 309);
            string key = step > 0 ? "DevPlus" + step : "DevMinus" + -step;
            Control(key, step > 0 ? "+" + step : step.ToString(), x, 517, 198, 93, () => SetFloor(_floor + step));
        }
        for (int i = 0; i < Presets.Length; i++)
        {
            int floor = Presets[i];
            Control("DevFloor" + floor, floor.ToString(), 145 + i * 138, 632, 135, 85,
                () => SetFloor(floor), floor == _floor ? 0 : 4);
        }
        string strength = _floor == 1 ? "Усиления со 2-го этажа" :
            _strong ? "Усиления включены" : "Усиления выключены";
        Control("DevStrong", strength, 490, 779, 816, 107, () =>
        {
            _strong = !_strong;
            Draw();
        }, _strong && _floor > 1 ? 0 : 4).interactable = _floor > 1;
        if (_floor == 1)
        {
            Label("Пройти босса можно уже с 1-го этажа", 960, 863, 1570, 34, HubUi.Mint);
        }

        Label("Герой и путь", 1415, 411, 810, 48, SagaMenu.Gold);
        AddPath("Viking", HeroPath.None, false, HeroRoster.Archer ? 1196 : 1415, 517, HeroRoster.Archer ? 423 : 830);
        if (HeroRoster.Archer)
        {
            AddPath("Archer", HeroPath.None, true, 1634, 517, 423);
        }
        if (_floor < 5)
        {
            Label("Пути доступны с 5-го этажа", 1415, 699, 826, 38, HubUi.Pale);
        }
        else
        {
            var paths = TalentTree.Paths(_archer);
            float step = 872f / paths.Count;
            for (int i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                AddPath(path.ToString(), path, _archer, 979 + step * (i + .5f), 643, step - 10);
            }
            Label(_path == HeroPath.None ? "Без специализации" :
                $"Путь · {PathGuide.PathName(_path, _archer)}", 1415, 867, 830, 34, HubUi.Mint);
        }
        if (_floor > 1)
        {
            int count = _talents.Count(_path, _strong);
            Control("DevTalents", $"Настроить таланты · {count}",
                1415, 787, 830, 106, () =>
                {
                    _section = Section.Talents;
                    _selected = null;
                    Draw();
                }, count > 0 ? 0 : 4);
        }

        Control("DevStart", $"В бой · этаж {_floor}", 365, 965, 572, 119,
            () => DeveloperMode.StartFloor(_floor, _path, _strong, false, _archer, _talents), 0);
        Control("DevBoss", $"Пройти босса · {Campaign.Target(_floor)}", 960, 965, 572, 119,
            () => DeveloperMode.StartFloor(_floor, _path, _strong, true, _archer, _talents), 2);
        Control("DevHub", "В хаб", 1555, 965, 572, 119, DeveloperMode.Hub);
    }

    private void SetFloor(int floor)
    {
        _floor = Mathf.Clamp(floor, 1, 1000000);
        if (_floor < 5)
        {
            SetPath(HeroPath.None);
        }
        if (_floor == 1)
        {
            _talents = new DeveloperRanks();
        }
        Draw();
    }

    private void AddPath(string id, HeroPath path, bool archer, float x, float y, float width)
    {
        bool selected = archer == _archer && (path == HeroPath.None || path == _path);
        Control("DevPath" + id, PathGuide.PathName(path, archer), x, y, width, 93, () =>
        {
            SetPath(path);
            _archer = archer;
            Draw();
        }, selected ? 0 : 4);
    }

    private void SetPath(HeroPath path)
    {
        _talents.ChangePath(_path, path);
        _path = path;
    }

    private void Talents()
    {
        _selected ??= DeveloperTalent.For(_path).First();
        DeveloperTree.Draw(_layout, _talents, _path, _archer, _strong, _selected, (talent, rank) =>
        {
            _selected = talent;
            _talents.Set(talent, rank);
            Draw();
        });
        Control("DevFeatClear", "Сбросить", 1340, 68, 325, 98, () =>
        {
            _talents.Clear(_path);
            Draw();
        }, 2);
        Control("DevFeatDone", "Готово", 1690, 68, 352, 98, () =>
        {
            _section = Section.Quick;
            Draw();
        }, 0);
    }

    private void Late()
    {
        Label("Начать со встречи", 486, 416, 815, 45, SagaMenu.Gold);
        Label("Изменить профиль", 1430, 416, 815, 45, SagaMenu.Gold);
        Encounter("DevBjorn", Fellowship.Name(0), 0, 530);
        Encounter("DevArcher", Fellowship.Name(1), 1, 647);
        Encounter("DevRoger", "Роджер без кости", 2, 764);
        Encounter("DevBone", "Роджер с костью", 2, 881, true);
        Control("DevRare", "Редкие враги", 218, 998, 281, 101, () => DeveloperMode.Encounter(3));
        Control("DevForge", "Кузница", 493, 998, 245, 101, () => DeveloperMode.Encounter(4));
        Control("DevField", "Поле боя", 760, 998, 267, 101, () => DeveloperMode.Encounter(5));
        Control("DevSupplies", "+10 000 золота и 30 камней", 1430, 530, 815, 101, () =>
        {
            DeveloperMode.Supplies();
            _message = "Запасы пополнены";
            Draw();
        });
        Control("DevRecruit", "Позвать всех помощников", 1430, 647, 815, 101, () =>
        {
            DeveloperMode.RecruitAll();
            _message = "Все помощники в хабе";
            Draw();
        });
        Control("DevTree", "Открыть всё древо", 1430, 764, 815, 101, () =>
        {
            DeveloperMode.RevealTree();
            _message = "Все описания открыты";
            Draw();
        });
        Label($"Золото · {Expedition.Gold}    Камни · {Fellowship.Stones}",
            1430, 880, 815, 36, SagaMenu.Gold);
        if (!string.IsNullOrEmpty(_message))
        {
            Label(_message, 1430, 970, 815, 37, HubUi.Mint);
        }
    }

    private void Encounter(string key, string name, int id, float y, bool bone = false)
    {
        var face = HubUi.Plate(_layout, key, 4, 486, y, 815, 101);
        HubUi.Art(face, "Portrait", Fellowship.Portrait(id), 114, 50, 95, 95);
        HubUi.Text(face, "Caption", name, 39, 449, 50, 572, 72, HubUi.Pale);
        HubUi.Bind(face, () => DeveloperMode.Encounter(id, bone));
    }

    private void Achievements()
    {
        var list = DeveloperMode.Achievements.Where(item => item.id != "Tavern").ToArray();
        int pages = Mathf.Max(1, (list.Length + PageSize - 1) / PageSize);
        _page = Mathf.Clamp(_page, 0, pages - 1);
        for (int i = 0; i < PageSize && i + _page * PageSize < list.Length; i++)
        {
            var item = list[i + _page * PageSize];
            bool complete = AchievementsManager.Instance.CheckAchievement(item.id);
            var row = HubUi.Plate(_layout, "DevGrant-" + item.id, complete ? 0 : 4, 510 + i % 2 * 900,
                425 + i / 2 * 131, 880, 119);
            HubUi.Art(row, "Icon", SagaArt.Insignia(complete ? 3 : 2), 104, 60, 70, 70);
            string goal = string.IsNullOrWhiteSpace(item.GoalTitle) ? item.description : item.GoalTitle;
            HubUi.Text(row, "Goal", goal, 34, 478, 42, 640, 47, complete ? HubUi.Mint : HubUi.Pale);
            HubUi.Text(row, "Id", item.id, 26, 478, 84, 640, 39, SagaMenu.Gold);
            HubUi.Bind(row, () =>
            {
                DeveloperMode.Grant(item.id);
                Draw();
            }).interactable = !complete;
        }
        Control("DevPrev", "Назад", 264, 970, 369, 102, () =>
        {
            _page--;
            Draw();
        }).interactable = _page > 0;
        Label($"{_page + 1} / {pages}", 595, 970, 252, 42, SagaMenu.Gold);
        Control("DevNext", "Дальше", 921, 970, 369, 102, () =>
        {
            _page++;
            Draw();
        }).interactable = _page + 1 < pages;
        Control("DevAll", "Открыть все квесты", 1498, 970, 690, 102, () =>
        {
            DeveloperMode.Grant();
            Draw();
        }, 0);
    }

    private Button Control(string key, string caption, float x, float y, float width, float height, UnityAction click, int plate = 4)
    {
        return HubUi.Action(_layout, key, plate, caption, x, y, width, height, click);
    }

    private void Label(string value, float x, float y, float width, float size, Color tint)
    {
        HubUi.Text(_layout, "Caption", value, size, x, y, width, size * 1.65f, tint);
    }
}
#endif
