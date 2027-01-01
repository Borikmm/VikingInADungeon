"""Generate and validate the player dictionary, web locales and complete Excel editions."""
import argparse
from collections import Counter
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import time

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parent
sys.path.insert(0, str(PROJECT / "game design/talents"))
import xlsx_cells as xlsx
from translate import translate

BOOKS = PROJECT / "Assets/Resources/Баланс"
TABLE = PROJECT / "Assets/Resources/Localization/Translations.xlsx"
WEB = PROJECT / "Assets/WebGLTemplates/Yandex/locales.js"
NAMES = {"Тексты": "Texts", "Баланс": "Balance", "Противники": "Enemies"}
CYRILLIC = re.compile("[а-яёА-ЯЁ]")
LETTERS = "ABCDEFGHIJKLMNOP"
LOCALE = re.compile(r"[a-z]{2,3}(-[A-Za-z0-9]{2,8})*")
NON_CYRILLIC = set("en de es fr it tr pt pl nl cs sk fi sv da nb ja ko zh ar hi id vi he el ro hu th".split())


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def dump(data):
    return json.dumps(data, ensure_ascii=False, indent=2)


def replace_file(temp, dest):
    # Windows indexing can hold a recently written file briefly. Keep the
    # previous usable version until a rename actually succeeds.
    for delay in (.05, .1, .2, .4, .8):
        try:
            temp.replace(dest)
            return
        except PermissionError:
            if os.name != "nt":
                raise
            time.sleep(delay)
    temp.replace(dest)


def text_column(tab, i):
    key, fmt = tab["A"+i], tab["C1"]
    if fmt == "Текст":
        return key, "C"
    if fmt == "Уровень":
        return f"{key}.info{tab['C'+i]}", "M"
    if fmt == "Редкость" and tab.get("M"+i) and tab["C"+i] != "Путь":
        return f"card.{key}.info", "K"
    return None, None


def source(books):
    rows = {"LocaleName": ("Язык", "Русский")}
    for book in books.values():
        for name, sheet in book.items():
            for addr in sheet:
                if not addr.startswith("A") or addr == "A1":
                    continue
                key, col = text_column(sheet, addr[1:])
                if not key:
                    continue
                if key in rows:
                    raise ValueError(f"{name}!{addr} — duplicate {key}")
                rows[key] = (name, sheet[col+addr[1:]])
    rows.update({k: ("WebGL", v) for k, v in read(HERE / "Web.ru.json").items()})
    return rows


def translations():
    data = xlsx.load(TABLE)[1]["Переводы"]
    if [data.get(c+"1") for c in "ABCD"] != ["Key", "Section", "ru", "en"]:
        raise ValueError("Expected Key, Section, ru, en")
    columns = {c: data[c+"1"] for c in LETTERS[2:] if c+"1" in data}
    codes = list(columns.values())
    if (list(columns) != list(LETTERS[2:2+len(codes)]) or
            any(not isinstance(c, str) or not LOCALE.fullmatch(c) for c in codes) or
            len({c.lower() for c in codes}) != len(codes) or
            any(not re.fullmatch("["+LETTERS[:2+len(codes)]+r"]\d+", addr) for addr in data)):
        raise ValueError("Invalid, repeated or non-contiguous language codes in C–P")
    values = {}
    for address, key in data.items():
        if not address.startswith("A") or address == "A1":
            continue
        if not isinstance(key, str) or key != key.strip() or not key or ":" in key or key in values:
            raise ValueError(f"Invalid or duplicate key at {address}")
        values[key] = {lang: data.get(c+address[1:], "") for c, lang in columns.items()}
    return codes, values


