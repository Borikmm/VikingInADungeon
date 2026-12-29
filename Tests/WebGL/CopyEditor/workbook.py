"""Temporary local WebGL text picker. No filesystem paths or cell addresses from the browser."""
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "game design" / "talents"))
import xlsx_cells as xlsx
import talent_book

DIRECTORY = ROOT / "Assets" / "Resources" / "Баланс"
TOKEN = re.compile(r"\{\d+(?:,-?\d+)?(?::[^{}]+)?\}")
TAG = re.compile(r"<[^>]*>")


def catalogue(folder):
    result = {}
    for book in ("Тексты", "Баланс"):
        version, sheets = xlsx.load(folder / (book + ".xlsx"))
        for sheet, cells in sheets.items():
            if cells.get("A1") != "Код":
                continue
            for address, code in cells.items():
                if address == "A1" or not re.fullmatch(r"A\d+", address) or not isinstance(code, str):
                    continue
                row = address[1:]
                if book == "Тексты" and cells.get("C1") == "Текст":
                    key, cell = code, "C" + row
                elif book == "Баланс" and sheet == "Таланты":
                    key, cell = f"{code}.info{cells['C' + row]}", "M" + row
                elif book == "Баланс" and sheet == "Карточки" and cells.get("M" + row) and cells.get("C" + row) != "Путь":
                    key, cell = f"card.{code}.info", "K" + row
                else:
                    continue
                value = cells.get(cell)
                if not isinstance(value, str) or not value.strip() or key in result:
                    raise xlsx.WorkbookError(f"Проверьте код и текст {key} на листе «{sheet}».")
                result[key] = dict(book=book, sheet=sheet, cell=cell, text=value, version=version)
    return result


def validate(old, new):
    if not isinstance(new, str) or not new.strip() or len(new) > 4000 or re.search(
            r"[\x00-\x09\x0b-\x1f\x7f-\x9f\ud800-\udfff\ufffe\uffff]", new):
        raise xlsx.WorkbookError("Введите от 1 до 4000 символов.")
    if (re.search(r"[{}]", TOKEN.sub("", new)) or sorted(TOKEN.findall(old)) != sorted(TOKEN.findall(new))):
        raise xlsx.WorkbookError("Сохраните все подстановки в фигурных скобках.")
    if TAG.findall(old) != TAG.findall(new) or re.search("[<>]", TAG.sub("", new)):
        raise xlsx.WorkbookError("Сохраните исходные теги оформления и их порядок.")


def handle(request, folder=DIRECTORY, backups=ROOT / "Logs" / "TextBackups"):
    if not isinstance(request, dict):
        raise xlsx.WorkbookError("Неверный запрос.")
    rows = catalogue(folder)
    if not request:
        return {key: {k: v for k, v in entry.items() if k != "version"} for key, entry in rows.items()}
    key = request.get("key")
    if set(request) != {"key", "before", "text"} or not isinstance(key, str) or key not in rows:
        raise xlsx.WorkbookError("Выберите игровой текст из книги.")
    entry = rows[key]
    if request["before"] != entry["text"]:
        raise xlsx.WorkbookConflict("Эта строка изменилась в Excel. Скопируйте правку и обновите страницу.")
    value = request["text"]
    validate(entry["text"], value)
    path = folder / (entry["book"] + ".xlsx")
    sheet, cell = entry["sheet"], entry["cell"]
    if value == entry["text"]:
        return {"text": value}
    for field in talent_book.read(folder / "Баланс.xlsx")["fields"].values():
        if (field["file"], field["sheet"], field["cell"]) == (path.name, sheet, cell):
            talent_book.validate_text(field, value)
            break
    xlsx.commit(path, entry["version"], {sheet: {cell: value}}, backups)
    if xlsx.load(path)[1][sheet][cell] != value:
        raise xlsx.WorkbookError("При повторном чтении текст отличается. Проверьте книгу.")
    return {"text": value}


if __name__ == "__main__":
    try:
        print(json.dumps(handle(json.load(sys.stdin)), ensure_ascii=False))
    except (ValueError, KeyError) as error:
        print(json.dumps({"error": str(error)}, ensure_ascii=False))
