"""Read the Unity workbooks without launching Excel. Requires only Python 3."""
import argparse
import json
import posixpath
import re
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile


HERE = Path(__file__).resolve().parent
BOOKS = HERE.parents[1] / "Assets" / "Resources" / "Баланс"
TARGET = HERE / "waves.js"


def rows(book, sheet):
    """Resolve the actual sheet path so reordering tabs doesn't change the export."""
    with ZipFile(BOOKS / (book + ".xlsx")) as archive:
        workbook = ET.fromstring(archive.read("xl/workbook.xml"))
        links = ET.fromstring(archive.read("xl/_rels/workbook.xml.rels"))
        tab = workbook.find(f".//{{*}}sheet[@name='{sheet}']")
        link_id = next(v for k, v in tab.attrib.items() if k.endswith("}id"))
        path = next(r.get("Target") for r in links if r.get("Id") == link_id)
        path = posixpath.normpath(posixpath.join("xl", path)).lstrip("/")
        strings = []
        if "xl/sharedStrings.xml" in archive.namelist():
            strings = ["".join(t.text or "" for t in entry.findall(".//{*}t"))
                       for entry in ET.fromstring(archive.read("xl/sharedStrings.xml"))]
        data = ET.fromstring(archive.read(path)).find("{*}sheetData")
        for line in data:
            if line.get("r") == "1":
                continue
            row = {}
            for cell in line.findall("{*}c"):
                column = re.match(r"[A-Z]+", cell.get("r")).group()
                value = cell.findtext("{*}v")
                if cell.get("t") == "s":
                    value = strings[int(value)]
                if cell.get("t") == "inlineStr":
                    value = "".join(t.text or "" for t in cell.findall(".//{*}t"))
                if value not in (None, ""):
                    row[column] = value
            if "A" in row:
                yield row


def numbers(row, columns):
    return [int(row[c]) for c in columns]


def snapshot():
    waves = {}
    for row in rows("Противники", "Этажи"):
        n = int(row["B"])
        if row["A"] != f"wave.{n}" or n in waves:
            raise ValueError(f"Этаж {n}. Проверьте код и уникальность строки")
        waves[n] = numbers(row, "CDEFGHIJKLMN")
    if set(waves) != set(range(1, 101)) - {20, 50, 100}:
        raise ValueError("Ожидалось 97 обычных этажей")
    stats = {r["A"]: numbers(r, "CD") for r in rows("Противники", "Характеристики")}
    tuning = {r["A"]: int(r["C"]) for sheet in ("Умения", "Встречи")
              for r in rows("Противники", sheet)
              if not r["A"].startswith(("rare.stone", "roger.bone"))}
    for sheet in ("Поле боя", "Храм и экономика", "Находки", "Новые таланты"):
        for row in rows("Баланс", sheet):
            key = row["A"]
            if key.startswith(("field.", "rune.", "deep.")) or key.startswith("ach.Field") and key.endswith(".floor"):
                tuning[key] = int(row["C"])
    events = {r["A"].split(".")[1]: numbers(r, "CDE") + [int(r.get(c, 0)) for c in "FGH"]
              for r in rows("Противники", "События")}
    allies = {r["A"]: [*numbers(r, "CD"), int(r.get("E", 0)), int(r.get("F", 1))]
              for r in rows("Баланс", "Помощники")}
    roger = next(r for r in rows("Баланс", "Карточки") if r["A"] == "roger")
    tuning["roger.hp"], tuning["roger.damage"] = numbers(roger, "EF")
    text = {r["A"]: r.get("C") for tab in ("Альманах", "Помощники") for r in rows("Тексты", tab)}
    names = {code: text[f"EnemyAlmanac.{i * 4 + 2:02}"]
             for i, code in enumerate(("warrior", "tank", "archer", "killer", "brute", "mage", "boss"))}
    names.update(frost=text["DungeonBoss.01"], fire=text["DungeonBoss.02"], hound=text["PartyHud.11"],
                 bjorn=text["Fellowship.01"], allyArcher=text["Fellowship.02"], roger=text["Fellowship.03"])
    if not all(names.values()) or len(allies) != 15 or len(events) != 4 or len(stats) != 22:
        raise ValueError("Проверьте названия, ранги, события и уровни помощников")
    groups = dict(waves=waves, stats=stats, tuning=tuning, events=events, allies=allies, names=names)
    sections = []
    for key, group in groups.items():
        items = [f'    "{name}": {json.dumps(value, ensure_ascii=False)}'
                 for name, value in sorted(group.items())]
        sections.append(f'  "{key}": {{\n' + ",\n".join(items) + "\n  }")
    return ('// Снимок генератора из книг игры. Обновить через export_floors.py --write\n'
            '// waves — столбцы C–N листа «Этажи», stats — здоровье и базовый урон.\n'
            '// events — столбцы C–H листа «События», allies — C–F листа «Помощники».\n'
            'const waveData = {\n' + ",\n".join(sections) + "\n};\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--check", action="store_true")
    mode.add_argument("--write", action="store_true")
    args = parser.parse_args()
    data = snapshot()
    if args.write:
        TARGET.write_bytes(data.encode("utf-8"))
    if TARGET.read_text(encoding="utf-8") != data:
        raise SystemExit("Данные поля отличаются от книг. Проверьте изменения перед --write.")
    print("waves.js OK")