def validate(key, original, target, lang):
    if (not isinstance(target, str) or not target.strip() or "\uFFFD" in target or "???" in target or
            re.search(r"[\x00-\x09\x0b-\x1f]", target) or
            (lang.split("-")[0] in NON_CYRILLIC and re.search(r"[\u0400-\u04ff]", target))):
        raise ValueError(f"{lang}/{key} — empty or untranslated")
    for pattern in (r"\{[^{}]*\}|[{}]", r"\n", r"\d+", r"<[^<>]*>|[<>]",
                    r"(?<!\w)[+\-](?:\{[^{}]*\}|\d+)%?|(?:\{[^{}]*\}|\d+)%"):
        def tokens(s):
            matches = re.findall(pattern, s.replace("−", "-"))
            return matches if pattern.startswith("<") else Counter(matches)
        if tokens(original) != tokens(target):
            raise ValueError(f"{lang}/{key} — check {pattern}: {original!r} -> {target!r}")


def delta(rows, values, lang):
    return {key: {"key": key, "section": group, "source": text, "previous": values.get(key, {}).get(lang, "")}
            for key, (group, text) in rows.items()
            if values.get(key, {}).get("ru") != text or not values[key].get(lang)}


def batches(tasks, lang, notes=False, checkpoint=None):
    # A language can take dozens of CLI requests. Reuse only successful answers
    # from an interrupted update with exactly the same input and destination.
    saved = read(checkpoint) if checkpoint and checkpoint.exists() else {}
    keys = []
    for key, task in tasks.items():
        if key in saved and saved[key]["input"] == task:
            yield key, saved[key]["output"]
        else:
            keys.append(key)
    for start in range(0, len(keys), 60):
        ids = keys[start:start+60]
        print(lang, start + 1, "–", start + len(ids), "/", len(keys), flush=True)
        answer = translate({str(i): tasks[k] for i, k in enumerate(ids)}, lang, notes=notes)
        failures = []
        for i, key in enumerate(ids):
            output = answer[str(i)]
            try:
                if notes:
                    if not output.strip() or (lang.split("-")[0] in NON_CYRILLIC and CYRILLIC.search(output)):
                        raise ValueError(f"{lang}/{key} — empty or untranslated workbook term")
                else:
                    validate(key, tasks[key]["source"], output, lang)
            except ValueError as error:
                failures.append(str(error))
                continue
            saved[key] = {"input": tasks[key], "output": output}
        if checkpoint:
            temp = checkpoint.with_suffix(".tmp")
            temp.write_text(dump(saved), encoding="utf-8")
            replace_file(temp, checkpoint)
        if failures:
            raise ValueError("\n".join(failures))
        for key in ids:
            yield key, saved[key]["output"]


def formula_text(expr, words):
    # The source contains shared HYPERLINK, IF and CHOOSE formulas. Only translate literals.
    def replace(m):
        text = m[2]
        return m[1]+(words[text] if CYRILLIC.search(text) else text)+m[1]
    result = re.sub(r"""(["'])(.*?)\1""", replace, expr)
    return result.replace('"../"', '"../../Assets/Resources/"')


def edition(book, words, targets):
    sheets = []
    for name, cells in book.items():
        def local(v):
            return words[v] if isinstance(v, str) and CYRILLIC.search(v) else v
        count = max(int(a[1:]) for a in cells)
        width = max(ord(a[0])-64 for a in cells)
        rows, formulas, templates = [], {}, {}
        for n in range(1, count+1):
            i = str(n)
            key, text_col = text_column(cells,i) if n>1 and "A"+i in cells else (None,None)
            line = []
            for c in LETTERS[:width]:
                addr = c+i
                value = cells.get(addr)
                if isinstance(value, xlsx.Formula):
                    expr = value.expression
                    if expr:
                        templates[c] = expr
                    else:
                        # Expand the relative row references of the repeated Excel formulas.
                        expr = re.sub(r"\b([A-Z])\d+\b",lambda m:m[1]+i,templates[c])
                    formulas[addr] = formula_text(expr,words)
                    value = value.cached
                line.append(targets[key] if c == text_col else local(value))
            rows.append(line)
        widths = []
        for j in range(width):
            longest = max(len(str(line[j] or "")) for line in rows)
            widths.append(min(65, max(15, longest+4)))
        sheets.append(dict(name=local(name), rows=rows, widths=widths, formulas=formulas))
    return sheets


