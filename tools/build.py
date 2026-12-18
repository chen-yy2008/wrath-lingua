"""Windows offline build. Does not install the mod or launch the game."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import zipfile

import catalog
import lexicon

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "build"
FILES = ("Info.json", "WrathLingua.dll", "Words.json", "ECDICT-LICENSE.txt")


def installed_game():
    import winreg
    for hive in (winreg.HKEY_LOCAL_MACHINE, winreg.HKEY_CURRENT_USER):
        for view in (winreg.KEY_WOW64_32KEY, winreg.KEY_WOW64_64KEY):
            try:
                with winreg.OpenKey(hive, r"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"
                                    r"\Steam App 1184370", 0, winreg.KEY_READ | view) as key:
                    game = Path(winreg.QueryValueEx(key, "InstallLocation")[0])
                    if (game / "Wrath.exe").is_file():
                        return game
            except OSError:
                pass
    raise FileNotFoundError("Run build.cmd with the game directory as an argument.")


def run(*args):
    subprocess.run(args, check=True, cwd=ROOT)


def fingerprints(game):
    data = game / "Wrath_Data"
    assets = data / "StreamingAssets"
    files = [data / "Managed/Assembly-CSharp.dll", assets / "Version.info"]
    files.extend(assets / "Localization" / name for name in ("zhCN.json", "enGB.json", "Sound.json"))
    return {p.name: catalog.digest(p.read_bytes()) for p in files}


def build(game):
    before = fingerprints(game)
    run(sys.executable, "-m", "unittest", "discover", "-s", "tests", "-v")
    rows = catalog.generate(game, OUT)
    lexicon.make(OUT, rows)
    managed = game / "Wrath_Data/Managed"
    csc = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    sources = [ROOT / p for p in ("src/Dialogue.cs", "src/Main.cs", "src/Index.cs", "build/Build.cs")]
    common = [csc, "/nologo", "/optimize+", "/codepage:65001", "/reference:" + str(managed / "0Harmony.dll"),
              "/reference:" + str(managed / "Newtonsoft.Json.dll")]
    refs = ["Assembly-CSharp", "Assembly-CSharp-firstpass", "UnityEngine", "UnityEngine.CoreModule",
            "UnityEngine.InputLegacyModule", "UnityEngine.IMGUIModule", "UnityEngine.UI",
            "UnityEngine.UIModule", "Unity.TextMeshPro", "UnityEngine.TextRenderingModule",
            "Owlcat.Runtime.Core", "Owlcat.Runtime.UI", "Owlcat.Runtime.UniRx", "UniRx",
            "UnityModManager/UnityModManager", "netstandard", "Owlcat.Runtime.Validation"]
    run(*common, "/target:library", "/out:" + str(OUT / "WrathLingua.dll"),
        *["/reference:" + str(managed / (name + ".dll")) for name in refs], *sources,
        ROOT / "src/Study.cs", ROOT / "src/Lookup.cs", ROOT / "src/Settings.cs")
    run(*common, "/define:SMOKE", "/target:exe", "/out:" + str(OUT / "Smoke.exe"), *sources, ROOT / "tests/Smoke.cs")
    run(OUT / "Smoke.exe", managed, OUT)
    if fingerprints(game) != before:
        raise RuntimeError("Source files changed during the build")
    package = OUT / "release" / "WrathLingua"
    package.mkdir(parents=True, exist_ok=True)
    hashes = {}
    with zipfile.ZipFile(OUT / "release" / "WrathLingua-v1.0.0.zip", "w", zipfile.ZIP_DEFLATED) as z:
        for filename in FILES:
            source = (ROOT / "src" if filename == "Info.json" else OUT) / filename
            shutil.copyfile(source, package / filename)
            hashes[filename] = catalog.digest(source.read_bytes())
            z.write(package / filename, "WrathLingua/" + filename)
    (OUT / "checksums.json").write_text(json.dumps({"game": before, "package": hashes}, indent=2),
                                        encoding="ascii")
    print("Source checksums unchanged. Release candidate in build/release.")


if __name__ == "__main__":
    build(Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else installed_game())
