"""Проверки схемы редактора на одноразовых копиях книги, без HTTP и запуска игры."""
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
        self.before = self.book.read_bytes()
        self.data = editor.read(self.book)
        self.fields = self.data["fields"]
        self.version = self.data["version"]
        self.backups = self.book.parent / "backups"

    def test_schema_and_shared_class_parameters(self):
        ranks = self.data["ranks"]
        sheets = xlsx.load(self.book)[1]
        self.assertEqual(len(self.fields), 346)
        self.assertEqual(len(ranks), 41)
        self.assertEqual(sum(map(len, ranks.values())), 125)
        self.assertEqual(sum(f["sheet"] == "Новые таланты" for f in self.fields.values()), 37)
        self.assertEqual(len({(f["sheet"], f["cell"]) for f in self.fields.values()}), len(self.fields))
        self.assertEqual({k for rows in ranks.values() for row in rows for k in row["fields"]}, set(self.fields))
        for key, f in self.fields.items():
            sheet, col, n = sheets[f["sheet"]], f["cell"][0], f["cell"][1:]
            code = sheet["A"+n]
            if f["sheet"] == "Таланты":
                kind = {"D": "power", "E": "uses", "F": "rarity"}[col]
                self.assertEqual(key, f"{code}.{sheet['C'+n]}.{kind}")
            elif f["sheet"] == "Карточки":
                self.assertEqual(key, {"C": f"card.{code}.rarity", "E": sheet.get("I"+n)}[col])
            else:
                self.assertEqual((key, col), (code, "C"))
        shared = {"fury": "berserker.fury", "guard": "berserker.guard", "swing": "thrower.throw",
                  "riposte": "guardian.riposte", "bastion": "guardian.strength"}
        for code, key in shared.items():
            for i, rank in enumerate(ranks[code], 1):
                keys = {key, f"card.{code}{i}.rarity"}
                if code == "bastion" and i == 2:
                    keys.add("guardian.block")
                self.assertEqual(set(rank["fields"]), keys)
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

    def test_bulk_roundtrip_and_unrelated_cells(self):
        expected = xlsx.load(self.book)[1]
        changes = {}
        labels = ["Обычная", "Необычная", "Редкая", "Эпическая", "Легендарная"]
        for key, field in self.fields.items():
            sheet, addr = field["sheet"], field["cell"]
            value = field["min"] if field["value"] != field["min"] else field["max"]
            self.assertNotEqual(value, field["value"])
            if field["kind"] == "rarity" and sheet in ("Таланты", "Карточки"):
                value = field["value"] % 5 + 1
                cache = ("G" if sheet == "Таланты" else "D") + addr[1:]
                self.assertEqual(field["cache"], cache)
                formula = expected[sheet][cache]
                expected[sheet][cache] = xlsx.Formula(formula.expression, labels[value-1])
            changes[key] = expected[sheet][addr] = value
        fresh = editor.save(self.book, self.version, changes)
        self.assertNotEqual(fresh["version"], self.version)
        self.assertEqual(xlsx.load(self.book), (fresh["version"], expected))
        self.assertEqual(changes, {k: v["value"] for k, v in fresh["fields"].items()})
        for rows in fresh["ranks"].values():
            for row in rows:
                for key in row["fields"]:
                    kind = fresh["fields"][key]["kind"]
                    result = fresh["values"][key] if kind == "value" else row[kind]
                    self.assertEqual(result, changes[key])
        self.assertEqual(editor.save(self.book, fresh["version"], changes), fresh)
        backup, = self.backups.iterdir()
        self.assertEqual(backup.read_bytes(), self.before)

    def test_reject_whole_batch(self):
        valid = {"feat.Pierce.1.power": (self.fields["feat.Pierce.1.power"]["value"]+1) % 1000}
        invalid = [("feat.Roll.1.power", 0), ("feat.Roll.3.power", 3), ("feat.Roll.2.uses", 101), ("feat.Gather.1.power", 3), ("draw.rare", 10),
                   ("Таланты!D2", 7), ("feat.Push.1.power", -2), ("feat.Split.1.power", -1),
                   ("feat.Split.1.uses", 101), ("card.fury1.rarity", 6), ("feat.Push.1.rarity", 0),
                   ("thrower.interval4", 31), ("guardian.block", self.fields["guardian.block"]["max"]+1)]
        invalid += [("feat.Split.1.power", value) for value in (True, None, "4", 2.5, 1000)]
        for key, value in invalid:
            with self.subTest(key=key, value=value), self.assertRaises(xlsx.WorkbookError):
                editor.save(self.book, self.version, {**valid, key: value})
        self.assertEqual(self.book.read_bytes(), self.before)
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
