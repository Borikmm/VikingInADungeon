"""Все операции записи выполняются в TemporaryDirectory, включая проверки на игровых книгах."""
from concurrent.futures import ThreadPoolExecutor
from hashlib import sha256
from io import BytesIO
import os
from pathlib import Path
import shutil
import tempfile
import unittest
from unittest.mock import patch
from xml.etree import ElementTree as ET
from zipfile import ZipFile, ZIP_DEFLATED

import xlsx_cells as xlsx


BOOKS = Path(__file__).resolve().parents[2] / "Assets" / "Resources" / "Баланс"
NS = "http://schemas.openxmlformats.org/spreadsheetml/2006/main"
REL = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"
XML = f"""<worksheet xmlns="{NS}" xmlns:other="urn:custom" other:attr="preserve">
  <sheetData><row r="2">
    <c r="A2" t="s"><v>0</v></c>
    <c r="B2" t="inlineStr"><is><r><t>Текст</t></r><r><t> 2</t></r></is></c>
    <!-- <c r="C2"><v>this is a comment</v></c> -->
    <c s='7' r='C2' other:attr='a > b'><v>1</v></c>
    <c r="D2" t="str"><f>CHOOSE(C2,"A","B")</f><v>A</v></c>
    <c r="E2" t="n"><v>3.5</v></c>
    <c r="F2"><f t="shared" ref="F2:F3" si="0">C2+1</f><v>2</v></c>
    <c r="G2"><f>CHOOSE(C2,"A","B")</f><v/></c>
    <c r="H2" t="str"><f>CHOOSE(C2,"A","B")</f></c>
    <c r="I2" t="b"><v>1</v></c>
    <c r="J2" t="str"><v>7</v></c>
    <c r="K2" s="23"/>
  </row><row r="3"><c r="F3"><f t="shared" si="0"/><v>1</v></c></row></sheetData>
  <extLst><other:c r="C2"><other:v>123</other:v></other:c></extLst>
</worksheet>"""


def fragment(path):
    """Минимальный набор частей для вариантов OOXML, отсутствующих в текущей книге."""
    with ZipFile(path, "w", ZIP_DEFLATED) as book:
        book.comment = b"keep comment"
        book.writestr("xl/workbook.xml", f"""<workbook xmlns="{NS}" xmlns:r="{REL}">
            <sheets><sheet name="Лист" sheetId="5" r:id="rSheet"/></sheets></workbook>""")
        book.writestr("xl/_rels/workbook.xml.rels", f"""<Relationships>
            <Relationship Id="rSheet" Type="{REL}/worksheet" Target="worksheets/sheet17.xml"/>
            <Relationship Id="rStr" Type="{REL}/sharedStrings" Target="/xl/strings.xml"/>
            </Relationships>""")
        book.writestr("xl/strings.xml", f"""<sst xmlns="{NS}"><si>
            <r><t>Первая</t></r><r><t> строка</t></r><rPh><t>skip</t></rPh></si></sst>""")
        book.writestr("xl/worksheets/sheet17.xml", XML)
        book.writestr("custom/untouched.bin", bytes(range(256)))


def extra_sheet(data, drop=None):
    output = BytesIO()
    with ZipFile(BytesIO(data)) as old, ZipFile(output, "w") as new:
        for part in old.namelist():
            if part == drop:
                continue
            content = old.read(part)
            if part == "xl/workbook.xml":
                content = content.replace(b"</sheets>", b'<sheet name="New" sheetId="6" r:id="rNew"/></sheets>')
            if part == "xl/_rels/workbook.xml.rels":
                link = f'<Relationship Id="rNew" Type="{REL}/worksheet" Target="worksheets/sheet18.xml"/>'
                content = content.replace(b"</Relationships>", link.encode()+b"</Relationships>")
            new.writestr(part, content)
        new.writestr("xl/worksheets/sheet18.xml", XML)
    return output.getvalue()


