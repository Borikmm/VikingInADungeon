"""Read-only XLSX export for the offline Viking simulator. Python 3.9+, no packages."""

import argparse
import json
import posixpath
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from talent_book import NEW, SPECIAL_FIELDS


HERE = Path(__file__).resolve().parent
BOOKS = HERE.parents[1] / "Assets" / "Resources" / "Баланс"
TARGET = HERE / "equipment.js"


def workbook(name, sheets):
    """Keep actual column addresses even when Excel omits empty cells."""
    with ZipFile(BOOKS / (name + ".xlsx")) as book:
        def xml(path):
            return ET.fromstring(book.read(path))

        def rich_text(node):
            return "".join(part.text or "" for part in node.iterfind(".//{*}t"))

        strings = []
        if "xl/sharedStrings.xml" in book.namelist():
            strings = [rich_text(s) for s in xml("xl/sharedStrings.xml")]
        links = {e.get("Id"): e.get("Target") for e in xml("xl/_rels/workbook.xml.rels")}
        result = {}
        for sheet in xml("xl/workbook.xml").findall(".//{*}sheet"):
            label = sheet.get("name")
            if label not in sheets:
                continue
            ref = next(v for k, v in sheet.items() if k.endswith("}id"))
            path = posixpath.normpath(posixpath.join("xl", links[ref])).lstrip("/")
            rows = result[label] = []
            for record in xml(path).findall("./{*}sheetData/{*}row"):
                row = {}
                for cell in record.findall("{*}c"):
                    value = cell.findtext("{*}v") or ""
                    if cell.get("t") == "s":
                        value = strings[int(value)]
                    if cell.get("t") == "inlineStr":
                        value = rich_text(cell)
                    if value:
                        row[cell.get("r").rstrip("0123456789")] = value
                if row.get("A") and row["A"] != "Код":
                    rows.append(row)
        if set(sheets) != set(result):
            raise ValueError(f"{name} missing sheets: {set(sheets) - result.keys()}")
        return result


def export():
    params = ["Герои", "Классы", "Находки", "Лавка", "Храм и экономика", "Поле боя"]
    balance = workbook("Баланс", params + ["Помощники", "Таланты", "Карточки", NEW])
    labels = workbook("Тексты", ["Хаб", "Помощники", "Храм и вылазка", "Вылазка", "Награды"])
    texts = {r["A"]: r["C"] for rows in labels.values() for r in rows if "C" in r}
    values = {r["A"]: int(r["C"]) for sheet in params for r in balance[sheet]
              if r["A"].startswith(("viking.", "throw.", "path.", "berserker.", "guardian.",
                                    "thrower.", "feat.Grit.cap", "shop.", "potion.", "bomb.", "rune.", "draw.",
                                    "field.", "ach.FieldBarrel.", "temple.", "feat.CheatDeath.cooldown",
                                    "gold.runPercent"))}
    encounters = workbook("Противники", ["Встречи"])["Встречи"]
    values.update((row["A"], int(row["C"])) for row in encounters
                  if row["A"] in {"rescue.archerArrows", "rescue.archerRange"})
    for key in ("gold.runPercent", "rescue.archerArrows", "rescue.archerRange"):
        if key not in values:
            raise ValueError(f"Нет обязательного параметра {key}")
    cards = {}
    for r in balance["Карточки"]:
        for code, stat in [("I", "E"), ("J", "F")]:
            if code in r:
                values[r[code]] = int(r[stat])
        if r["A"] in "heal2 heal3 heal4 ward dash strike armor edge heart roger gold power".split():
            cards[r["A"]] = dict(name=r["B"], tier=int(r["C"]))
    cards["roger"]["effect"] = texts["VikingRewardsManager.87"]
    feats = {}
    for row in balance["Таланты"]:
        ranks = feats.setdefault(row["A"].removeprefix("feat."), [])
        if int(row["C"]) != len(ranks) + 1:
            raise ValueError(f"Bad rank sequence for {row['A']}")
        ranks.append(dict(power=int(row["D"]), uses=int(row["E"])))

    special = {r["A"]: int(r["C"]) for r in balance[NEW]}
    values.update((key, amount) for key, amount in special.items() if key.startswith("deep."))
    for row in balance["Таланты"]:
        if row["A"] in {"feat.HuntSeal", "feat.ThunderRing", "feat.SmokeTrail", "feat.ReturnBanner", "feat.FlameLegacy"}:
            feats[row["A"].removeprefix("feat.")][0]["template"] = row["M"]
    for code, (count, knobs) in SPECIAL_FIELDS.items():
        feats[code] = [{key: special[f"feat.{code}.{key}{i}"] for key in knobs}
                       for i in range(1, count+1)]

    def item(code, key, tier=None):
        prefix = "shop." + code
        initial = tier == 0
        name = texts[f"HubShop.{key}" if initial else f"Expedition.{key:02d}"]
        info = "" if initial else texts[f"Expedition.{key + 1:02d}"]
        if code in ("bomb", "power"):
            info = info.format(values["bomb.radius" if code == "bomb" else "potion.power"])
        return dict(id=code if tier is None else tier, name=name, description=info,
                    bonus=values.get(prefix + ".bonus", 0), life=values.get(prefix + ".life", 0),
                    price=values.get(prefix + ".price", 0), gems=values.get(prefix + ".gems", 0))

    allies = []
    levels = {r["A"]: r for r in balance["Помощники"]}
    for index, code in enumerate(["bjorn", "archer", "roger"]):
        ranks = []
        for level in range(1, 6):
            row = levels[f"ally.{index}.{level}"]
            ranks.append(dict(hp=int(row["C"]), damage=int(row["D"]), armor=int(row.get("E", 0)),
                              cooldown=int(row.get("F", 1)), gold=int(row.get("G", 0)),
                              gems=int(row.get("H", 0))))
        allies.append(dict(id=code, name=texts[f"Fellowship.{index + 1:02d}"], levels=ranks,
                           description=texts[f"CompanionPanel.{index + 4:02d}"]))

    gear = dict(
        skins=[item(f"skin{i}", k, i) for i, k in enumerate([39, 1, 3, 23, 25, 27])],
        axes=[item(f"axe{i}", k, i) for i, k in enumerate([41, 6, 9, 29, 31, 33])],
        items=[item(code, 13 + i * 2) for i, code in
               enumerate(["bomb", "immunity", "power", "armor"])],
        allies=allies,
        temple=[texts[f"Temple.Reward{i}"] for i in range(1, 6)]
    )
    return dict(values=values, cards=cards, feats=feats, gear=gear)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--write", action="store_true", help="Update equipment.js")
    mode.add_argument("--check", action="store_true", help="Check equipment.js (default)")
    args = parser.parse_args()
    output = ("// Снимок книг Баланс и Тексты. Обновление через export_equipment.py --write\n"
              "const ExpeditionData = " + json.dumps(export(), ensure_ascii=False, indent=2) + ";\n")
    if args.write:
        TARGET.write_bytes(output.encode("utf-8"))
    elif not TARGET.exists() or TARGET.read_text(encoding="utf-8") != output:
        raise SystemExit("equipment.js needs export_equipment.py --write")
    print("equipment.js OK")
