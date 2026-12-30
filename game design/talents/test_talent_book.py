"""Проверки схемы редактора на одноразовых копиях обеих книг без HTTP и запуска игры."""
from collections import Counter
from pathlib import Path
import shutil
import tempfile
import unittest
from zipfile import ZipFile

import talent_book as editor
import xlsx_cells as xlsx


class TalentBookTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.book = Path(temp.name) / editor.BOOK.name
        shutil.copyfile(editor.BOOK, self.book)
        self.texts = self.book.with_name(editor.TEXTS)
        shutil.copyfile(editor.BOOK.with_name(editor.TEXTS), self.texts)
        self.before = self.book.read_bytes()
        self.before_texts = self.texts.read_bytes()
        self.data = editor.read(self.book)
        self.fields = self.data["fields"]
        self.version = self.data["version"]
        self.backups = self.book.parent / "backups"

    def test_schema_and_shared_class_parameters(self):
        ranks = self.data["ranks"]
        sheets = xlsx.load(self.book)[1]
        numbers = {k: f for k, f in self.fields.items() if isinstance(f["value"], int)}
        self.assertEqual(len(numbers), 380)
        self.assertEqual(len(ranks), 43)
        self.assertEqual(sum(map(len, ranks.values())), 132)
        self.assertEqual(sum(f["sheet"] == "Новые таланты" for f in self.fields.values()), 37)
        self.assertEqual(len({(f["file"], f["sheet"], f["cell"]) for f in self.fields.values()}), len(self.fields))
        self.assertEqual({k for rows in ranks.values() for row in rows for k in row["fields"]}, set(self.fields))
        for key, f in numbers.items():
            self.assertEqual(f["file"], self.book.name)
            sheet, col, n = sheets[f["sheet"]], f["cell"][0], f["cell"][1:]
            code = sheet["A"+n]
            if f["sheet"] == "Таланты":
                kind = {"D": "power", "E": "uses", "F": "rarity"}[col]
                self.assertEqual(key, f"{code}.{sheet['C'+n]}.{kind}")
            elif f["sheet"] == "Карточки":
                self.assertEqual(key, {"C": f"card.{code}.rarity", "E": sheet.get("I"+n), "F": sheet.get("J"+n)}[col])
            else:
                self.assertEqual((key, col), (code, "C"))
        for name, first, second in [("guard", "guard", "hits"), ("fury", "pull", "range")]:
            self.assertEqual(len(ranks[name]), 4)
            for i, row in enumerate(ranks[name], 1):
                self.assertIn(f"berserker.{first}{i}", row["fields"])
                self.assertIn(f"berserker.{second}{i}", row["fields"])
        self.assertNotIn("feat.Press.4.power", numbers)
        for i, row in enumerate(ranks["CheatDeath"], 1):
            self.assertIn(f"feat.CheatDeath.cooldown{i}", row["fields"])
            self.assertNotIn(f"feat.CheatDeath.{i}.uses", numbers)
            self.assertEqual(numbers[f"feat.CheatDeath.{i}.power"]["max"], 100)
        for key in ("temple.thor4", "temple.thor5", "feat.Thor.1.uses"):
            self.assertIn(key, ranks["Thor"][0]["fields"])
        self.assertEqual(len(ranks["Overflow"]), 3)
        for i in range(1, 4):
            self.assertIn(f"feat.Grit.cap{i}", ranks["Grit"][i-1]["fields"])
            self.assertIn(f"feat.Gather.{i}.power", ranks["Gather"][i-1]["fields"])
        shared = {"swing": "thrower.throw",
                  "riposte": "guardian.riposte", "bastion": "guardian.strength"}
        for code, key in shared.items():
            for i, rank in enumerate(ranks[code], 1):
                keys = {key, f"card.{code}{i}.rarity"}
                if code == "bastion" and i == 2:
                    keys.add("guardian.block")
                self.assertEqual(set(rank["fields"]).intersection(numbers), keys)
        for i, rank in enumerate(ranks["agility"], 1):
            self.assertIn(f"thrower.interval{i}", rank["fields"])
        for rank, key in zip(ranks["speed"], ("speed.interval", "speed.interval2")):
            self.assertIn(key, rank["fields"])
        for name, count in (("Giant", 3), ("Hunger", 2), ("Lure", 2), ("Call", 3)):
            self.assertEqual(len(ranks[name]), count)
            for i, row in enumerate(ranks[name], 1):
                self.assertIn(f"feat.{name}.rarity{i}", row["fields"])
                self.assertTrue(row["template"] and row["effect"])
        self.assertEqual(len(ranks["bastion"]), 3)
        self.assertEqual(len(ranks["Roll"]), 3)
        for i, row in enumerate(ranks["Roll"], 1):
            self.assertIn(f"feat.Roll.{i}.uses", row["fields"])
            power = self.fields[f"feat.Roll.{i}.power"]
            self.assertEqual((power["min"], power["max"]), (1, 2))

    def test_text_addresses_and_shared_labels(self):
        labels = xlsx.load(self.texts)[1]
        sheets = xlsx.load(self.book)[1]
        strings = {k: f for k, f in self.fields.items() if isinstance(f["value"], str)}
        self.assertEqual(Counter(f["kind"] for f in strings.values()), {"name": 43, "effect": 42, "template": 132})
        for key, field in strings.items():
            self.assertRegex(key, r"^[A-Za-z0-9._-]+$")
            sheet, addr = field["sheet"], field["cell"]
            n = addr[1:]
            if field["file"] == self.texts.name:
                self.assertEqual(addr[0], "C")
                self.assertEqual(labels[sheet]["A"+n], key)
                cells = labels[sheet]
            else:
                self.assertEqual(field["file"], self.book.name)
                self.assertEqual(field["kind"], "template")
                cells = sheets[sheet]
                if sheet == "Карточки":
                    self.assertEqual((addr[0], key), ("K", f"card.{cells['A'+n]}.info"))
                else:
                    self.assertEqual((sheet, addr[0], key), ("Таланты", "M", f"{cells['A'+n]}.info{cells['C'+n]}"))
            self.assertEqual(field["value"], cells[addr])
        for rows in self.data["ranks"].values():
            for row in rows:
                keys = [k for k in row["fields"] if k in strings]
                self.assertCountEqual([strings[k]["kind"] for k in keys], ["name", "effect", "template"])
                for key in keys:
                    self.assertEqual(row[strings[key]["kind"]], strings[key]["value"])
        for talent in ("agility", "speed"):
            for row in self.data["ranks"][talent]:
                self.assertIn("VikingRewardsManager.69", row["fields"])
        self.assertEqual(set(self.data["texts"]), {k for names in editor.COMMON_TEXTS.values() for k in names})
        self.assertFalse(set(self.data["texts"]).intersection(self.fields))

    def test_bulk_roundtrip_and_unrelated_cells(self):
        expected = {book.name: xlsx.load(book)[1] for book in (self.book, self.texts)}
        changes = {}
        labels = ["Обычная", "Необычная", "Редкая", "Эпическая", "Легендарная"]
        for key, field in self.fields.items():
            sheet, addr = field["sheet"], field["cell"]
            if field["kind"] in editor.TEXT_FIELDS:
                value = field["value"] + " & «тест»"
            else:
                value = field["min"] if field["value"] != field["min"] else field["max"]
            self.assertNotEqual(value, field["value"])
            cells = expected[field["file"]][sheet]
            if field["kind"] == "rarity" and sheet in ("Таланты", "Карточки"):
                value = field["value"] % 5 + 1
                cache = ("G" if sheet == "Таланты" else "D") + addr[1:]
                self.assertEqual(field["cache"], cache)
                formula = cells[cache]
                cells[cache] = xlsx.Formula(formula.expression, labels[value-1])
            changes[key] = cells[addr] = value
        fresh = editor.save(self.book, self.version, changes)
        self.assertNotEqual(fresh["version"], self.version)
        for book in (self.book, self.texts):
            self.assertEqual(xlsx.load(book)[1], expected[book.name])
        self.assertEqual(changes, {k: v["value"] for k, v in fresh["fields"].items()})
        for rows in fresh["ranks"].values():
            for row in rows:
                for key in row["fields"]:
                    kind = fresh["fields"][key]["kind"]
                    result = fresh["values"][key] if kind == "value" else row[kind]
                    self.assertEqual(result, changes[key])
        self.assertEqual(editor.save(self.book, fresh["version"], changes), fresh)
        self.assertCountEqual([backup.read_bytes() for backup in self.backups.iterdir()],
                              [self.before, self.before_texts])

    def test_single_text_file_update_and_shared_effect(self):
        before = self.data["ranks"]
        changes = {
            "VikingRewardsManager.69": "Действуй дважды каждый {0}-й ход",
            "feat.Giant.name": "Здоровье великана",
            "feat.Giant.info1": "+{0} здоровья за {1} убийств.\nДо {2}.",
        }
        fresh = editor.save(self.book, self.version, changes)
        self.assertNotEqual(fresh["version"], self.version)
        self.assertEqual(self.book.read_bytes(), self.before)
        self.assertEqual(fresh, editor.read(self.book))
        after = fresh["ranks"]
        for talent in ("agility", "speed"):
            for row in after[talent]:
                self.assertEqual(row["effect"], changes["VikingRewardsManager.69"])
        for row in after["Giant"]:
            self.assertEqual(row["name"], changes["feat.Giant.name"])
        self.assertEqual(after["Giant"][0]["template"], changes["feat.Giant.info1"])
        self.assertEqual(after["Giant"][1]["template"], before["Giant"][1]["template"])
        backup, = self.backups.iterdir()
        self.assertEqual(backup.read_bytes(), self.before_texts)

    def test_missing_local_text_book_never_uses_project_workbook(self):
        self.texts.unlink()
        with self.assertRaises(xlsx.WorkbookError):
            editor.read(self.book)
        with self.assertRaises(xlsx.WorkbookError):
            editor.save(self.book, self.version, {"feat.Pierce.name": "Проверка"})
        self.assertEqual(self.book.read_bytes(), self.before)
        self.assertFalse(self.backups.exists())

    def test_reject_whole_batch(self):
        valid = {"feat.Pierce.1.power": (self.fields["feat.Pierce.1.power"]["value"]+1) % 1000}
        invalid = [("feat.Roll.1.power", 0), ("feat.Roll.3.power", 3), ("feat.Roll.2.uses", 101), ("feat.Gather.1.power", 0), ("berserker.pull4", 7), ("berserker.range1", 1), ("draw.rare", 10),
                   ("Таланты!D2", 7), ("feat.Push.1.power", -2), ("feat.Split.1.power", -1),
                   ("feat.Split.1.uses", 101), ("card.fury1.rarity", 6), ("feat.Push.1.rarity", 0),
                   ("thrower.interval4", 31), ("guardian.block", self.fields["guardian.block"]["max"]+1)]
        invalid += [("feat.Split.1.power", value) for value in (True, None, "4", 2.5, 1000)]
        invalid += [("feat.Split.name", value) for value in
                    (True, None, 4, "", "  ", "строка\nвторая", "<b>текст</b>", "\x00", "\ud800", "а"*81, "🛡"*41)]
        invalid += [("feat.Pierce.info1", value) for value in
                    ("{0}{0}", "{0} {1}", "{0", "{0} {9}", "{0}{", "{{0}}", "Урон 7", "{0:0}")]
        invalid += [("feat.Giant.info1", "{0} {1}"), ("VikingRewardsManager.69", "Каждый ход"),
                    ("feat.Split.effect", "{0}"), ("feat.half", "Изменить глобальный текст")]
        for key, value in invalid:
            with self.subTest(key=key, value=value), self.assertRaises(xlsx.WorkbookError):
                editor.save(self.book, self.version, {**valid, key: value})
        self.assertEqual(self.book.read_bytes(), self.before)
        self.assertEqual(self.texts.read_bytes(), self.before_texts)
        self.assertFalse(self.backups.exists())

    def test_text_conflict_prevents_numeric_save(self):
        with ZipFile(self.texts, "a") as archive:
            archive.comment = b"external edit"
        outside = self.texts.read_bytes()
        with self.assertRaises(xlsx.WorkbookConflict):
            editor.save(self.book, self.version, {"feat.Pierce.1.power": 42})
        self.assertEqual(self.book.read_bytes(), self.before)
        self.assertEqual(self.texts.read_bytes(), outside)
        self.assertFalse(self.backups.exists())

    def test_external_change_not_overwritten(self):
        with ZipFile(self.book, "a") as archive:
            archive.comment = b"external edit"
        outside = self.book.read_bytes()
        with self.assertRaises(xlsx.WorkbookConflict):
            editor.save(self.book, self.version, {"feat.Push.1.power": -1, "card.fury1.rarity": 5})
        self.assertEqual(self.book.read_bytes(), outside)
        self.assertFalse(self.backups.exists())

    def test_unknown_formula_stops_entire_save(self):
        modified = self.book.with_name("temporary.xlsx")
        with ZipFile(self.book) as src, ZipFile(modified, "w") as dst:
            for name in src.namelist():
                dst.writestr(name, src.read(name).replace(b"CHOOSE(", b"OTHER("))
        outside = modified.read_bytes()
        version = editor.read(modified)["version"]
        with self.assertRaises(xlsx.WorkbookError):
            editor.save(modified, version, {"feat.Push.1.power": -1,
                                           "card.fury1.rarity": self.fields["card.fury1.rarity"]["value"] % 5+1})
        self.assertEqual(modified.read_bytes(), outside)
        self.assertFalse(self.backups.exists())


if __name__ == "__main__":
    unittest.main()
