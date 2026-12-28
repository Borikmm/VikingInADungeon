"""Check local Markdown, HTML and CSS references in Viking. Python 3.9+, stdlib only."""
from collections import Counter, defaultdict
from functools import lru_cache
from html import unescape
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote, urlsplit
import json, os, posixpath as posix, re, sys

root = Path(sys.argv[1]).resolve(strict=True) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]
roots = {"Assets","Packages","Tests","ProjectSettings","game design","docs"}
ignore = {".git",".vs","Library","Temp","Logs","Builds","obj","bin","node_modules","__pycache__"}
anchors, owners = defaultdict(set), defaultdict(set)
links, problems = [], []
counts = Counter()

def sources():
    for parent, dirs, names in os.walk(root):
        rel = Path(parent).relative_to(root)
        dirs[:] = sorted(d for d in dirs if d not in ignore and (rel.parts or d in roots)
                         and not (Path(parent)/d).is_symlink())
        for name in sorted(names):
            p = rel/name
            if p.suffix.lower() not in {".md",".html",".htm",".css"}: continue
            if p.parts[0]=="Packages" and p.suffix.lower()==".md" and len(p.parts)>2: continue
            yield p.as_posix()

@lru_cache(None)
def entries(folder):
    return set(os.listdir(root/folder)) if (root/folder).is_dir() else set()

def check_case(path):
    folder = ""
    if path == ".": return ""
    if path==".." or path.startswith("../") or path.startswith("/"): return "outside"
    for part in path.split("/"):
        names = entries(folder)
        if part not in names:
            match = next((name for name in names if name.casefold()==part.casefold()), None)
            return "case " + part + " -> " + match if match else "missing"
        folder = posix.join(folder,part)
        if (root/folder).is_symlink(): return "symlink"
    return ""

def target(src, raw, base=None):
    if not raw or any(x in raw for x in ("{{", "${", "<%")): return None
    url = urlsplit(raw.strip())
    if url.scheme or url.netloc: return None
    path = unquote(url.path).replace("\\","/")
    if path.startswith("/"): dest = posix.normpath(path.lstrip("/"))
    elif path: dest = posix.normpath(posix.join(base if base is not None else posix.dirname(src),path))
    else: dest = src
    return dest, unquote(url.fragment)

def ref(src,line,url,base=None):
    dest = target(src,url,base)
    if dest: links.append((src,line,url,*dest))
    return dest[0] if dest else ""

def css(src,text,offset=1,base=None):
    text = re.sub(r"/\*.*?\*/", lambda m:"\n"*m[0].count("\n"), text, flags=re.S)
    for m in re.finditer(r"""(?i)(?:url\(\s*|@import\s+(?=['"]))(?:'([^']*)'|"([^"]*)"|([^\s'")]+))""", text):
        url = next(v for v in m.groups() if v is not None)
        ref(src, offset+text.count("\n",0,m.start()), url,base)

def routes(src,js):
    anchors[src].update(re.findall(r"""location\.hash\s*={2,3}\s*['"]#([^'"]+)['"]""",js))

class Page(HTMLParser):
    def __init__(self,src):
        super().__init__()
        self.src, self.base, self.in_tag = src, None, ""
    def handle_starttag(self,tag,attrs):
        src,line = self.src,self.getpos()[0]
        self.in_tag = tag
        for key,value in attrs:
            if not value: continue
            if key=="id" or (key=="name" and tag=="a"): anchors[src].add(value)
            if tag=="base" and key=="href":
                folder = ref(src,line,value)
                self.base = folder if value.endswith("/") else posix.dirname(folder)
            elif key in ("src","href","xlink:href","poster","action","data-src","formaction") or (tag=="object" and key=="data"):
                path = ref(src,line,value,self.base)
                if path.endswith(".css"): owners[path].add(src)
                if tag=="script" and path.endswith(".js") and not check_case(path):
                    routes(src,(root/path).read_text(encoding="utf-8-sig"))
            elif key in ("srcset","imagesrcset") and not value.startswith("data:"):
                for item in value.split(","):
                    if item.strip(): ref(src,line,item.split()[0],self.base)
            elif "url(" in value: css(src,value,line,self.base)
    def handle_data(self,text):
        if self.in_tag=="style": css(self.src,text,self.getpos()[0],self.base)
        if self.in_tag=="script": routes(self.src,text)
    def handle_endtag(self,tag): self.in_tag=""

