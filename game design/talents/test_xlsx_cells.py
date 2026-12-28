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
