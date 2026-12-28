"""Точечная правка значений в существующих XLSX. Python 3.9+, без Excel и пакетов.

Адреса, игровые коды и допустимые диапазоны проверяет вызывающая сторона.
Формулы не вычисляются. Для известной формулы можно явно передать новый кеш.
"""
from contextlib import contextmanager
from copy import copy
from dataclasses import dataclass
from datetime import datetime
import hashlib
from io import BytesIO
import math
import os
from pathlib import Path
import posixpath
import re
import stat
import tempfile
from xml.etree import ElementTree as ET
from xml.parsers import expat
from xml.sax.saxutils import escape
from zipfile import BadZipFile, ZipFile
from zlib import error as CompressionError


class WorkbookError(ValueError):
    """Формат книги или запрос не позволяют безопасно сохранить данные."""


class WorkbookBusy(WorkbookError):
    """Книга открыта в Excel или занята другим процессом."""


class WorkbookConflict(WorkbookError):
    """После загрузки изменилась версия файла."""


@dataclass(frozen=True)
class Formula:
    expression: str
    cached: object


def _version(data):
    return hashlib.sha256(data).hexdigest()


def _rich_text(node):
    # Не включать подсказки для чтения иероглифов (rPh).
    if node is None:
        return ""
    runs = node.findall("./{*}t") + node.findall("./{*}r/{*}t")
    return "".join(t.text or "" for t in runs)


def _cell_value(cell, strings):
    kind = cell.get("t", "n")
    raw = cell.findtext("{*}v")
    if kind == "inlineStr":
        return _rich_text(cell.find("{*}is"))
    if not raw:
        return None
    if kind == "s":
        index = int(raw)
        if not 0 <= index < len(strings):
            raise WorkbookError("Неверный номер общей строки XLSX.")
        return strings[index]
    if kind == "b":
        return raw == "1"
    if kind != "n":
        return raw
    if re.fullmatch(r"[+-]?[0-9]+", raw):
        return int(raw)
    value = float(raw)
    if not math.isfinite(value):
        raise WorkbookError("Некорректное число в XLSX.")
    return int(value) if value.is_integer() else value


def _read(data):
    """Привязка по r:id сохраняется при перестановке вкладок в Excel."""
    with ZipFile(BytesIO(data)) as book:
        def xml(path):
            source = book.read(path)
            if b"<!DOCTYPE" in source:
                raise WorkbookError("Книга содержит нестандартное объявление XML.")
            return ET.fromstring(source)

        if len(set(book.namelist())) != len(book.infolist()):
            raise WorkbookError("В архиве XLSX есть повторяющиеся части.")
        links = {}
        shared = "xl/sharedStrings.xml"
        for link in xml("xl/_rels/workbook.xml.rels"):
            if link.get("TargetMode") == "External":
                continue
            path = posixpath.normpath(posixpath.join("xl", link.attrib["Target"])).lstrip("/")
            links[link.attrib["Id"]] = path
            if link.get("Type", "").endswith("/sharedStrings"):
                shared = path
        strings = [_rich_text(node) for node in xml(shared)] if shared in book.namelist() else []
        sheets, paths = {}, {}
        for tab in xml("xl/workbook.xml").findall("./{*}sheets/{*}sheet"):
            name = tab.attrib["name"]
            ref = next((v for k, v in tab.items() if k.endswith("}id")), None)
            path = links[ref]
            if name in sheets or path in paths.values():
                raise WorkbookError("В книге повторяется лист.")
            paths[name] = path
            values = sheets[name] = {}
            for cell in xml(path).iterfind("./{*}sheetData/{*}row/{*}c"):
                addr = cell.attrib["r"]
                if addr in values:
                    raise WorkbookError(f"Повтор ячейки {name}!{addr}.")
                value = _cell_value(cell, strings)
                formula = cell.find("{*}f")
                if formula is not None:
                    value = Formula(formula.text or "", value)
                if value is not None:
                    values[addr] = value
        return paths, sheets


