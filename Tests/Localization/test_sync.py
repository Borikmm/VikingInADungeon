"""Read the real catalogs. All regression mutations stay in memory."""
import re
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Localization"))
import sync


class LocaleTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.codes, cls.values = sync.translations()
        cls.books = {name: sync.xlsx.load(sync.BOOKS / (name+".xlsx"))[1] for name in sync.NAMES}
        cls.rows = sync.source(cls.books)

    def test_all_keys_and_editions(self):
        self.assertEqual(self.values.keys(), self.rows.keys())
        self.assertEqual(self.codes[:2], ["ru", "en"])
        for lang in self.codes[1:]:
            self.assertEqual({}, sync.delta(self.rows, self.values, lang))
            for key, (_, source) in self.rows.items():
                sync.validate(key, source, self.values[key][lang], lang)
        self.assertEqual("Play", self.values["SagaMenu.01"]["en"])
        self.assertIn("feat.Pierce.info1", self.rows)
        self.assertIn("card.fury1.info", self.rows)
        self.assertIn("web.saveTitle", self.rows)

    def test_literal_game_keys_do_not_silently_use_the_russian_fallback(self):
        files = (sync.PROJECT / "Assets/Resources/Scripts").rglob("*.cs")
        for file in files:
            code = file.read_text(encoding="utf-8-sig", errors="replace")
            for key in re.findall(r'\bDataBook\.(?:Text|Format)\(\s*"([^"]+)"\s*,', code):
                self.assertIn(key, self.values, f"{file.name} uses missing translation {key}")
        for file in ("platform.js", "cloud.js", "index.html"):
            code = (sync.WEB.parent / file).read_text(encoding="utf-8")
            for key in re.findall(r'"(web\.[a-zA-Z0-9.]+)"', code):
                self.assertIn(key, self.values, f"{file} uses missing translation {key}")

    def test_only_new_and_edited_values_are_translated(self):
        changed = dict(self.rows)
        changed["SagaMenu.01"] = ("Меню", "Вперёд")
        changed["New.Label"] = ("Меню", "Ещё")
        del changed["SagaMenu.02"]
        jobs = sync.delta(changed, self.values, "en")
        self.assertEqual(set(jobs), {"SagaMenu.01", "New.Label"})
        self.assertEqual("Play", jobs["SagaMenu.01"]["previous"])
        with patch.object(sync, "translate", return_value={"0":"Go", "1":"More"}) as model:
            self.assertEqual(dict(sync.batches(jobs, "en")), {"SagaMenu.01":"Go", "New.Label":"More"})
            self.assertEqual(len(model.call_args.args[0]), 2)
        self.assertEqual(len(sync.delta(self.rows,self.values,"de")), len(self.rows))

    def test_balancing_does_not_invalidate_copy(self):
        ranks = self.books["Баланс"]["Таланты"]
        with patch.dict(ranks, D2=7):
            self.assertEqual(sync.delta(sync.source(self.books), self.values, "en"), {})

    def test_interrupted_translation_resumes_only_matching_valid_rows(self):
        tasks = {"one": {"source": "Ход"}, "two": {"source": "+{0} урона"}, "three": {"source": "Назад"}}
        with tempfile.TemporaryDirectory() as work:
            checkpoint = Path(work) / "pending-en-game.json"
            with patch.object(sync, "translate", return_value={"0":"Turn", "1":"Damage", "2":"Back"}):
                with self.assertRaises(ValueError):
                    dict(sync.batches(tasks, "en", checkpoint=checkpoint))
            tasks["three"]["source"] = "Закрыть"
            with patch.object(sync, "translate", return_value={"0":"+{0} damage", "1":"Close"}) as model:
                result = dict(sync.batches(tasks, "en", checkpoint=checkpoint))
                self.assertEqual(list(model.call_args.args[0].values()), [tasks["two"], tasks["three"]])
                self.assertEqual(result, {"one":"Turn", "two":"+{0} damage", "three":"Close"})

    def test_guardrails(self):
        sample = "Цель {0}\n<b>Урон +{1} на 2 хода</b>"
        sync.validate("sample", sample, "Damage +{1}\n<b>2 turns for {0}</b>", "en")
        for broken in ("", sample, "{0} {1}", "{0}\n<b>+{0} 2</b>", "{0}\n<b>+{1} 3</b>",
                       "{0}\n<b>+{1} 2", "{0}<b>+{1} 2</b>", "{0}\n<b>-{1} 2</b>",
                       "{0}\n<b>+{1}% 2</b>"):
            with self.assertRaises(ValueError):
                sync.validate("sample", sample, broken, "en")
        with self.assertRaises(ValueError):
            sync.validate("sample", sample, sample, "de")
        sync.validate("sample", sample, "Ціль {0}\n<b>Шкода +{1} на 2 ходи</b>", "uk")

    def test_locale_headers_are_safe_before_translation_or_writing_files(self):
        for extra in ({"E1":"../"}, {"E1":"fr", "F1":"fr"}, {"F1":"de"}, {"Q1":"tr"}, {"E1":" "}, {"E2":"xx"}):
            data = dict(A1="Key", B1="Section", C1="ru", D1="en", **extra)
            with patch.object(sync.xlsx, "load", return_value=(None, {"Переводы":data})):
                with self.assertRaises(ValueError):
                    sync.translations()


if __name__ == "__main__":
    unittest.main()
