"""Verify release contents without uploading files or opening the game."""
import hashlib
import json
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ALLOWED = {"Info.json", "WrathLingua.dll", "Words.json", "ECDICT-LICENSE.txt"}


def verify(package):
    checks = json.loads((ROOT / "build/checksums.json").read_bytes())["package"]
    with zipfile.ZipFile(package) as z:
        expected = {"WrathLingua/" + f for f in ALLOWED}
        if len(z.namelist()) != len(expected) or set(z.namelist()) != expected or z.testzip():
            raise ValueError("Unexpected archive contents")
        for filename in ALLOWED:
            data = z.read("WrathLingua/" + filename)
            if hashlib.sha256(data).hexdigest().upper() != checks[filename]:
                raise ValueError("Hash mismatch: " + filename)
            if data != (package.parent / "WrathLingua" / filename).read_bytes():
                raise ValueError("Staging mismatch: " + filename)
        info = json.loads(z.read("WrathLingua/Info.json"))
        if info != json.loads((ROOT / "src/Info.json").read_bytes()):
            raise ValueError("Incorrect version")
        if z.read("WrathLingua/ECDICT-LICENSE.txt") != (ROOT / "build/dict/LICENSE").read_bytes():
            raise ValueError("Missing dictionary license")
        words = json.loads(z.read("WrathLingua/Words.json"))
        if not words or any(not w.isascii() or not w.isalpha() or len(item) != 3
                            for w, item in words.items()):
            raise ValueError("Bad dictionary schema")
        dll = z.read("WrathLingua/WrathLingua.dll")
        for marker in ("Voices.json", "LocalTrial", str(ROOT), "Saved Games"):
            if any(marker.encode(enc) in dll for enc in ("utf-8", "utf-16le")):
                raise ValueError("Unexpected local dependency")
    return hashlib.sha256(package.read_bytes()).hexdigest()


if __name__ == "__main__":
    version = json.loads((ROOT / "src/Info.json").read_bytes())["Version"]
    path = ROOT / "build/release" / ("WrathLingua-v" + version + ".zip")
    checksum = verify(path)
    path.with_suffix(".zip.sha256").write_bytes((checksum + "  " + path.name + "\n").encode("ascii"))
    print(path.name, checksum)