@contextmanager
def _errors():
    try:
        yield
    except WorkbookError:
        raise
    except (PermissionError, BlockingIOError) as error:
        raise WorkbookBusy("Нет доступа к книге. Закройте Excel и проверьте права на запись.") from error
    except (BadZipFile, CompressionError, ET.ParseError, expat.ExpatError, KeyError, ValueError, OSError,
            RuntimeError, EOFError) as error:
        raise WorkbookError(f"Ошибка работы с XLSX — {error}") from error


def load(path):
    """Вернуть SHA-256 исходного файла и непустые ячейки по листам и адресам."""
    with _errors():
        data = Path(path).read_bytes()
        return _version(data), _read(data)[1]


# Байт в исходном XML ищем парсером. Сериализация всего листа меняет префиксы
# и может испортить ссылки на расширения Excel в mc:Ignorable.
_TAG = re.compile(rb"""<([^\s/>]+)(?:"[^"]*"|'[^']*'|[^"'>])*>""")


def _patch(xml, updates):
    parser = expat.ParserCreate(namespace_separator="|")
    stack, edits, seen = [], [], set()
    target = None
    value_start = None

    def start(name, attrs):
        nonlocal target, value_start
        stack.append(name.rsplit("|", 1)[-1])
        if stack == ["worksheet", "sheetData", "row", "c"]:
            addr = attrs.get("r")
            if addr not in updates:
                return
            if addr in seen:
                raise WorkbookError(f"Неоднозначный адрес ячейки {addr}.")
            seen.add(addr)
            opening = _TAG.match(xml, parser.CurrentByteIndex)
            if not opening:
                raise WorkbookError("Для записи необходим XML в кодировке UTF-8.")
            value = updates[addr]
            kind = attrs.get("t", "n")
            if type(value) is str and "t" not in attrs:
                # После сохранения другой программой формула может остаться без кеша и типа.
                edits.append((opening.end()-1, opening.end()-1, b' t="str"'))
            elif kind != ("str" if type(value) is str else "n"):
                raise WorkbookError(f"Неподходящий тип ячейки {addr}.")
            prefix = opening[1][:-1]  # x:c -> x: или пусто для c
            target = (prefix, escape(str(value)).encode("utf-8"))
            value_start = None
        elif target and len(stack) == 5 and stack[-1] == "v":
            if value_start is not None:
                raise WorkbookError("Два значения у одной ячейки.")
            value_start = _TAG.match(xml, parser.CurrentByteIndex)
            if not value_start:
                raise WorkbookError("Неверная запись значения XML.")

    def end(name):
        nonlocal target
        if target and len(stack) == 5 and stack[-1] == "v":
            tag = value_start
            if tag[0].endswith(b"/>"):
                edits.append((tag.end()-2, tag.end(), b">"+target[1]+b"</"+tag[1]+b">"))
            else:
                edits.append((tag.end(), parser.CurrentByteIndex, target[1]))
        elif target and len(stack) == 4:
            if value_start is None:
                prefix, value = target
                node = b"<"+prefix+b"v>"+value+b"</"+prefix+b"v>"
                edits.append((parser.CurrentByteIndex, parser.CurrentByteIndex, node))
            target = None
        stack.pop()

    parser.StartElementHandler, parser.EndElementHandler = start, end
    parser.Parse(xml, True)
    if seen != updates.keys():
        raise WorkbookError("Не все ячейки найдены в XML.")
    result = bytearray(xml)
    for begin, end, text in reversed(edits):
        result[begin:end] = text
    return bytes(result)


