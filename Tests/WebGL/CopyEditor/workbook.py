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
STYLE = "Оформление"


def style(size, color):
    if type(size) is not int or (size != 0 and not 8 <= size <= 144):
        raise xlsx.WorkbookError("Укажите целое число от 8 до 144 или выберите автоматический размер.")
    if color == "авто":
        return size, color
    if not isinstance(color, str) or not re.fullmatch(r"#[a-fA-F0-9]{6}", color):
        raise xlsx.WorkbookError("Укажите цвет в виде #RRGGBB или выберите автоматический цвет.")
    return size, color.upper()


def catalogue(folder):
    result = {}
    styles = {}
    for book in ("Тексты", "Баланс"):
        version, sheets = xlsx.load(folder / (book + ".xlsx"))
        for sheet, cells in sheets.items():
            if cells.get("A1") != "Код":
                continue
            for address, code in cells.items():
                if address == "A1" or not re.fullmatch(r"A\d+", address) or not isinstance(code, str):
                    continue
                row = address[1:]
                if book == "Тексты" and sheet == STYLE:
                    if code in styles or cells.get("C1") != "Кегль" or cells.get("D1") != "Цвет":
                        raise xlsx.WorkbookError(f"Проверьте код {code} и заголовки листа «{STYLE}».")
                    size, color = style(cells.get("C" + row), cells.get("D" + row))
                    styles[code] = (version, row, size, color)
                    continue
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
    for key, entry in result.items():
        if key not in styles:
            raise xlsx.WorkbookError(f"В книге «Тексты» на листе «{STYLE}» нет строки {key}.")
        version, row, size, color = styles[key]
        entry.update(styleVersion=version, styleRow=row, size=size, color=color)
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
        return {key: {k: v for k, v in entry.items() if k in {"book", "sheet", "cell", "text", "size", "color"}}
                for key, entry in rows.items()}
    key = request.get("key")
    fields = {"key", "before", "text"}
    if set(request) not in (fields, fields | {"size", "color", "beforeSize", "beforeColor"}) or not isinstance(key, str) or key not in rows:
        raise xlsx.WorkbookError("Выберите игровой текст из книги.")
    entry = rows[key]
    current = (entry["size"], entry["color"])
    previous = style(request["beforeSize"], request["beforeColor"]) if "size" in request else current
    if request["before"] != entry["text"] or previous != current:
        raise xlsx.WorkbookConflict("Эта строка изменилась в Excel. Скопируйте правку и обновите страницу.")
    value = request["text"]
    size, color = style(request["size"], request["color"]) if "size" in request else current
    path = folder / (entry["book"] + ".xlsx")
    sheet, cell = entry["sheet"], entry["cell"]
    changes = {path: {}}
    versions = {path: entry["version"]}
    if value != entry["text"]:
        validate(entry["text"], value)
        for field in talent_book.read(folder / "Баланс.xlsx")["fields"].values():
            if (field["file"], field["sheet"], field["cell"]) == (path.name, sheet, cell):
                talent_book.validate_text(field, value)
                break
        changes[path][sheet] = {cell: value}
    if (size, color) != current:
        target = folder / "Тексты.xlsx"
        row = entry["styleRow"]
        changes.setdefault(target, {})[STYLE] = {"C" + row: size, "D" + row: color}
        versions[target] = entry["styleVersion"]
    if any(changes.values()):
        xlsx.commit_many([(book, versions[book], updates, {}) for book, updates in changes.items()], backups)
        saved = catalogue(folder)[key]
        if (saved["text"], saved["size"], saved["color"]) != (value, size, color):
            raise xlsx.WorkbookError("Проверка после записи не прошла. Проверьте обе книги.")
    return {"text": value, "size": size, "color": color}


if __name__ == "__main__":
    try:
        print(json.dumps(handle(json.load(sys.stdin)), ensure_ascii=False))
    except (ValueError, KeyError) as error:
        print(json.dumps({"error": str(error)}, ensure_ascii=False))