def markdown(src,text):
    text=re.sub(r"<!--.*?-->", lambda m:"\n"*m[0].count("\n"),text,flags=re.S)
    masked, fence = [], ""
    for n,line in enumerate(text.splitlines(),1):
        block=re.match(r"^ {0,3}(\x60{3,}|~{3,})",line)
        if block:
            if not fence: fence=block[1]
            elif block[1].startswith(fence): fence=""
        if fence or block:
            masked.append("")
            continue
        h = re.match(r"^ {0,3}#{1,6}\s+(.+?)\s*#*\s*$",line)
        if h:
            title = re.sub(r"<[^>]*>","", re.sub(r"\[(.*?)\]\([^)]*\)",r"\1",h[1]))
            slug = re.sub(r"[^\w -]","",unescape(title).lower()).replace(" ","-")
            s,i = slug,1
            while s in anchors[src]:
                s = slug+"-"+str(i)
                i += 1
            anchors[src].add(s)
        line = re.sub(r"(\x60+).*?\1","x",line)
        masked.append(line)
        for m in re.finditer(r"""\]\(\s*(?:<([^>]+)>|((?:[^()\s]|\([^()]*\))+))(?:\s+["'][^)]*["'])?\s*\)""",line):
            ref(src,n,unescape(m[1] or m[2]))
        m=re.match(r"^ {0,3}\[[^]]+\]:\s*(?:<([^>]+)>|(\S+))",line)
        if m: ref(src,n,m[1] or m[2])
        for m in re.finditer(r"\[\[([^]|]+)(?:\|[^]]*)?\]\]",line):
            file,sep,frag=m[1].partition("#")
            if file and not posix.splitext(file)[1]: file+=".md"
            ref(src,n,file+sep+frag)
    return "\n".join(masked)

for src in sources():
    ext = posix.splitext(src)[1].lower()
    counts[ext] += 1
    text=(root/src).read_text(encoding="utf-8-sig")
    if ext==".css": css(src,text)
    else:
        page=Page(src)
        page.feed(markdown(src,text) if ext==".md" else text)
        page.close()


# Atlas and layout manifests use both root-relative and sibling paths.
def images(value):
    if isinstance(value, dict):
        for v in value.values():
            yield from images(v)
    elif isinstance(value, list):
        for v in value:
            yield from images(v)
    elif isinstance(value, str) and "{" not in value and re.search(r"\.(?:png|svg|json|psd)$",value,re.I):
        yield value

for file in sorted((root/"docs"/"concepts").rglob("*.json")):
    src=file.relative_to(root).as_posix()
    counts[".json"]+=1
    text=file.read_text(encoding="utf-8-sig")
    for value in sorted(set(images(json.loads(text)))):
        base="" if value.startswith(("Assets/","docs/")) else None
        ref(src,1+text.count("\n",0,text.find('"'+value+'"')),value,base)

for src,n,url,path,fragment in links:
    issue=check_case(path)
    if fragment and not issue:
        if path.endswith(".svg") and path not in anchors:
            anchors[path].update(re.findall(r"""id=['"]([^'"]+)['"]""",(root/path).read_text(encoding="utf-8-sig")))
        if (root/path).is_dir(): path=posix.normpath(posix.join(path,"README.md"))
        docs=owners[path] if path.endswith(".css") and owners[path] else [path]
        if not any(fragment in anchors[p] for p in docs): issue="anchor"
    if issue: problems.append(f"{src}:{n}: {issue} | {url} -> {path}")
print("files",dict(counts),"links",len(links),"fragments",sum(bool(l[-1]) for l in links),"errors",len(problems))
for p in problems: print(p)
sys.exit(int(bool(problems)))
