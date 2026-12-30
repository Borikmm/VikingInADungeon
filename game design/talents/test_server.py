"""HTTP-проверки редактора. Все записи направлены во временные копии книг."""
from concurrent.futures import ThreadPoolExecutor
from http.client import HTTPConnection
import json
from pathlib import Path
import shutil
import sys
import tempfile
from threading import Thread
import unittest
from unittest.mock import patch

import server
from xlsx_cells import load


API = "/api/talents"
KEY = "feat.Pierce.1.power"


class EditorTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.book = Path(temp.name) / server.BOOK.name
        shutil.copyfile(server.BOOK, self.book)
        self.texts = self.book.with_name("Тексты.xlsx")
        shutil.copyfile(server.BOOK.with_name(self.texts.name), self.texts)
        self.http = server.create_server(port=0, book=self.book)
        self.addCleanup(self.http.server_close)
        self.port = self.http.server_port
        worker = Thread(target=self.http.serve_forever, args=(.02,))
        worker.start()
        self.addCleanup(worker.join)
        self.addCleanup(self.http.shutdown)

    def request(self, method="GET", path=API, body=None, headers=None):
        connection = HTTPConnection("127.0.0.1", self.port, timeout=10)
        try:
            connection.request(method, path, body=body, headers=headers or {})
            reply = connection.getresponse()
            self.assertIsNone(reply.getheader("Access-Control-Allow-Origin"))
            raw = reply.read()
            if reply.headers.get_content_type() == "application/json":
                raw = json.loads(raw)
                if reply.status >= 400:
                    self.assertTrue(raw["error"])
            return reply.status, raw
        finally:
            connection.close()

    def session(self):
        status, data = self.request()
        self.assertEqual(status, 200, data.get("error"))
        self.headers = {"Origin": self.http.origin, "X-Editor-Token": data["token"],
                        "Content-Type": "application/json"}
        self.version = data["version"]
        return data

    def post(self, value):
        body = json.dumps({"version": self.version, "changes": {KEY: value}})
        return self.request("POST", body=body, headers=self.headers)

    def test_only_public_files(self):
        for path in ["/", "/index.html", "/atlas.css", "/rank-text.js", "/lab.js",
                     "/docs/concepts/VikingTemple/Art/i-cheat-death.png", "/boss-preview.js",
                     "/docs/concepts/BossMotion/Fire/Art/Hall.png", "/docs/concepts/BossMotion/Art/rock0.png",
                     "/docs/concepts/VikingTemple/Art/i-thunder.png",
                     "/Assets/Resources/Saga/CommonTalent.png", "/Assets/Resources/Fonts/Nunito-900.ttf",
                     "/Assets/Resources/Fonts/Ponomr/Ponomar-Regular.ttf"]:
            with self.subTest(path=path):
                status, content = self.request(path=path)
                self.assertEqual(status, 200)
                self.assertTrue(content)
        for path in ["/server.py", "/README.md", "/start.cmd", "/stats.test.cjs", "/../index.html",
                     "//index.html", "/%2e%2e/index.html", "/Assets/Resources/Saga/../../index.html",
                     "/Assets/Resources/Saga/CommonTalent.png.meta", "/Assets/Resources/Fonts/other.ttf",
                     "/Assets/Resources/anything.xlsx", "http://example.org/index.html"]:
            with self.subTest(path=path):
                self.assertEqual(self.request(path=path, headers={"Host": f"127.0.0.1:{self.port}"})[0], 404)

    def test_post_requires_local_session_and_bounded_json(self):
        self.session()
        for field in ("Origin", "Host", "X-Editor-Token"):
            headers = dict(self.headers, **{field: "wrong"})
            self.assertEqual(self.request("POST", body=b"{}", headers=headers)[0], 403)
        self.assertEqual(self.request(headers={"Host": "localhost"})[0], 403)
        for field in ("Origin", "X-Editor-Token"):
            headers = {key: value for key, value in self.headers.items() if key != field}
            self.assertEqual(self.request("POST", body=b"{}", headers=headers)[0], 403)
        for data in (b"[]", b"{bad", b"{}", b"\xff"):
            self.assertEqual(self.request("POST", body=data, headers=self.headers)[0], 400)
        self.assertEqual(self.request("POST", body=b"x"*(server.LIMIT + 1), headers=self.headers)[0], 413)
        self.assertEqual(self.request("POST", body=b"{}", headers={
            **self.headers, "Content-Type": "text/plain"})[0], 415)
        self.assertEqual(self.post(1000)[0], 400)
        self.assertEqual(self.request()[1]["version"], self.version)

    def test_text_and_power_round_trip_together(self):
        data = self.session()
        changes = {
            "feat.Pierce.name": "Грозный пробой",
            "feat.Pierce.effect": "Первый удар & бонус",
            "feat.Pierce.info1": "Целая цель.\nУрон +{0}.",
            KEY: (data["fields"][KEY]["value"] + 1) % 1000,
        }
        body = json.dumps({"version": self.version, "changes": changes}, ensure_ascii=False).encode("utf-8")
        status, saved = self.request("POST", body=body, headers=self.headers)
        self.assertEqual(status, 200, saved.get("error"))
        self.assertEqual(saved, self.request()[1])
        self.assertEqual(self.request("POST", body=body, headers=self.headers)[0], 409)
        for key, value in changes.items():
            field = saved["fields"][key]
            self.assertEqual(field["value"], value)
            self.assertEqual(load(self.book.parent / field["file"])[1][field["sheet"]][field["cell"]], value)
        for row in saved["ranks"]["Pierce"]:
            self.assertEqual(row["name"], changes["feat.Pierce.name"])
            self.assertEqual(row["effect"], changes["feat.Pierce.effect"])
        self.assertEqual(saved["ranks"]["Pierce"][1]["template"], data["ranks"]["Pierce"][1]["template"])

    def test_invalid_or_busy_text_leaves_both_books_untouched(self):
        data = self.session()
        changes = {KEY: (data["fields"][KEY]["value"] + 1) % 1000, "feat.Giant.info1": "{0}"}
        body = json.dumps({"version": self.version, "changes": changes})
        self.assertEqual(self.request("POST", body=body, headers=self.headers)[0], 400)
        changes["feat.Giant.info1"] = "За {1} убийств +{0}. Предел {2}."
        self.texts.with_name("~$" + self.texts.name).touch()
        self.assertTrue(self.request()[1]["busy"])
        body = json.dumps({"version": self.version, "changes": changes})
        self.assertEqual(self.request("POST", body=body, headers=self.headers)[0], 423)
        self.assertEqual(self.request()[1]["version"], self.version)

    def test_all_texts_fit_in_one_request(self):
        data = self.session()
        changes = {}
        for key, field in data["fields"].items():
            value = field["value"]
            if isinstance(value, str):
                length = len(value.encode("utf-16-le")) // 2
                changes[key] = value + "я" * (field["max"] - length)
        self.assertEqual(len(changes), 232)
        body = json.dumps({"version": self.version, "changes": changes}).encode("ascii")
        self.assertLessEqual(len(body), server.LIMIT)
        status, saved = self.request("POST", body=body, headers=self.headers)
        self.assertEqual(status, 200, saved.get("error"))
        for key, text in changes.items():
            self.assertEqual(saved["fields"][key]["value"], text)

    def test_two_writers_one_version(self):
        field = self.session()["fields"][KEY]
        original = field["value"]
        choices = [(original + n) % 1000 for n in (1, 2)]
        with ThreadPoolExecutor(2) as pool:
            results = list(pool.map(self.post, choices))
        self.assertCountEqual([status for status, _ in results], [200, 409])
        winner = next(i for i, (status, _) in enumerate(results) if status == 200)
        self.assertEqual(load(self.book)[1][field["sheet"]][field["cell"]], choices[winner])
        self.assertEqual(results[winner][1]["fields"][KEY]["value"], choices[winner])
        self.assertNotEqual(results[winner][1]["version"], self.version)
        self.assertEqual(results[winner][1], self.request()[1])

    def test_busy_and_internal_error(self):
        self.session()
        self.book.with_name("~$" + self.book.name).touch()
        self.assertEqual(self.post(42)[0], 423)
        with patch.object(server.talent_book, "read", side_effect=RuntimeError("private")):
            status, data = self.request()
            self.assertEqual(status, 500)
            self.assertNotIn("private", data["error"])

    def test_second_launch_opens_running_editor(self):
        self.assertTrue(server.running(self.port))
        with self.assertRaises(OSError):
            with server.create_server(self.port, self.book):
                pass
        with patch.object(sys, "argv", ["server.py", "--open", "--port", str(self.port)]), \
                patch.object(server, "create_server", side_effect=OSError), \
                patch.object(server.webbrowser, "open") as opener:
            server.main()
            opener.assert_called_once_with(self.http.origin + "/")


if __name__ == "__main__":
    unittest.main()
