"""Verify the public WebGL package, or the local test build with --playtest."""
from pathlib import Path
import argparse
import gzip
import hashlib
import re
import zipfile


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def verify(archive, *, playtest=False):
    developer = ("DeveloperPanel", "DeveloperMode", "TestProfile", "Тестовый профиль")
    forbidden = ("VIKING_COPY_EDITOR", "LocalCopyEditor", "TestVideo", "vikingFixture",
                 "GoToTavern", "TavernManager", "PerformanceTestRunInfo",
                 "PerformanceTestRunSettings", "Проверка покупки без оплаты")
    if not playtest:
        forbidden += developer
    folder = archive.with_suffix("")
    size = archive.stat().st_size
    with zipfile.ZipFile(archive) as package:
        unpacked = sum(i.file_size for i in package.infolist())
        require(max(size, unpacked) <= 100_000_000, "Package exceeds 100 MB")
        html = package.read("index.html")
        build = set(re.findall(r"Build/[A-Za-z0-9_.-]+", html.decode()))
        require(len(build) == 4 and len(package.namelist()) == 6 and
                set(package.namelist()) == build | {"index.html", "platform.js"},
                "Files outside the four Unity payloads and two launch files")
        require(b"{{{" not in html and b"autoSyncPersistentDataPath" in html,
                "Invalid loader or persistence disabled")
        platform = package.read("platform.js")
        require((Path(__file__).parents[2] / "Assets/WebGLTemplates/Yandex/platform.js")
                .read_bytes().replace(b"\r\n", b"\n") == platform.replace(b"\r\n", b"\n"),
                "Stale Yandex SDK template")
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
                if playtest:
                    for marker in developer + ("ArcherSeal", "DevStart", "DevField"):
                        require(marker.encode() in content or marker.encode("utf-16le") in content,
                                "Missing test build marker " + marker)
                for marker in (b"WardShatter", b"AllyBadge", b"BossClock", b"gold.runPercent"):
                    require(marker in content, f"Missing {marker!r} in {name}")
    print(f"6 files, ZIP {size:,} bytes, unpacked {unpacked:,} bytes")
    print("SHA256", hashlib.sha256(archive.read_bytes()).hexdigest())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", nargs="?", type=Path)
    parser.add_argument("--playtest", action="store_true")
    args = parser.parse_args()
    default = "Builds/Playtest35.zip" if args.playtest else "Builds/Yandex.zip"
    verify(args.archive or Path(default), playtest=args.playtest)