def glossary(books, rows, targets):
    words = {v:targets[k] for k,(_,v) in rows.items()}
    notes = {}
    for tabs in books.values():
        for name, sheet in tabs.items():
            notes[name] = name
            for value in sheet.values():
                if isinstance(value, xlsx.Formula):
                    for _, part in re.findall(r"""(["'])(.*?)\1""", value.expression):
                        if CYRILLIC.search(part):
                            notes[part] = part
                    value = value.cached
                if isinstance(value,str) and CYRILLIC.search(value) and value not in words:
                    notes[value] = value
    return words,notes


def compare(path, specs):
    book = xlsx.load(path)[1]
    if list(book) != [s["name"] for s in specs]:
        raise ValueError(str(path)+" — incorrect sheets")
    for spec in specs:
        sheet = book[spec["name"]]
        if len(sheet) != sum(value is not None for row in spec["rows"] for value in row):
            raise ValueError(f"{path}/{spec['name']} — unexpected cell count")
        for i, row in enumerate(spec["rows"],1):
            for col, value in zip(LETTERS,row):
                addr=col+str(i)
                actual=sheet.get(addr)
                if isinstance(actual,xlsx.Formula):
                    if actual.expression==spec["formulas"].get(addr) and actual.cached==value:
                        continue
                if actual!=value or addr in spec["formulas"]:
                    raise ValueError(f"{path}/{spec['name']}!{addr}: {actual!r} != {value!r}")


def export(work, data):
    runtime = Path(os.environ.get("CODEX_NODE_ROOT", Path.home()/".cache/codex-runtimes/codex-primary-runtime/dependencies/node"))
    modules = runtime/"node_modules"
    script = work/"export.mjs"
    if os.name == "nt":
        subprocess.run(["powershell", "-NoProfile", "-Command",
                        "New-Item -ItemType Junction -Path ./node_modules -Target $env:VIKING_PACKAGES | Out-Null"],
                       env={**os.environ,"VIKING_PACKAGES":str(modules)},cwd=work,check=True)
    else:
        (work/"node_modules").symlink_to(modules,target_is_directory=True)
    shutil.copyfile(HERE/"export.mjs",script)
    payload=work/"input.json"
    payload.write_text(dump(data),encoding="utf8")
    node = runtime/"bin"/("node.exe" if os.name=="nt" else "node")
    subprocess.run([node,script,payload],check=True)
    for file, specs in data["copies"].items():
        compare(work/file,specs)
    if data["catalog"]:
        compare(work/"Translations.xlsx",[dict(data["catalog"],formulas={})])