def _prepare(data, changes, formula_cache):
    paths, expected = _read(data)
    pending = {}
    for cache, requests in ((False, changes), (True, formula_cache)):
        for sheet, updates in requests.items():
            for addr, value in updates.items():
                current = expected.get(sheet, {}).get(addr)
                if cache:
                    if not isinstance(current, Formula) or type(value) not in (int, str):
                        raise WorkbookError(f"Нельзя обновить кеш формулы {sheet}!{addr}.")
                    new = Formula(current.expression, value)
                else:
                    if type(current) not in (int, float) or type(value) is not int:
                        raise WorkbookError(f"Нужна числовая ячейка и целое значение — {sheet}!{addr}.")
                    new = value
                if current != new:
                    pending.setdefault(paths[sheet], {})[addr] = value
                    expected[sheet][addr] = new
    if not pending:
        return data

    output = BytesIO()
    with ZipFile(BytesIO(data)) as src, ZipFile(output, "w") as dst:
        dst.comment = src.comment
        for part in src.infolist():
            content = src.read(part)
            if part.filename in pending:
                content = _patch(content, pending[part.filename])
            dst.writestr(copy(part), content)
    result = output.getvalue()
    if _read(result) != (paths, expected):
        raise WorkbookError("Контрольное чтение обнаружило расхождение в ячейках.")
    return result


if os.name == "nt":
    import ctypes
    from ctypes import wintypes as wt
    import msvcrt

    _win = ctypes.WinDLL("kernel32", use_last_error=True)
    _win.CreateFileW.argtypes = [wt.LPCWSTR, wt.DWORD, wt.DWORD, wt.LPVOID, wt.DWORD, wt.DWORD, wt.HANDLE]
    _win.CreateFileW.restype = wt.HANDLE
    _win.CloseHandle.argtypes = [wt.HANDLE]
    _win.SetFileInformationByHandle.argtypes = [wt.HANDLE, ctypes.c_int, wt.LPVOID, wt.DWORD]

    def _open(path, access, sharing):
        handle = _win.CreateFileW(str(path), access, sharing, None, 3, 0x80, None)  # OPEN_EXISTING
        if handle == wt.HANDLE(-1).value:
            raise ctypes.WinError(ctypes.get_last_error())
        return handle

    @contextmanager
    def _locked(path):
        # Только FILE_SHARE_DELETE. Открытый кем-то файл не трогаем до закрытия.
        handle = _open(path, 0x80000000, 4)
        try:
            fd = msvcrt.open_osfhandle(handle, os.O_RDONLY | os.O_BINARY)
        except Exception:
            _win.CloseHandle(handle)
            raise
        with os.fdopen(fd, "rb") as stream:
            yield stream

    def _replace(temp, path):
        # Обычный os.replace на Windows потребовал бы сначала снять блокировку.
        # FileRenameInfoEx меняет имя, оставляя наш дескриптор старого файла открытым.
        dest = str(path.absolute()).encode("utf-16-le")

        # Win32 переводит путь DOS в путь NT как строку с нулевым окончанием.
        # Длина в байтах не включает завершающий WCHAR. Паддинг структуры
        # может быть пустым, поэтому резервируем окончание явно.
        class Rename(ctypes.Structure):
            _fields_ = [("flags", wt.DWORD), ("root", wt.HANDLE), ("length", wt.DWORD),
                        ("name", ctypes.c_byte * (len(dest)+2))]

        info = Rename(3, None, len(dest))  # REPLACE_IF_EXISTS | POSIX_SEMANTICS
        ctypes.memmove(ctypes.addressof(info)+Rename.name.offset, dest, len(dest))
        handle = _open(temp, 0x10000, 0)  # DELETE
        try:
            if not _win.SetFileInformationByHandle(handle, 22, ctypes.byref(info), ctypes.sizeof(info)):
                raise ctypes.WinError(ctypes.get_last_error())
        finally:
            _win.CloseHandle(handle)
else:
    import fcntl

    @contextmanager
    def _locked(path):
        with path.open("rb") as stream:
            fcntl.flock(stream, fcntl.LOCK_EX | fcntl.LOCK_NB)
            yield stream

    def _replace(temp, path):
        os.replace(temp, path)


