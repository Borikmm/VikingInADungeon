"""Числовые параметры карты Викинга. Клиент передаёт ключи, адреса выбирает сервер."""
import json
from pathlib import Path
import re

import xlsx_cells as xlsx

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
BOOK = PROJECT / "Assets/Resources/Баланс/Баланс.xlsx"
NEW = "Новые таланты"
QUALITY = ["Обычная", "Необычная", "Редкая", "Эпическая", "Легендарная"]
CLASS_FIELDS = {
    "fury": ("berserker.fury", "Урон за ранг"),
    "guard": ("berserker.guard", "Защита за ранг"),
    "swing": ("thrower.throw", "Урон броска за ранг"),
    "riposte": ("guardian.riposte", "Урон ответа за ранг"),
    "bastion": ("guardian.strength", "Блоков щитом"),
}
POWER = {
    "Cover": "Снижение урона", "Crowd": "Снижение урона", "Roll": "Врагов в ряд",
    "Pin": "Число целей", "Split": "Предел урона", "Chime": "Бонус к ответу",
    "Charge": "Бонус к урону", "Grit": "Бонус к взмаху", "Dent": "Бонус к удару",
    **dict.fromkeys(("Skin", "Rest", "Overflow", "Stock", "Breath"), "Синие сердца"),
}
# Сила в D есть и у этих действий, но её не читает бой.
NO_POWER = {"Gather", "Chase", "Disarm", "Retreat", "Hook"}
GROWTH = {"step": "Убийств за шаг", "power": "Прибавка", "cap": "Предел прибавки"}
SPECIAL_FIELDS = {
    "Giant": (3, GROWTH), "Hunger": (2, GROWTH),
    "Lure": (2, {"arrows": "Стрелы лучника", "magic": "Выстрелы мага", "barrier": "Преграда врагам"}),
    "Call": (3, {"power": "Доп. блоки", "uses": "Возвратов за этаж"}),
}


def require(ok, message):
    if not ok:
        raise xlsx.WorkbookError(message)


def table(sheets, name, heading, ranked=False):
    cells = sheets.get(name, {})
    require(cells.get("A1") == "Код" and cells.get("C1") == heading,
            f"Проверьте шапку листа «{name}».")
    index = {}
    for addr, code in cells.items():
        if not re.fullmatch(r"A\d+", addr) or addr == "A1" or not code:
            continue
        n = addr[1:]
        key = (code, cells.get("C" + n)) if ranked else code
        require(key not in index, f"Дубликат в «{name}» — {code}, строка {n}.")
        index[key] = n

    def row(key):
        require(key in index, f"В «{name}» не найдено поле {key}. Обновите карту или книгу.")
        return index[key]
    return row


