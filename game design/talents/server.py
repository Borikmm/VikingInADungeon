"""Локальный редактор талантов. Запуск через start.cmd или python server.py --open."""

import argparse
from http.client import HTTPConnection, HTTPException
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
from pathlib import Path
import secrets
import socket
from threading import Lock
import webbrowser

import talent_book
from xlsx_cells import WorkbookBusy, WorkbookConflict, WorkbookError


HOST = "127.0.0.1"
PORT = 8765
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BOOK = talent_book.BOOK
LIMIT = 1024 * 1024  # Описания всех рангов в одном пакете, включая экранирование JSON.
APP = "VikingTalents/1"
FILES = {"/" + name: HERE / name for name in (
    "index.html atlas.css lab.css editor.css catalog.js design.js art.js atlas.js "
    "waves.js floors.js boss-preview.js equipment.js stats.js rewards.js board.js lab.js rank-text.js tuning.js editor.js"
).split()}
FILES["/"] = FILES["/index.html"]
for font in ("Nunito-900.ttf", "Ponomr/Ponomar-Regular.ttf"):
    FILES["/Assets/Resources/Fonts/" + font] = ROOT / "Assets/Resources/Fonts" / font
for image in (ROOT / "Assets/Resources/Saga").glob("*.png"):
    FILES["/Assets/Resources/Saga/" + image.name] = image
for icon in ("i-cheat-death.png", "i-thunder.png"):
    path = "docs/concepts/VikingTemple/Art/" + icon
    FILES["/" + path] = ROOT / path
for part in ("Art/warden", "Art/jarl", "Art/rock0", "Art/rock1", "Art/rock2", "Art/rock3",
             "Fire/Art/Hall", "Fire/Art/lord", "Fire/Kit/Hud/IconAxe", "Fire/Kit/Hud/IconCrown",
             "Fire/Kit/Arena/Floor/Tile01"):
    path = "docs/concepts/BossMotion/" + part + ".png"
    FILES["/" + path] = ROOT / path
TYPES = {".html": "text/html; charset=utf-8", ".css": "text/css; charset=utf-8",
         ".js": "text/javascript; charset=utf-8", ".png": "image/png", ".ttf": "font/ttf"}


class Handler(BaseHTTPRequestHandler):
    timeout = 10

    def log_message(self, *args):
        pass

    def version_string(self):
        return APP

    def reply(self, status, data, content_type="application/json; charset=utf-8"):
        if isinstance(data, dict):
            data = json.dumps(data, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("X-Frame-Options", "DENY")
        self.send_header("Cross-Origin-Resource-Policy", "same-origin")
        self.end_headers()
        self.wfile.write(data)

    def error(self, code, message):
        self.reply(code, {"error": message})

    def do_GET(self):
        self.handle_app()

    def do_POST(self):
        lengths = self.headers.get_all("Content-Length", [])
        if ("Transfer-Encoding" in self.headers or len(lengths) != 1
                or not lengths[0].isdecimal() or len(lengths[0]) > 12):
            return self.error(400, "Неверная длина запроса.")
        size = int(lengths[0])
        if size > LIMIT:
            self.error(413, "Запрос превышает 1 МБ.")
            # В Windows резкое закрытие с непрочитанным телом может потерять ответ.
            try:
                self.connection.shutdown(socket.SHUT_WR)
                self.connection.settimeout(.05)
                self.rfile.read(LIMIT+1)
            except OSError:
                pass
            return
        body = self.rfile.read(size)
        if len(body) != size:
            return self.error(400, "Запрос получен не полностью.")
        self.handle_app(body)

    def handle_app(self, body=None):
        save = body is not None
        origin = self.server.origin
        if self.headers.get_all("Host") != [origin.removeprefix("http://")] or (
                (save or "Origin" in self.headers) and self.headers.get_all("Origin") != [origin]):
            return self.error(403, "Откройте редактор по локальному адресу из окна запуска.")
        # Исходный путь до нормализации двойного слеша средствами http.server.
        path = self.requestline.split()[1].partition("?")[0]
        try:
            if path != "/api/talents":
                file = FILES.get(path)
                if save or not file or file.resolve() != file or not file.is_file():
                    return self.error(404, "Страница не найдена.")
                return self.reply(200, file.read_bytes(), TYPES[file.suffix])

            if save:
                token = self.headers.get_all("X-Editor-Token")
                if not token or len(token) != 1 or not secrets.compare_digest(
                        token[0].encode(), self.server.token.encode()):
                    return self.error(403, "Сеанс изменился. Обновите страницу.")
                if self.headers.get_content_type() != "application/json":
                    return self.error(415, "Ожидаются данные JSON.")
                data = json.loads(body.decode("utf-8"))
                if not isinstance(data, dict) or set(data) != {"version", "changes"} or not (
                        isinstance(data["version"], str) and isinstance(data["changes"], dict)):
                    return self.error(400, "Укажите версию книги и словарь изменённых значений.")

            with self.server.lock:
                book = self.server.book
                result = talent_book.save(book, data["version"], data["changes"]) if save else talent_book.read(book)
            self.reply(200, {**result, "token": self.server.token})
        except WorkbookBusy as exc:
            self.error(423, str(exc))
        except WorkbookConflict as exc:
            self.error(409, str(exc))
        except (json.JSONDecodeError, UnicodeError, RecursionError):
            self.error(400, "Неверный формат JSON. Используйте UTF-8.")
        except (WorkbookError, ValueError) as exc:
            self.error(400, str(exc))
        except (BrokenPipeError, ConnectionResetError):
            pass
        except Exception:
            self.error(500, "Ошибка редактора. Проверьте книгу и повторите запрос.")


class LocalServer(ThreadingHTTPServer):
    # В Windows SO_REUSEADDR допускает два процесса на одном порту.
    allow_reuse_address = False
    daemon_threads = False  # Дождаться окончания записи при выходе.


def create_server(port=PORT, book=BOOK):
    server = LocalServer((HOST, port), Handler)
    server.origin = f"http://{HOST}" + (f":{server.server_port}" if server.server_port != 80 else "")
    server.book = Path(book)
    server.token = secrets.token_urlsafe(32)
    server.lock = Lock()
    return server


def running(port):
    connection = HTTPConnection(HOST, port, timeout=2)
    try:
        connection.request("GET", "/")
        response = connection.getresponse()
        return response.status == 200 and response.getheader("Server") == APP
    except (OSError, HTTPException):
        return False
    finally:
        connection.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=PORT)
    parser.add_argument("--open", action="store_true", help="Открыть редактор в браузере")
    args = parser.parse_args()
    if not 0 <= args.port <= 65535:
        parser.error("Номер порта должен быть от 0 до 65535.")
    try:
        server = create_server(args.port)
    except OSError:
        if not running(args.port):
            parser.error(f"Порт {args.port} недоступен. Укажите другой через --port.")
        webbrowser.open(f"http://{HOST}:{args.port}/")
        return
    with server:
        print(f"Редактор талантов — {server.origin}/   Выход — Ctrl+C", flush=True)
        if args.open:
            webbrowser.open(server.origin + "/")
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