def _marker(path):
    if path.with_name("~$"+path.name).exists() or path.with_name(".~lock."+path.name+"#").exists():
        raise WorkbookBusy("Книга открыта в Excel. Закройте её и повторите сохранение.")


def is_busy(path):
    """Подсказка для интерфейса. Запись всегда повторно проверяет блокировку."""
    path = Path(path)
    try:
        with _errors():
            _marker(path)
            with _locked(path):
                return False
    except WorkbookBusy:
        return True


def _write(directory, prefix, suffix, data):
    stream = tempfile.NamedTemporaryFile(dir=directory, prefix=prefix, suffix=suffix, delete=False)
    name = Path(stream.name)
    try:
        with stream:
            stream.write(data)
            stream.flush()
            os.fsync(stream.fileno())
        if name.read_bytes() != data:
            raise WorkbookError("Проверка записанного файла не пройдена.")
        return name
    except BaseException:
        name.unlink(missing_ok=True)
        raise


def commit(path, version, changes, backup_dir, formula_cache=None):
    """Сохранить {лист: {адрес: int}} при совпадении версии. Вернуть новый SHA-256."""
    return _transaction(path, version, lambda data: _prepare(data, changes, formula_cache or {}), backup_dir)


def transform(path, version, func, backup_dir):
    """Расширить книгу через доверенную локальную функцию bytes → bytes. Не вызывать из HTTP."""
    def prepare(original):
        _, before = _read(original)
        updated = func(original)
        if not isinstance(updated, bytes):
            raise WorkbookError("Обработчик должен вернуть XLSX в виде bytes.")
        with ZipFile(BytesIO(original)) as src, ZipFile(BytesIO(updated)) as dst:
            if dst.testzip() is not None or not set(src.namelist()).issubset(dst.namelist()):
                raise WorkbookError("Нарушена целостность архива или потеряны части XLSX.")
        _, after = _read(updated)
        for sheet, values in before.items():
            if after.get(sheet) != values:
                raise WorkbookError(f"При добавлении листа изменились данные листа «{sheet}».")
        return updated

    return _transaction(path, version, prepare, backup_dir)


def _transaction(path, version, prepare, backup_dir):
    path, directory = Path(path), Path(backup_dir)
    with _errors():
        _marker(path)
        with _locked(path) as source:
            original = source.read()
            conflict = "Файл изменился. Обновите данные и повторите правки."
            if _version(original) != version:
                raise WorkbookConflict(conflict)
            before = os.fstat(source.fileno())
            if not stat.S_ISREG(before.st_mode) or before.st_nlink != 1 or path.is_symlink():
                raise WorkbookError("Сохранять можно только в обычный файл без ссылок.")
            if not before.st_mode & stat.S_IWUSR:
                raise WorkbookBusy("Файл доступен только для чтения.")
            updated = prepare(original)
            if updated == original:
                return version

            temp = _write(path.parent, "."+path.stem+"-", ".tmp", updated)
            backup, replaced = None, False
            try:
                os.chmod(temp, stat.S_IMODE(before.st_mode))
                directory.mkdir(parents=True, exist_ok=True)
                stamp = datetime.now().strftime("%Y%m%d-%H%M%S")
                backup = _write(directory, f"{path.stem}-{stamp}-", path.suffix, original)
                _marker(path)
                source.seek(0)
                if source.read() != original or not os.path.samestat(before, path.lstat()):
                    raise WorkbookConflict(conflict)
                _replace(temp, path)
                replaced = True
            finally:
                temp.unlink(missing_ok=True)
                if backup and not replaced:
                    backup.unlink(missing_ok=True)

            # После успешной замены чужую последующую правку не откатываем.
            if path.read_bytes() != updated:
                raise WorkbookConflict(f"Файл изменился сразу после сохранения. Копия — {backup.name}.")
            return _version(updated)
