"""Параметры и тексты карты Викинга. Клиент передаёт ключи, адреса выбирает сервер."""
import json
from pathlib import Path
import re

import xlsx_cells as xlsx

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
BOOK = PROJECT / "Assets/Resources/Баланс/Баланс.xlsx"
TEXTS = "Тексты.xlsx"
NEW = "Новые таланты"
QUALITY = ["Обычная", "Необычная", "Редкая", "Эпическая", "Легендарная"]
# VikingRewardsManager.TalentInfo и SpeedInfo используют общую строку 69 для интервала.
CARD_LABELS = {
    "fury": (24, 25), "riposte": (27, 28), "swing": (30, 31), "guard": (41, 42),
    "bastion": (44, 45), "agility": (52, 69), "speed": (68, 69),
}
TEXT_FIELDS = {
    "name": ("Название", 80), "effect": ("Короткий эффект", 160), "template": ("Описание", 1000),
}
COMMON_TEXTS = {
    "Вылазка": ("Deep.Duration",),
    "Храм и вылазка": ("Temple.CooldownOne", "Temple.CooldownFew", "Temple.Cooldown", "Temple.ThorLimit"),
    "Таланты": ("feat.half", "feat.pushOne", "feat.pushTwo", "feat.limit", "feat.permanent"),
    "Уроки талантов": ("feat.wardOne", "feat.wardFew", "feat.wardMany", "feat.limitFew"),
    "Награды": ("VikingRewardsManager.02", "VikingRewardsManager.40",
                "VikingRewardsManager.56", "VikingRewardsManager.71"),
}
TOKEN = re.compile(r"\{[0-3]\}")
CLASS_FIELDS = {
    "swing": ("thrower.throw", "Урон броска за ранг"),
    "riposte": ("guardian.riposte", "Урон ответа за ранг"),
    "bastion": ("guardian.strength", "Блоков щитом"),
}
POWER = {
    "Gather": "Дальность сбора", "Cover": "Снижение урона", "Crowd": "Снижение урона", "Roll": "Врагов в ряд",
    "Pin": "Число целей", "Split": "Предел урона", "Chime": "Бонус к ответу",
    "Charge": "Бонус к урону", "Grit": "Бонус к взмаху", "Dent": "Бонус к удару",
    **dict.fromkeys(("Skin", "Rest", "Overflow", "Stock", "Breath"), "Синие сердца"),
}
# Сила в D есть и у этих действий, но её не читает бой.
NO_POWER = {"Chase", "Disarm", "Retreat", "Hook"}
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
    book = Path(book)
    version, sheets = xlsx.load(book)
    text_book = book.with_name(TEXTS)
    text_version, labels = xlsx.load(text_book)
    talent = table(sheets, "Таланты", "Уровень", True)
    card = table(sheets, "Карточки", "Редкость")
    path = table(sheets, "Классы", "Значение")
    economy = table(sheets, "Храм и экономика", "Значение")
    special = table(sheets, NEW, "Значение")
    label_row = {sheet: table(labels, sheet, "Текст") for sheet in COMMON_TEXTS}
    fields, ranks, values = {}, {}, {}
    raw = (HERE / "catalog.js").read_text(encoding="utf-8")
    catalog = json.loads(raw.split("const vikingCatalog = ", 1)[1].strip().rstrip(";"))

    def number(sheet, cell, low, high):
        v = sheets[sheet].get(cell)
        require(type(v) is int and low <= v <= high,
                f"В «{sheet}» {cell} требуется целое число от {low} до {high}.")
        return v

    def register(key, kind, label, file, sheet, cell, value, low, high):
        field = dict(kind=kind, label=label, file=file, sheet=sheet, cell=cell, value=value, min=low, max=high)
        require(fields.setdefault(key, field) == field, f"Параметр {key} встречается дважды.")
        if kind == "value":
            values[key] = value
        else:
            rank[kind] = value
        rank["fields"].append(key)

    def add(key, kind, label, sheet, cell, low, high):
        register(key, kind, label, book.name, sheet, cell, number(sheet, cell, low, high), low, high)

    def string(source, sheet, cell):
        value = source[sheet].get(cell)
        require(isinstance(value, str) and value.strip(), f"В «{sheet}» {cell} требуется текст.")
        return value

    def text(key, kind, sheet, balance_cell=None):
        label, maximum = TEXT_FIELDS[kind]
        if balance_cell is None:
            cell = "C" + label_row[sheet](key)
            source, file = labels, text_book
        else:
            cell = balance_cell
            source, file = sheets, book
        register(key, kind, label, file.name, sheet, cell, string(source, sheet, cell), 1, maximum)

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
                for kind, label in {**knobs, "rarity": "Редкость"}.items():
                    key = f"feat.{code}.{kind}{i}"
                    parameter(NEW, special(key), key, kind, label)
                text(f"feat.{code}.info{i}", "template", "Таланты")
            elif code in CARD_LABELS:
                name = code + str(i)
                n = card(name)
                if code in ("guard", "fury"):
                    knobs = (("pull", "Число целей", 1, 6), ("range", "Дальность клича", 2, 30)) if code == "fury" else (
                        ("guard", "Снижение урона", 1, 30), ("hits", "Защищённых ударов", 1, 30))
                    for (suffix, label, low, high), col, key_col in zip(knobs, "EF", "IJ"):
                        key = f"berserker.{suffix}{i}"
                        require(sheets["Карточки"].get(key_col+n) == key, f"Проверьте код {key}.")
                        add(key, "value", label, "Карточки", col+n, low, high)
                elif code in CLASS_FIELDS:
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
                text(f"card.{name}.info", "template", "Карточки", "K"+n)
            else:
                n = talent(("feat."+code, i))
                prefix = f"feat.{code}.{i}."
                infinite = 50 <= t["icon"] <= 54
                if infinite:
                    add(prefix+"power", "power", "Сила за ранг", "Таланты", "D"+n, 1, 999)
                elif code == "CheatDeath":
                    label = "Красных сердец" if i == 1 else "Доля максимума красных сердец, %"
                    add(prefix+"power", "power", label, "Таланты", "D"+n, 1, 100)
                    key = f"feat.CheatDeath.cooldown{i}"
                    parameter("Храм и экономика", economy(key), key, "value", "Перезарядка в этажах")
                elif code == "Thor":
                    add(prefix+"power", "power", "Урон молнии", "Таланты", "D"+n, 1, 999)
                    for level, title in ((4, "IV"), (5, "V")):
                        key = "temple.thor"+str(level)
                        parameter("Храм и экономика", economy(key), key, "value", "За вылазку при храме "+title)
                elif code in NO_POWER or (code == "Press" and i == 4):
                    rank["power"] = number("Таланты", "D"+n, 0, 999)
                else:
                    bounds = (1, 2) if code == "Roll" else (-1 if code == "Push" else 1 if code == "Gather" else 0, 999)
                    add(prefix+"power", "power", POWER.get(code, "Урон"), "Таланты", "D"+n, *bounds)
                if code == "Grit":
                    key = f"feat.Grit.cap{i}"
                    parameter("Классы", path(key), key, "value", "Предел прибавки за взмах")
                if code == "CheatDeath":
                    rank["uses"] = number("Таланты", "E"+n, 0, 0)
                else:
                    add(prefix+"uses", "uses", "Срабатываний за этаж", "Таланты", "E"+n, int(code == "Thor" or infinite), 100)
                quality("Таланты", n, prefix+"rarity")
                text(f"feat.{code}.info{i}", "template", "Таланты", "M"+n)
            if code in CARD_LABELS:
                title, effect = CARD_LABELS[code]
                text(f"VikingRewardsManager.{title}", "name", "Награды")
                text(f"VikingRewardsManager.{effect}", "effect", "Награды")
            else:
                text(f"feat.{code}.name", "name", "Таланты")
                text(f"feat.{code}.effect", "effect", "Таланты")

    texts = {key: string(labels, sheet, "C" + label_row[sheet](key))
             for sheet, keys in COMMON_TEXTS.items() for key in keys}
    return dict(version=version+":"+text_version, busy=xlsx.is_busy(book) or xlsx.is_busy(text_book),
                fields=fields, ranks=ranks, values=values, texts=texts)


