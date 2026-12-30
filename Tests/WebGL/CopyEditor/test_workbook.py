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

    def styled(self, key, size=48, color="#ab00eF", text=None, previous=None):
        old = previous or self.rows[key]
        return self.send(dict(key=key, before=old["text"], beforeSize=old["size"], beforeColor=old["color"],
                              text=text if text is not None else old["text"], size=size, color=color))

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

    def test_style_saves_resets_and_rejects_stale_display(self):
        key = "EnemyAlmanac.19"
        result = self.styled(key)
        self.assertEqual((48, "#AB00EF", self.rows[key]["text"]), (result["size"], result["color"], result["text"]))
        with self.assertRaises(editor.xlsx.WorkbookConflict):
            self.styled(key, size=8)
        self.styled(key, 0, "авто", previous=result)
        self.assertEqual(self.rows, self.send({}))

    def test_style_and_text_commit_across_books(self):
        key = "card.fury1.info"
        self.assertEqual("Баланс", self.rows[key]["book"])
        value = self.rows[key]["text"] + "!"
        result = self.styled(key, 144, "#771aab", value)
        saved = self.send({})[key]
        self.assertEqual((144, "#771AAB", value), (saved["size"], saved["color"], saved["text"]))
        self.assertEqual(2, len(list((self.root / "backup").glob("*.xlsx"))))
        self.styled(key, 8, "авто", previous=result)
        self.assertEqual(8, self.send({})[key]["size"])

    def test_invalid_styles_never_write_either_workbook(self):
        for size, color in [(7, "авто"), (145, "авто"), (-1, "#DDAABB"), (9.5, "авто"),
                            (False, "авто"), (40, "<red>"), (40, "#ABC"), (40, "#001122FF"), (40, None)]:
            with self.assertRaises(editor.xlsx.WorkbookError):
                editor.style(size, color)
        with self.assertRaises(editor.xlsx.WorkbookError):
            self.styled("card.fury1.info", color="red", text=self.rows["card.fury1.info"]["text"] + "!")
        self.assertFalse((self.root / "backup").exists())

    def test_style_preserves_markup_and_substitutions(self):
        for key in ["Legends.Unlock", "feat.Hunger.info1"]:
            self.styled(key)
            saved = self.send({})[key]
            self.assertEqual(self.rows[key]["text"], saved["text"])
            with self.assertRaises(editor.xlsx.WorkbookError):
                self.styled(key, text="Потеряны теги и подстановки", previous=saved)


if __name__ == "__main__":
    unittest.main()