def read(book=BOOK):
    version, sheets = xlsx.load(book)
    talent = table(sheets, "Таланты", "Уровень", True)
    card = table(sheets, "Карточки", "Редкость")
    path = table(sheets, "Классы", "Значение")
    economy = table(sheets, "Храм и экономика", "Значение")
    special = table(sheets, NEW, "Значение")
    # Шаблоны этих талантов живут в «Текстах». Редактор меняет только «Баланс».
    texts = xlsx.load(BOOK.with_name("Тексты.xlsx"))[1]["Таланты"]
    labels = {code: texts.get("C" + addr[1:]) for addr, code in texts.items() if addr.startswith("A")}
    fields, ranks, values = {}, {}, {}
    raw = (HERE / "catalog.js").read_text(encoding="utf-8")
    catalog = json.loads(raw.split("const vikingCatalog = ", 1)[1].strip().rstrip(";"))

    def number(sheet, cell, low, high):
        v = sheets[sheet].get(cell)
        require(type(v) is int and low <= v <= high,
                f"В «{sheet}» {cell} требуется целое число от {low} до {high}.")
        return v

    def add(key, kind, label, sheet, cell, low, high):
        value = number(sheet, cell, low, high)
        field = dict(kind=kind, label=label, sheet=sheet, cell=cell, value=value, min=low, max=high)
        require(fields.setdefault(key, field) == field, f"Параметр {key} встречается дважды.")
        if kind == "value":
            values[key] = value
        else:
            rank[kind] = value
        rank["fields"].append(key)

    def parameter(sheet, n, key, kind, label):
        low = number(sheet, "D"+n, 0, 100000)
        high = number(sheet, "E"+n, 1, 100000)
        add(key, kind, label, sheet, "C"+n, low, high)

    def quality(sheet, n, key):
        col, cache = ("F", "G") if sheet == "Таланты" else ("C", "D")
        add(key, "rarity", "Редкость", sheet, col+n, 1, 5)
        formula = sheets[sheet].get(cache+n)
        expected = f'CHOOSE({col}{n},"' + '","'.join(QUALITY) + '")'
        if isinstance(formula, xlsx.Formula) and formula.expression == expected:
            fields[key]["cache"] = cache+n
        elif formula is not None:
            fields[key]["unknownFormula"] = True

    for suffix in ("common", "unusual", "rare", "epic", "legendary"):
        key = "draw." + suffix
        values[key] = number("Храм и экономика", "C"+economy(key), 1, 1000)
    for key in ("guardian.counter", "guardian.bossCounter", "guardian.health", "path.weapon",
                "berserker.health", "berserker.penalty", "berserker.heal"):
        n = path(key)
        low = number("Классы", "D"+n, 0, 100000)
        high = number("Классы", "E"+n, 1, 100000)
        values[key] = number("Классы", "C"+n, low, high)

    for t in catalog["talents"]:
        code = t["id"]
        ranks[code] = []
        for i in range(1, len(t["ranks"])+1):
            rank = {"fields": []}
            ranks[code].append(rank)
            if code in SPECIAL_FIELDS:
                count, knobs = SPECIAL_FIELDS[code]
                require(len(t["ranks"]) == count, f"Проверьте число рангов {code}.")
                rank["template"] = labels.get(f"feat.{code}.info{i}")
                rank["effect"] = labels.get(f"feat.{code}.effect")
                for kind, label in {**knobs, "rarity": "Редкость"}.items():
                    key = f"feat.{code}.{kind}{i}"
                    parameter(NEW, special(key), key, kind, label)
            elif code in CLASS_FIELDS or code in ("agility", "speed"):
                name = code + str(i)
                n = card(name)
                rank["template"] = sheets["Карточки"].get("K"+n)
                if code in CLASS_FIELDS:
                    key, label = CLASS_FIELDS[code]
                    parameter("Классы", path(key), key, "value", label)
                    if code == "bastion" and i == 2:
                        parameter("Классы", path("guardian.block"), "guardian.block", "value", "Защита за блок")
                else:
                    key = ("thrower.interval"+str(i) if code == "agility"
                           else "speed.interval" + ("" if i == 1 else "2"))
                    require(sheets["Карточки"].get("I"+n) == key, f"Проверьте код интервала {name}.")
                    add(key, "value", "Интервал в ходах", "Карточки", "E"+n, 1, 30)
                quality("Карточки", n, "card."+name+".rarity")
            else:
                n = talent(("feat."+code, i))
                prefix = f"feat.{code}.{i}."
                rank["template"] = sheets["Таланты"].get("M"+n)
                if code in NO_POWER:
                    rank["power"] = number("Таланты", "D"+n, 0, 999)
                else:
                    bounds = (1, 2) if code == "Roll" else (-1 if code == "Push" else 0, 999)
                    add(prefix+"power", "power", POWER.get(code, "Урон"), "Таланты", "D"+n, *bounds)
                add(prefix+"uses", "uses", "Срабатываний за этаж", "Таланты", "E"+n, 0, 100)
                quality("Таланты", n, prefix+"rarity")
            require(isinstance(rank["template"], str) and rank["template"].strip(),
                    f"В книге отсутствует описание {code} {i}.")

    return dict(version=version, busy=xlsx.is_busy(book), fields=fields, ranks=ranks, values=values)


def backup_dir(book):
    if Path(book).resolve() == BOOK:
        return PROJECT / "Logs/TalentBackups"
    return Path(book).parent / "backups"


def save(book, version, changes):
    require(isinstance(changes, dict) and changes, "Список правок пуст.")
    data = read(book)
    if version != data["version"]:
        raise xlsx.WorkbookConflict("Книга изменилась. Сверьте правки со свежими значениями.")
    cells, caches = {}, {}
    for key, value in changes.items():
        f = data["fields"].get(key)
        require(f is not None, "Изменять можно только параметры талантов.")
        require(type(value) is int and f["min"] <= value <= f["max"],
                f'{f["label"]} — целое число от {f["min"]} до {f["max"]}.')
        if value == f["value"]:
            continue
        sheet = f["sheet"]
        cells.setdefault(sheet, {})[f["cell"]] = value
        require(not f.get("unknownFormula"), "Проверьте формулу редкости на листе «"+sheet+"».")
        if "cache" in f:
            caches.setdefault(sheet, {})[f["cache"]] = QUALITY[value-1]
    result = xlsx.commit(book, version, cells, backup_dir(book), formula_cache=caches)
    fresh = read(book)
    if fresh["version"] != result:
        raise xlsx.WorkbookConflict("После записи книга изменилась. Проверьте значения.")
    return fresh