def backup_dir(book):
    if Path(book).resolve() == BOOK:
        return PROJECT / "Logs/TalentBackups"
    return Path(book).parent / "backups"


def validate_text(field, value):
    label = field["label"]
    require(isinstance(value, str) and value.strip(), f"Заполните поле «{label}».")
    require(not re.search(r"[<>\x00-\x09\x0b-\x1f\x7f-\x9f\ud800-\udfff\ufffe\uffff]", value),
            f"Удалите разметку и служебные символы из поля «{label}».")
    require(field["kind"] == "template" or "\n" not in value, f"Запишите поле «{label}» в одну строку.")
    # Длина совпадает с ограничением браузера в единицах UTF-16.
    require(len(value.encode("utf-16-le")) <= 2 * field["max"], f'{label} — до {field["max"]} символов.')
    require(not re.search(r"[{}]", TOKEN.sub("", value))
            and sorted(TOKEN.findall(value)) == sorted(TOKEN.findall(field["value"])),
            f"Проверьте подстановки в поле «{label}». Сохраните все связанные значения.")


def save(book, version, changes):
    require(isinstance(changes, dict) and changes, "Список правок пуст.")
    book = Path(book)
    data = read(book)
    if version != data["version"]:
        raise xlsx.WorkbookConflict("Одна из книг изменилась. Сверьте правки со свежими значениями.")
    books = (book, book.with_name(TEXTS))
    cells = {path.name: {} for path in books}
    caches = {}
    for key, value in changes.items():
        f = data["fields"].get(key)
        require(f is not None, "Изменять можно только параметры талантов.")
        if f["kind"] in TEXT_FIELDS:
            validate_text(f, value)
        else:
            require(type(value) is int and f["min"] <= value <= f["max"],
                    f'{f["label"]} — целое число от {f["min"]} до {f["max"]}.')
        if value == f["value"]:
            continue
        sheet = f["sheet"]
        cells[f["file"]].setdefault(sheet, {})[f["cell"]] = value
        require(not f.get("unknownFormula"), "Проверьте формулу редкости на листе «"+sheet+"».")
        if "cache" in f:
            caches.setdefault(sheet, {})[f["cache"]] = QUALITY[value-1]
    # Проверить обе версии даже при изменении одной книги. Описание и число связаны.
    entries = [(path, digest, cells[path.name], caches if path == book else {})
               for path, digest in zip(books, version.split(":"))]
    result = xlsx.commit_many(entries, backup_dir(book))
    fresh = read(book)
    if fresh["version"] != ":".join(result):
        raise xlsx.WorkbookConflict("После записи одна из книг изменилась. Проверьте значения.")
    return fresh
