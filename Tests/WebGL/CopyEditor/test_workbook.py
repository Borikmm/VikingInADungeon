from pathlib import Path
import shutil
import tempfile
import unittest

import workbook as editor


class LocalCopyTests(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name)
        for book in ("Тексты.xlsx", "Баланс.xlsx"):
            shutil.copyfile(editor.DIRECTORY / book, self.root / book)
        self.rows = self.send({})

    def send(self, body):
        return editor.handle(body, self.root, self.root / "backup")

    def change(self, key, new):
        return self.send(dict(key=key, before=self.rows[key]["text"], text=new))

    def test_roundtrip_both_books_and_backup(self):
        for key in ["VikingSeal.Hint", next(k for k, r in self.rows.items() if r["book"] == "Баланс")]:
            value = self.rows[key]["text"] + "!"
            self.assertEqual(value, self.change(key, value)["text"])
            self.assertEqual(value, self.send({})[key]["text"])
            with self.assertRaises(editor.xlsx.WorkbookConflict):
                self.change(key, value)
        backups = list((self.root / "backup").glob("*.xlsx"))
        self.assertEqual(2, len(backups))
        for path in backups:
            name = path.stem.split("-")[0] + ".xlsx"
            self.assertEqual((editor.DIRECTORY / name).read_bytes(), path.read_bytes())

    def test_key_and_template_validation(self):
        for key, text in [("VikingRewardsManager.14", "нет значений"),
                          ("VikingSeal.Hint", "<b>добавлена разметка</b>"),
                          ("VikingSeal.Hint", "слово\0"),
                          ("VikingSeal.Hint", "  "),
                          ("VikingSeal.Hint", "лишняя {0}")]:
            with self.assertRaises(editor.xlsx.WorkbookError):
                self.change(key, text)
        for key in ["path.weapon", "../../settings", "Код", 1, []]:
            with self.assertRaises(editor.xlsx.WorkbookError):
                self.send(dict(key=key, before="1", text="2"))
        self.assertFalse((self.root / "backup").exists())

    def test_respect_talent_fields_and_noop(self):
        key = next(k for k in self.rows if k.startswith("feat.") and k.endswith(".name"))
        with self.assertRaises(ValueError):
            self.change(key, "а" * 81)
        self.change(key, self.rows[key]["text"])
        self.assertFalse((self.root / "backup").exists())


if __name__ == "__main__":
    unittest.main()
