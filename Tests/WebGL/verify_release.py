"""Verify a WebGL package against the current game and release requirements."""
from pathlib import Path
import argparse
import gzip
import hashlib
import re
import zipfile


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def verify(archive):
    forbidden = ("DeveloperPanel", "DeveloperMode", "DeveloperTree", "DeveloperRules",
                 "DeveloperTalent", "DeveloperRanks", "DevStart", "DevField", "TestProfile",
                 "Тестовый профиль", "VIKING_COPY_EDITOR", "LocalCopyEditor", "TestVideo", "vikingFixture",
                 "GoToTavern", "TavernManager", "PerformanceTestRunInfo",
                 "PerformanceTestRunSettings", "Проверка покупки без оплаты")
    folder = archive.with_suffix("")
    size = archive.stat().st_size
    with zipfile.ZipFile(archive) as package:
        unpacked = sum(i.file_size for i in package.infolist())
        require(max(size, unpacked) <= 100_000_000, "Package exceeds 100 MB")
        html = package.read("index.html")
        build = set(re.findall(r"Build/[A-Za-z0-9_.-]+", html.decode()))
        scripts = ("locales.js", "cloud.js", "platform.js")
        require(len(build) == 4 and len(package.namelist()) == 8 and
                set(package.namelist()) == build | {"index.html", *scripts},
                "Expected four Unity payloads and four launch files")
        require(b"{{{" not in html and b"autoSyncPersistentDataPath" in html,
                "Invalid loader or persistence disabled")
        platform = package.read("platform.js")
        for script in scripts:
            require((Path(__file__).parents[2] / "Assets/WebGLTemplates/Yandex" / script)
                    .read_bytes().replace(b"\r\n", b"\n") == package.read(script).replace(b"\r\n", b"\n"),
                    "Stale Yandex SDK template " + script)
        require(html.index(b"locales.js") < html.index(b"cloud.js") < html.index(b"platform.js")
                < html.index(b"VikingPlatform.ready") < html.index(b"createUnityInstance"),
                "Localizations and profile must load before Unity")
        require(b"window.VikingLocales" in package.read("locales.js") and b"environment.i18n.lang" in platform,
                "Missing localizations or SDK language detection")
        require(b"getPriceCurrencyImage" in platform, "Missing SDK currency image")
        for name in package.namelist():
            content = package.read(name)
            require(content == (folder / name).read_bytes(), "Stale ZIP entry " + name)
            if name.endswith(".unityweb"):
                content = gzip.decompress(content)
            for marker in forbidden:
                require(marker.encode() not in content and marker.encode("utf-16le") not in content,
                        f"Unexpected {marker} in {name}")
            if ".data." in name:
                for marker in (b"WardShatter", b"AllyBadge", b"BossClock", b"gold.runPercent",
                               b"Title-en", b"Localization/Translations",
                               b"ArcherSeal", b"ArcherLock", b"ArcherHint", b"field.lampHpPercent"):
                    require(marker in content, f"Missing {marker!r} in {name}")
    print(f"8 files, ZIP {size:,} bytes, unpacked {unpacked:,} bytes")
    print("SHA256", hashlib.sha256(archive.read_bytes()).hexdigest())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", nargs="?", type=Path, default=Path("Builds/Yandex.zip"))
    verify(parser.parse_args().archive)