class BookTest(unittest.TestCase):
    def test_shared_rarity_cache_is_scoped_to_its_column_and_rows(self):
        groups = {}
        first = ET.fromstring('<f t="shared" si="0" ref="G2:G33">CHOOSE(F2,"A","B")</f>')
        rest = ET.fromstring('<f t="shared" si="0"/>')
        self.assertEqual(xlsx._shared_quality("G2", first, groups), first.text)
        self.assertEqual(xlsx._shared_quality("G33", rest, groups), 'CHOOSE(F33,"A","B")')
        for addr in ("G34", "G1", "D3"):
            self.assertEqual(xlsx._shared_quality(addr, rest, groups), "")
        self.assertEqual(xlsx._shared_quality("G3", rest, {}), "")

    def test_exact_filename_for_different_path_lengths(self):
        for size in range(1, 17):
            path = self.root / ("Проверка " + "я"*size + ".xlsx")
            path.write_bytes(self.before)
            updated = xlsx.commit(path, self.version, {"Лист": {"C2": size+1}}, self.backups)
            self.assertEqual(xlsx.load(path)[0], updated)
        self.assertEqual(len(list(self.root.glob("Проверка *"))), 16)

    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.path = self.root / "Проверка.xlsx"
        self.backups = self.root / "Резерв"
        fragment(self.path)
        self.before = self.path.read_bytes()
        self.version = xlsx.load(self.path)[0]

    def save(self, number=2, cache=None):
        return xlsx.commit(self.path, self.version, {"Лист": {"C2": number}}, self.backups, cache)

    def untouched(self):
        self.assertEqual(self.path.read_bytes(), self.before)
        self.assertEqual([f for f in self.root.rglob("*") if f.is_file()], [self.path])

    def test_load(self):
        version, sheets = xlsx.load(self.path)
        self.assertEqual(version, sha256(self.before).hexdigest())
        cells = sheets["Лист"]
        self.assertEqual(cells["A2"], "Первая строка")
        self.assertEqual(cells["B2"], "Текст 2")
        self.assertEqual(cells["E2"], 3.5)
        self.assertEqual(cells["D2"], xlsx.Formula('CHOOSE(C2,"A","B")', "A"))
        self.assertEqual(cells["F3"], xlsx.Formula("", 1))
        self.assertNotIn("K2", cells)

    def test_preserve_bytes_and_formula_cache(self):
        version = self.save(cache={"Лист": {"D2": "B", "F2": 3, "G2": "B", "H2": "B & <x>"}})
        self.assertEqual(xlsx.load(self.path)[0], version)
        self.assertNotEqual(version, self.version)
        backup, = self.backups.iterdir()
        self.assertEqual(backup.read_bytes(), self.before)
        expected = (XML.replace("<v>1</v></c>\n    <c r=\"D2\"", "<v>2</v></c>\n    <c r=\"D2\"")
                    .replace("<v>A</v>", "<v>B</v>").replace("C2+1</f><v>2", "C2+1</f><v>3")
                    .replace('<c r="G2">', '<c r="G2" t="str">').replace("<v/>", "<v>B</v>")
                    .replace("</f></c>", "</f><v>B &amp; &lt;x&gt;</v></c>"))
        with ZipFile(self.path) as after:
            self.assertEqual(after.comment, b"keep comment")
            self.assertEqual(after.read("custom/untouched.bin"), bytes(range(256)))
            self.assertEqual(after.read("xl/worksheets/sheet17.xml").decode(), expected)
        with self.assertRaises(xlsx.WorkbookConflict):
            self.save(4)
        self.assertEqual(list(self.backups.iterdir()), [backup])

    def test_text_replaces_only_the_selected_cells(self):
        edits = {"A2": '=SUM(C2:C3) & <x> "да"', "B2": " Текст {0}\r\nСердце 💙 ",
                 "J2": "42", "C2": 2}
        expected = xlsx.load(self.path)[1]
        expected["Лист"].update(edits)
        expected["Лист"]["D2"] = xlsx.Formula('CHOOSE(C2,"A","B")', "B")
        version = xlsx.commit(self.path, self.version, {"Лист": edits}, self.backups, {"Лист": {"D2": "B"}})
        self.assertEqual(xlsx.load(self.path), (version, expected))
        with ZipFile(self.path) as after, ZipFile(BytesIO(self.before)) as before:
            self.assertEqual(after.read("xl/strings.xml"), before.read("xl/strings.xml"))
            sheet = ET.fromstring(after.read("xl/worksheets/sheet17.xml"))
            for addr in ("A2", "B2", "J2"):
                cell = sheet.find(f'.//{{*}}c[@r="{addr}"]')
                self.assertEqual(cell.get("t"), "inlineStr")
                self.assertIsNone(cell.find("{*}f"))
                self.assertEqual(cell.findtext("{*}is/{*}t"), edits[addr])
        version = xlsx.commit(self.path, version, {"Лист": {"A2": "Без формулы"}}, self.backups)
        self.assertEqual(xlsx.load(self.path)[1]["Лист"]["A2"], "Без формулы")

    def test_text_rejects_mismatches_and_invalid_xml(self):
        for addr, value in [("D2", "Формула"), ("I2", "1"), ("A2", ""), ("A2", " "),
                            ("B2", "\x00"), ("B2", "\ud810"), ("A2", "🙂"*16384)]:
            with self.subTest(addr=addr, value=value[:5]), self.assertRaises(xlsx.WorkbookError):
                xlsx.commit(self.path, self.version, {"Лист": {"C2": 2, addr: value}}, self.backups)
        self.untouched()

    def test_pair_of_game_books(self):
        entries, expected = [], []
        for name in ("Баланс.xlsx", "Тексты.xlsx"):
            path = self.root / name
            shutil.copyfile(BOOKS / name, path)
            version, sheets = xlsx.load(path)
            talents = sheets["Таланты"]
            if name == "Баланс.xlsx":
                row = next(k[1:] for k, v in talents.items() if k.startswith("A") and v == "feat.Pierce")
                changes = {"D"+row: 27, "M"+row: "Удар сильнее на {0}."}
            else:
                row = next(k[1:] for k, v in talents.items() if k.startswith("A") and v == "feat.Pierce.effect")
                changes = {"C"+row: "Первый удар & победа"}
            talents.update(changes)
            entries.append((path, version, {"Таланты": changes}, {}))
            expected.append(sheets)
        versions = xlsx.commit_many(entries, self.backups)
        self.assertEqual(len(versions), 2)
        for (path, old_version, _, _), new_version, sheets in zip(entries, versions, expected):
            self.assertEqual(xlsx.load(path), (new_version, sheets))
            backup, = self.backups.glob(path.stem+"-*.xlsx")
            self.assertEqual(xlsx.load(backup)[0], old_version)

    def pair(self):
        other = self.root / "Тексты.xlsx"
        other.write_bytes(self.before)
        return [(self.path, self.version, {"Лист": {"C2": 2}}, None),
                (other, self.version, {"Лист": {"A2": "Изменено"}}, None)]

    def test_unchanged_book_is_checked_but_never_rewritten(self):
        first, (other, version, _, _) = self.pair()
        entry = (other, version, {}, {})
        marker = other.with_name("~$" + other.name)
        marker.touch()
        with self.assertRaises(xlsx.WorkbookBusy):
            xlsx.commit_many([first, entry], self.backups)
        marker.unlink()
        with self.assertRaises(xlsx.WorkbookConflict):
            xlsx.commit_many([first, (other, "old", {}, {})], self.backups)
        self.assertFalse(self.backups.exists())
        self.assertEqual(self.path.read_bytes(), self.before)
        old_stat = other.stat()
        versions = xlsx.commit_many([first, entry], self.backups)
        self.assertEqual(versions, [xlsx.load(self.path)[0], version])
        self.assertTrue(os.path.samestat(old_stat, other.stat()))
        backup, = self.backups.iterdir()
        self.assertTrue(backup.name.startswith(self.path.stem))

    def test_invalid_second_book_does_not_replace_first(self):
        first, (other, version, _, _) = self.pair()
        with self.assertRaises(xlsx.WorkbookError):
            xlsx.commit_many([first, (other, version, {"Лист": {"A2": 99}}, {})], self.backups)
        self.assertEqual(self.path.read_bytes(), self.before)
        self.assertEqual(other.read_bytes(), self.before)
        self.assertFalse(self.backups.exists())

    def test_external_lock_on_unchanged_book_aborts_transaction(self):
        first, (other, version, _, _) = self.pair()
        marker = other.with_name("~$" + other.name)
        replace = xlsx._replace

        def lock_other(temp, path):
            replace(temp, path)
            marker.touch()

        with patch.object(xlsx, "_replace", side_effect=lock_other), self.assertRaises(xlsx.WorkbookBusy):
            xlsx.commit_many([first, (other, version, {}, {})], self.backups)
        self.assertEqual(self.path.read_bytes(), self.before)
        self.assertEqual(other.read_bytes(), self.before)

    def test_second_replace_failure_restores_first_file(self):
        pair = self.pair()
        other = pair[1][0]
        replace = xlsx._replace
        replaced = []

        def fail_second(temp, path):
            if path == other:
                raise PermissionError("second")
            replace(temp, path)
            replaced.append(path)

        with patch.object(xlsx, "_replace", side_effect=fail_second), self.assertRaises(xlsx.WorkbookBusy):
            xlsx.commit_many(pair, self.backups)
        self.assertEqual(replaced, [self.path, self.path])
        self.assertEqual(self.path.read_bytes(), self.before)
        self.assertEqual(other.read_bytes(), self.before)
        self.assertEqual([p.read_bytes() for p in self.backups.iterdir()], [self.before]*2)
        self.assertFalse(list(self.root.glob("*.tmp")))

    def test_rollback_never_overwrites_a_third_party_change(self):
        pair = self.pair()
        other = pair[1][0]
        replace = xlsx._replace

        def concurrent_edit(temp, path):
            if path == other:
                self.path.write_bytes(b"new external file")
                raise PermissionError("second")
            replace(temp, path)

        with patch.object(xlsx, "_replace", side_effect=concurrent_edit):
            with self.assertRaisesRegex(xlsx.WorkbookConflict, "Резервные копии"):
                xlsx.commit_many(pair, self.backups)
        self.assertEqual(self.path.read_bytes(), b"new external file")
        self.assertEqual(other.read_bytes(), self.before)
        self.assertEqual([p.read_bytes() for p in self.backups.iterdir()], [self.before]*2)
        self.assertFalse(list(self.root.glob("*.tmp")))

    def test_real_game_book_copies(self):
        for name in ("Тексты", "Противники", "Баланс"):
            source = BOOKS / (name+".xlsx")
            copy = self.root / source.name
            shutil.copyfile(source, copy)
            version, sheets = xlsx.load(copy)
            self.assertTrue(sheets)
        changes, caches = {}, {}
        for sheet, column, result in (("Карточки", "C", "D"), ("Таланты", "F", "G")):
            cells = sheets[sheet]
            addr = next(k for k, v in cells.items() if k.startswith(result)
                        and isinstance(v, xlsx.Formula) and v.expression.startswith("CHOOSE("))
            key = column+addr[1:]
            new = 3 if cells[key] != 3 else 2
            label = "Редкая" if new == 3 else "Необычная"
            changes[sheet] = {key: new}
            caches[sheet] = {addr: label}
            cells[key] = new
            cells[addr] = xlsx.Formula(cells[addr].expression, label)
        updated = xlsx.commit(copy, version, changes, self.backups, formula_cache=caches)
        self.assertEqual(xlsx.load(copy), (updated, sheets))
        backup, = self.backups.iterdir()
        self.assertEqual(sha256(backup.read_bytes()).hexdigest(), version)
        with ZipFile(backup) as old, ZipFile(copy) as new:
            self.assertIsNone(new.testzip())
            self.assertEqual(new.namelist(), old.namelist())
            changed = [p for p in new.namelist() if new.read(p) != old.read(p)]
            self.assertEqual(len(changed), 2)
            self.assertTrue(all(p.startswith("xl/worksheets/sheet") for p in changed))

    def test_invalid_or_no_changes(self):
        for addr, value in [("A2", 7), ("B2", 7), ("C2", 1.5), ("C2", True), ("C2", "3"),
                            ("D2", 4), ("J2", 7), ("I2", 1), ("K2", 1), ("Z99", 7)]:
            with self.subTest(addr=addr, value=value), self.assertRaises(xlsx.WorkbookError):
                xlsx.commit(self.path, self.version, {"Лист": {"C2": 2, addr: value}}, self.backups)
        with self.assertRaises(xlsx.WorkbookError):
            self.save(cache={"Лист": {"A2": "B"}})
        self.assertEqual(self.save(1), self.version)
        self.untouched()

    def test_external_change(self):
        with ZipFile(self.path, "a") as archive:
            archive.comment = b"outside"
        self.before = self.path.read_bytes()
        with self.assertRaises(xlsx.WorkbookConflict):
            self.save()
        self.untouched()

    def test_excel_owner_file(self):
        marker = self.root / ("~$"+self.path.name)
        marker.touch()
        self.assertTrue(xlsx.is_busy(self.path))
        self.assertEqual(xlsx.load(self.path)[0], self.version)
        with self.assertRaises(xlsx.WorkbookBusy):
            self.save()
        marker.unlink()
        self.assertFalse(xlsx.is_busy(self.path))
        self.untouched()

    def test_open_handle_without_owner_file(self):
        with self.path.open("rb") as reader:
            if os.name != "nt":
                import fcntl
                fcntl.flock(reader, fcntl.LOCK_EX)
            self.assertTrue(xlsx.is_busy(self.path))
            with self.assertRaises(xlsx.WorkbookBusy):
                self.save()
        self.untouched()

    def test_interrupted_write_or_replace(self):
        for target in ("_replace", "os.fsync"):
            with patch("xlsx_cells."+target, side_effect=PermissionError), self.assertRaises(xlsx.WorkbookError):
                self.save()
            self.untouched()

    def test_marker_appearing_during_operation(self):
        marker = self.root / ("~$"+self.path.name)
        write = xlsx._write

        def late_marker(*args):
            marker.touch()
            return write(*args)

        with patch.object(xlsx, "_write", side_effect=late_marker), self.assertRaises(xlsx.WorkbookBusy):
            self.save()
        marker.unlink()
        self.untouched()

    def test_detect_mismatching_prepared_book(self):
        with patch.object(xlsx, "_patch", side_effect=lambda data, edits: data):
            with self.assertRaises(xlsx.WorkbookError):
                self.save()
        self.untouched()

    def test_parallel_saves(self):
        def attempt(n):
            try:
                return self.save(n)
            except (xlsx.WorkbookBusy, xlsx.WorkbookConflict):
                return None

        with ThreadPoolExecutor(2) as pool:
            successes = list(filter(None, pool.map(attempt, (2, 3))))
        self.assertEqual(successes, [xlsx.load(self.path)[0]])
        backup, = self.backups.iterdir()
        self.assertEqual(backup.read_bytes(), self.before)

    def test_unreadable_xlsx(self):
        self.before = b"not a workbook"
        self.path.write_bytes(self.before)
        with self.assertRaises(xlsx.WorkbookError):
            xlsx.load(self.path)
        self.untouched()

    def test_transform_add_sheet(self):
        updated = xlsx.transform(self.path, self.version, extra_sheet, self.backups)
        version, sheets = xlsx.load(self.path)
        self.assertEqual(updated, version)
        self.assertNotEqual(updated, self.version)
        self.assertEqual(sheets["Лист"], sheets["New"])
        backup, = self.backups.iterdir()
        self.assertEqual(backup.read_bytes(), self.before)
        with self.assertRaises(xlsx.WorkbookConflict):
            xlsx.transform(self.path, self.version, self.fail, self.backups)

    def test_transform_reject_loss_or_damage(self):
        for func in (lambda data: None, lambda data: b"damaged",
                     lambda data: extra_sheet(data, drop="custom/untouched.bin"),
                     lambda data: xlsx._prepare(data, {"Лист": {"C2": 7}}, {})):
            with self.assertRaises(xlsx.WorkbookError):
                xlsx.transform(self.path, self.version, func, self.backups)
            self.untouched()

    def test_transform_refuse_open_file_before_callback(self):
        marker = self.root / ("~$"+self.path.name)
        marker.touch()
        with self.assertRaises(xlsx.WorkbookBusy):
            xlsx.transform(self.path, self.version, self.fail, self.backups)
        marker.unlink()
        self.untouched()


if __name__ == "__main__":
    unittest.main()