def sync(args):
    books = {name:xlsx.load(BOOKS/(name+".xlsx"))[1] for name in NAMES}
    rows = source(books)
    codes, old = translations()
    if args.add:
        if not LOCALE.fullmatch(args.add) or len(codes)>=14 or args.add.lower() in {c.lower() for c in codes}:
            raise ValueError("Use a new locale code, e.g. de")
        codes.append(args.add)
    languages = codes[1:]
    refreshed = {k:{"ru":s} for k,(_,s) in rows.items()}
    jobs = {lang:delta(rows,old,lang) for lang in languages}
    removed = sorted(old.keys()-rows.keys())
    print(len(rows), "keys.",len(removed),"removed.",{c:len(d) for c,d in jobs.items()},"need translation.")
    if args.command=="pending":
        print(dump({"pending": jobs,"removed": removed}))
        return
    update = args.command=="update"
    workroot=PROJECT/"Logs/Localization"
    if update:
        workroot.mkdir(parents=True,exist_ok=True)
    checkpoints=[]
    def resume(lang, tasks, notes=False):
        if not tasks:
            return ()
        path=workroot/("pending-"+lang+("-notes" if notes else "-game")+".json")
        checkpoints.append(path)
        return batches(tasks,lang,notes,checkpoint=path)
    generated,copies={},{}
    for lang in languages:
        tasks=jobs[lang]
        if tasks and not args.translate:
            raise ValueError(f"{lang}: new or stale keys {list(tasks)[:8]}. Use pending, then update --translate.")
        targets={k:old[k][lang] for k in rows if k not in tasks}
        targets.update(resume(lang,tasks))
        for key,(_,original) in rows.items():
            validate(key,original,targets[key],lang)
            refreshed[key][lang]=targets[key]
        words, notes = glossary(books,rows,targets)
        lexicon=HERE/("Notes."+lang+".json")
        known=read(lexicon) if lexicon.exists() else {}
        new={key:val for key,val in notes.items() if not known.get(key)}
        if new and not args.translate:
            raise ValueError(f"{lang} — missing workbook terms {list(new)[:4]}")
        known.update(resume(lang,new,True))
        if new:
            generated[lexicon]=dump(known)+"\n"
        words.update(known)
        for name,title in NAMES.items():
            specs=edition(books[name],words,targets)
            out=HERE/lang/(title+".xlsx")
            try:
                if update and args.render:
                    copies[lang+"-"+out.name]=specs
                    continue
                compare(out,specs)
            except (FileNotFoundError, ValueError):
                if not update:
                    raise
                copies[lang+"-"+out.name]=specs
    if removed and not update:
        raise ValueError("Obsolete keys: "+str(removed[:8]))
    web={c:{k:v[c] for k,v in refreshed.items() if k.startswith("web.")} for c in codes}
    generated[WEB]="window.VikingLocales = "+dump(web)+";\n"
    if not update:
        if WEB.read_text(encoding="utf8")!=generated[WEB]:
            raise ValueError("Refresh locales.js")
        for name in NAMES:
            if (HERE/"ru"/(name+".xlsx")).read_bytes()!=(BOOKS/(name+".xlsx")).read_bytes():
                raise ValueError("Refresh ru/"+name)
        print("Source, translations and copies match.")
        return
    catalog=None
    if old!=refreshed or args.render:
        matrix=[["Key","Section",*codes]]+[[k,rows[k][0],*[record[c] for c in codes]] for k,record in refreshed.items()]
        catalog=dict(name="Переводы",rows=matrix,widths=[36,23]+[61]*len(codes))
    # No published file changes until all languages have passed export and round-trip checks.
    work=Path(tempfile.mkdtemp(prefix="export-",dir=workroot))
    print("Working folder",work,flush=True)
    if catalog or copies:
        export(work,dict(catalog=catalog,copies=copies,render=args.render))
    files={HERE/"ru"/(n+".xlsx"):(BOOKS/(n+".xlsx")) for n in NAMES}
    if catalog:
        files[TABLE]=work/"Translations.xlsx"
    for lang in languages:
        for name in NAMES.values():
            file=lang+"-"+name+".xlsx"
            if file in copies:
                files[HERE/lang/(name+".xlsx")]=work/file
    for dest,text in generated.items():
        (work/dest.name).write_text(text,encoding="utf8")
        files[dest]=work/dest.name
    for dest,src in files.items():
        dest.parent.mkdir(exist_ok=True,parents=True)
        if not dest.exists() or dest.read_bytes()!=src.read_bytes():
            tmp=dest.with_suffix(dest.suffix+".tmp")
            shutil.copyfile(src,tmp)
            replace_file(tmp,dest)
    for path in checkpoints:
        path.unlink(missing_ok=True)


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command",choices=["check","pending","update"])
    parser.add_argument("--translate",action="store_true",help="Send only deltas to the local Codex CLI")
    parser.add_argument("--add",help="New locale code")
    parser.add_argument("--render",action="store_true",help="Render workbook previews into Logs")
    args=parser.parse_args()
    if args.command!="update" and (args.translate or args.add or args.render):
        parser.error("Use --translate, --add and --render only with update")
    sync(args)
