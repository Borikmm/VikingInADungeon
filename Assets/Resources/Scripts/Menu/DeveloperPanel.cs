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
    private int _talentPage;
    private RunSkills _talents = new();
    private HeroPath _path;
    private bool _archer;
    private bool _strong;
    private string _message;

    private static string Caption => DeveloperMode.Enabled
        ? DataBook.Text("DeveloperPanel.01", "Тестовый профиль")
        : DataBook.Text("DeveloperPanel.02", "Разработчик");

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
        var title = HubUi.Art(_layout, "Title", SagaArt.Trim(1), 960, 82, 671, 129);
        HubUi.Text(title.transform, "Heading", DataBook.Text("DeveloperPanel.03", "Разработчик"),
            65, 335, 62, 396, 82, SagaMenu.Cream, true);
        Control("DeveloperClose", DataBook.Text("DeveloperPanel.04", "Назад"), 211, 81, 310, 101, () =>
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        });
        var toggle = HubUi.Plate(_layout, "DeveloperToggle", testing ? 0 : 4, 1595, 81, 542, 106);
        HubUi.Text(toggle, "Label", DataBook.Text("DeveloperPanel.05", "Тестовый профиль"),
            33, 212, 53, 318, 81, SagaMenu.Cream);
        HubUi.Plate(toggle, "Track", testing ? 4 : 2, 448, 53, 112, 52);
        HubUi.Art(toggle, "Switch", SagaArt.Insignia(testing ? 3 : 2), testing ? 473 : 423, 53, 63, 63);
        HubUi.Bind(toggle, () =>
        {
            DeveloperMode.Switch(!testing);
            _section = Section.Quick;
            _talents = new RunSkills();
            _message = null;
            Draw();
        });
        if (!testing)
        {
            HubUi.Art(_layout, "Lock", SagaArt.Insignia(2), 960, 375, 262, 262);
            Label(DataBook.Text("DeveloperPanel.06", "Проверяй игру в отдельном профиле"), 960, 597, 1440, 55, SagaMenu.Gold);
            Label(DataBook.Text("DeveloperPanel.07", "Включи его вверху справа. Можно будет выбрать этаж, встретить помощников"),
                960, 708, 1640, 38, HubUi.Pale);
            Label(DataBook.Text("DeveloperPanel.08", "и открыть достижения. Твой обычный прогресс сохранится."),
                960, 770, 1600, 38, HubUi.Pale);
            return;
        }

        Label(DataBook.Text("DeveloperPanel.09", "Изменения остаются в тестовом профиле. Выключи его, чтобы вернуться в свою игру."),
            960, 180, 1720, 34, HubUi.Mint);
        Tab("DevQuick", DataBook.Text("DeveloperPanel.10", "Быстрый старт"), 365, Section.Quick);
        Tab("DevLate", DataBook.Text("DeveloperPanel.11", "Поздние события"), 960, Section.Late);
        Tab("DevAchievements", DataBook.Text("DeveloperPanel.12", "Достижения"), 1555, Section.Achievements);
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
            case Section.Talents:
                Talents();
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
        Label(DataBook.Format("DeveloperPanel.13", $"Этаж {_floor}"), 490, 411, 670, 52, SagaMenu.Gold);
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
        string strength = _floor == 1 ? DataBook.Text("DeveloperPanel.38", "Усиления со 2-го этажа") :
            _strong ? DataBook.Text("DeveloperPanel.14", "Усиления включены") : DataBook.Text("DeveloperPanel.15", "Усиления выключены");
        Control("DevStrong", strength, 490, 779, 816, 107, () =>
        {
            _strong = !_strong;
            Draw();
        }, _strong && _floor > 1 ? 0 : 4).interactable = _floor > 1;
        if (_floor == 1)
        {
            Label(DataBook.Text("DeveloperPanel.39", "Пройти босса можно уже с 1-го этажа"), 960, 863, 1570, 34, HubUi.Mint);
        }

        Label(DataBook.Text("DeveloperPanel.16", "Герой и путь"), 1415, 411, 810, 48, SagaMenu.Gold);
        AddPath("Viking", HeroPath.None, false, 1196, 517, 423);
        AddPath("Archer", HeroPath.None, true, 1634, 517, 423);
        if (_floor < 5)
        {
            Label(DataBook.Text("DeveloperPanel.17", "Пути доступны с 5-го этажа"), 1415, 699, 826, 38, HubUi.Pale);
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
            Label(_path == HeroPath.None ? DataBook.Text("DeveloperPanel.18", "Без специализации") :
                DataBook.Format("DeveloperPanel.19", $"Путь · {PathGuide.PathName(_path, _archer)}"), 1415, 867, 830, 34, HubUi.Mint);
        }
        if (_floor > 1)
        {
            int count = Feats.All.Count(f => _talents.Rank(f) > 0);
            Control("DevTalents", DataBook.Format("DeveloperPanel.40", $"Настроить таланты · {count}"),
                1415, 787, 830, 106, () =>
                {
                    _section = Section.Talents;
                    _talentPage = 0;
                    Draw();
                }, count > 0 ? 0 : 4);
        }

        Control("DevStart", DataBook.Format("DeveloperPanel.20", $"В бой · этаж {_floor}"), 365, 965, 572, 119,
            () => DeveloperMode.StartFloor(_floor, _path, _strong, false, _archer, _talents), 0);
        Control("DevBoss", DataBook.Format("DeveloperPanel.21", $"Пройти босса · {Campaign.Target(_floor)}"), 960, 965, 572, 119,
            () => DeveloperMode.StartFloor(_floor, _path, _strong, true, _archer, _talents), 2);
        Control("DevHub", DataBook.Text("DeveloperPanel.22", "В хаб"), 1555, 965, 572, 119, DeveloperMode.Hub);
    }

    private void SetFloor(int floor)
    {
        _floor = Mathf.Clamp(floor, 1, Campaign.Last);
        if (_floor < 5)
        {
            SetPath(HeroPath.None);
        }
        if (_floor == 1)
        {
            _talents = new RunSkills();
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
        _path = path;
        foreach (var feat in Feats.All)
        {
            if (Feats.Path(feat) != HeroPath.None && Feats.Path(feat) != path)
            {
                _talents.Ranks[(int)feat] = 0;
            }
        }
    }

    private void Talents()
    {
        var choices = Feats.All.Where(f => Feats.Path(f) == HeroPath.None || Feats.Path(f) == _path)
            .OrderBy(f => Feats.Path(f) == HeroPath.None).ToArray();
        int pages = (choices.Length + PageSize - 1) / PageSize;
        Label(DataBook.Text("DeveloperPanel.41", "Нажимай, чтобы поднять уровень. После максимума талант отключится."),
            960, 371, 1780, 32, HubUi.Mint);
        for (int i = 0; i < PageSize && i + _talentPage * PageSize < choices.Length; i++)
        {
            var feat = choices[i + _talentPage * PageSize];
            int rank = _talents.Rank(feat);
            var card = HubUi.Plate(_layout, "DevFeat-" + feat, rank > 0 ? 0 : 4, 510 + i % 2 * 900,
                464 + i / 2 * 120, 880, 111);
            HubUi.Art(card, "Icon", Feats.Icon(feat), 105, 55, 81, 81);
            HubUi.Text(card, "Name", Feats.Name(feat), 36, 406, 37, 494, 47, rank > 0 ? HubUi.Mint : HubUi.Pale);
            int group = Feats.Group(feat);
            string note = group > 0 ? DataBook.Format("DeveloperPanel.42", $"Один на выбор · группа {group}")
                : Feats.Path(feat) == HeroPath.None ? DataBook.Text("TalentOffers.05", "Общее умение") : PathGuide.PathName(_path, _archer);
            HubUi.Text(card, "Kind", note, 25, 406, 77, 493, 36, SagaMenu.Gold);
            HubUi.Text(card, "Rank", $"{rank}/{Feats.Max(feat)}", 39, 731, 55, 148, 60, HubUi.Pale);
            HubUi.Bind(card, () =>
            {
                if (group > 0)
                {
                    foreach (var other in choices)
                    {
                        if (other != feat && Feats.Group(other) == group)
                        {
                            _talents.Ranks[(int)other] = 0;
                        }
                    }
                }
                if (!_talents.Learn(feat))
                {
                    _talents.Ranks[(int)feat] = 0;
                }
                Draw();
            });
        }
        Control("DevFeatPrev", DataBook.Text("DeveloperPanel.35", "Назад"), 230, 971, 330, 102, () =>
        {
            _talentPage--;
            Draw();
        }).interactable = _talentPage > 0;
        Label($"{_talentPage + 1} / {pages}", 511, 971, 202, 42, SagaMenu.Gold);
        Control("DevFeatNext", DataBook.Text("DeveloperPanel.36", "Дальше"), 781, 971, 330, 102, () =>
        {
            _talentPage++;
            Draw();
        }).interactable = _talentPage + 1 < pages;
        Control("DevFeatClear", DataBook.Text("DeveloperPanel.43", "Сбросить"), 1170, 971, 388, 102, () =>
        {
            _talents = new RunSkills();
            Draw();
        }, 2);
        Control("DevFeatDone", DataBook.Text("DeveloperPanel.44", "Готово"), 1614, 971, 477, 102, () =>
        {
            _section = Section.Quick;
            Draw();
        }, 0);
    }

    private void Late()
    {
        Label(DataBook.Text("DeveloperPanel.23", "Начать со встречи"), 486, 416, 815, 45, SagaMenu.Gold);
        Label(DataBook.Text("DeveloperPanel.24", "Изменить профиль"), 1430, 416, 815, 45, SagaMenu.Gold);
        Encounter("DevBjorn", Fellowship.Name(0), 0, 530);
        Encounter("DevArcher", Fellowship.Name(1), 1, 647);
        Encounter("DevRoger", DataBook.Text("DeveloperPanel.25", "Роджер без кости"), 2, 764);
        Encounter("DevBone", DataBook.Text("DeveloperPanel.26", "Роджер с костью"), 2, 881, true);
        Control("DevRare", DataBook.Text("DeveloperPanel.27", "Редкие враги"), 218, 998, 281, 101, () => DeveloperMode.Encounter(3));
        Control("DevForge", DataBook.Text("Voyage16.Forge", "Кузница"), 493, 998, 245, 101, () => DeveloperMode.Encounter(4));
        Control("DevField", DataBook.Text("Voyage16.Field", "Поле боя"), 760, 998, 267, 101, () => DeveloperMode.Encounter(5));
        Control("DevSupplies", DataBook.Text("DeveloperPanel.28", "+10 000 золота и 30 камней"), 1430, 530, 815, 101, () =>
        {
            DeveloperMode.Supplies();
            _message = DataBook.Text("DeveloperPanel.29", "Запасы пополнены");
            Draw();
        });
        Control("DevRecruit", DataBook.Text("DeveloperPanel.30", "Позвать всех помощников"), 1430, 647, 815, 101, () =>
        {
            DeveloperMode.RecruitAll();
            _message = DataBook.Text("DeveloperPanel.31", "Все помощники в хабе");
            Draw();
        });
        Control("DevTree", DataBook.Text("DeveloperPanel.32", "Открыть всё древо"), 1430, 764, 815, 101, () =>
        {
            DeveloperMode.RevealTree();
            _message = DataBook.Text("DeveloperPanel.33", "Все описания открыты");
            Draw();
        });
        Label(DataBook.Format("DeveloperPanel.34", $"Золото · {Expedition.Gold}    Камни · {Fellowship.Stones}"),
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
        var list = DeveloperMode.Achievements.Where(item => item.id is not ("Test" or "Tavern")).ToArray();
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
        Control("DevPrev", DataBook.Text("DeveloperPanel.35", "Назад"), 264, 970, 369, 102, () =>
        {
            _page--;
            Draw();
        }).interactable = _page > 0;
        Label($"{_page + 1} / {pages}", 595, 970, 252, 42, SagaMenu.Gold);
        Control("DevNext", DataBook.Text("DeveloperPanel.36", "Дальше"), 921, 970, 369, 102, () =>
        {
            _page++;
            Draw();
        }).interactable = _page + 1 < pages;
        Control("DevAll", DataBook.Text("DeveloperPanel.37", "Открыть все достижения"), 1498, 970, 690, 102, () =>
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
