"""Optional one-time ECDICT download for a new checkout. No game data is sent."""
from pathlib import Path
from urllib.request import urlopen
from catalog import digest
from lexicon import CSV_SHA, LICENSE_SHA

REV = "39cfb9672c0906b63569e0453c2e6abfb9ab182a"


def fetch():
    folder = Path(__file__).resolve().parents[1] / "build/dict"
    folder.mkdir(parents=True, exist_ok=True)
    for name, checksum in [("ecdict.csv", CSV_SHA), ("LICENSE", LICENSE_SHA)]:
        path = folder / name
        if path.exists():
            if digest(path.read_bytes()) != checksum:
                raise ValueError("Existing file has unexpected digest: " + name)
            continue
        url = "https://raw.githubusercontent.com/skywind3000/ECDICT/" + REV + "/" + name
        with urlopen(url, timeout=120) as response:
            data = response.read(70_000_000)
        if digest(data) != checksum:
            raise ValueError("Download verification failed: " + name)
        with path.open("xb") as target:
            target.write(data)


if __name__ == "__main__":
    fetch()
