"""Build a local subset of ECDICT for the words that occur in this game."""
import csv
import json
import re
import shutil
from pathlib import Path
from catalog import digest

CSV_SHA = "D1ECBDF9EE2B920AFB6F430CA6B6BB9F559588CF0DFF86E04BD255F9390843CC"
LICENSE_SHA = "F8552DD246F61A4E064569EAE6194A01C6B3D63B03BF27C6CA863593C549ED0F"


def vocab(rows):
    result = set()
    for _, _, line in rows.values():
        plain = re.sub(r"\{(?:/?[gnd]|name|race)(?:\|[^}]*)?\}", "", line, flags=re.I)
        result.update(re.findall("[a-z]+", plain.lower()))
    return result


def make(out):
    data, license_file = out / "dict/ecdict.csv", out / "dict/LICENSE"
    if not data.exists() or not license_file.exists():
        raise FileNotFoundError("Run python tools/fetch_dictionary.py once before the offline build")
    if digest(data.read_bytes()) != CSV_SHA or digest(license_file.read_bytes()) != LICENSE_SHA:
        raise ValueError("Check the ECDICT revision before using it")
    words = vocab(json.loads((out / "Voices.json").read_bytes()))
    definitions, forms = {}, {}
    with data.open(encoding="utf-8-sig", newline="") as stream:
        for fields in csv.reader(stream):
            if len(fields) < 11 or not fields[3]:
                continue
            base = fields[0].strip().lower()
            if not base.isascii() or not base.isalpha():
                continue
            definition = fields[3].replace("\\n", "\n").strip()
            if not definition or not re.search("[\u4e00-\u9fff]", definition):
                continue
            item = [base, fields[1].strip(), "\n".join(definition.splitlines()[:4])[:165]]
            if base in words and (base not in definitions or fields[0] == base):
                definitions[base] = item
            for change in fields[10].split("/"):
                tag, _, word = change.partition(":")
                if tag in ("p", "d", "i", "3", "s", "r", "t") and word in words:
                    forms.setdefault(word, item)
    selected = {w: definitions.get(w, forms.get(w)) for w in sorted(words) if w in definitions or w in forms}
    for word, item in forms.items():
        if selected[word][2].startswith(("v. ", "n. ")) and "分词" in selected[word][2] and len(selected[word][2]) < 35:
            selected[word] = item
    if len(selected) < 5000:
        raise ValueError("Unexpected dictionary size")
    print("Dictionary entries", len(selected), "of", len(words), "distinct tokens")
    (out / "Words.json").write_text(json.dumps(selected, ensure_ascii=False, sort_keys=True), encoding="utf8")
    shutil.copyfile(license_file, out / "ECDICT-LICENSE.txt")


if __name__ == "__main__":
    make(Path("build"))
