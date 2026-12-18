"""Read local WotR resources. Only the ignored build directory receives text."""
import collections
import hashlib
import json
import re
import struct
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

GAME_SHA = "2CB7160B7154D4FFACC77B9C51B1EB26199E1294300F04FDFC073367B2EF8953"
VERSION_SHA = "4B4376FC0615EC7D8BB056B11DA19D55A74FED18E0B08A60134701E9039791EE"


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def unique(pairs):
    obj = {}
    for key, value in pairs:
        obj[key] = None if key in obj else value
    return obj


def strings(raw):
    root = json.loads(raw.decode("utf-8-sig"), object_pairs_hook=unique)
    if not isinstance(root, dict) or not isinstance(root.get("strings"), dict):
        raise ValueError("Unsupported localization format")
    return root["strings"]


def media_ids(path):
    # Wwise AKPK v1. Read the streamed file table only, never the audio.
    size = path.stat().st_size
    with path.open("rb") as stream:
        magic, length, version, languages, banks, media, extra = struct.unpack(
            "<4s6I", stream.read(28))
        if (magic != b"AKPK" or version != 1 or length + 8 > size or
                length != 20 + languages + banks + media + extra):
            raise ValueError("Unsupported sound package")
        stream.seek(28 + languages + banks)
        count, = struct.unpack("<I", stream.read(4))
        if media != count * 20 + 4:
            raise ValueError("Invalid stream table")
        for file_id, block, length_bytes, start, _ in struct.iter_unpack(
                "<5I", stream.read(media - 4)):
            offset = block * start
            if length + 8 <= offset and length_bytes > 44 and offset + length_bytes <= size:
                yield str(file_id)


def voice_events(xml_path, ids):
    names = set()
    for _, event in ET.iterparse(xml_path):
        if event.tag != "Event":
            continue
        for file in event.findall("./ReferencedStreamedFiles/File"):
            if (file.get("Id") in ids and file.findtext("ShortName", "").startswith(
                    "Voices\\English\\Dialogs\\") and event.get("Name")):
                names.add(event.get("Name"))
                break
        event.clear()
    return names


def cue_keys(archive, answers=None):
    with zipfile.ZipFile(archive) as z:
        for item in z.infolist():
            if not item.filename.endswith(".jbp"):
                continue
            raw = z.read(item)
            if b', BlueprintCue"' not in raw and b', BlueprintAnswer"' not in raw:
                continue
            data = json.loads(raw)["Data"]
            kind = data["$type"].split(", ")[-1]
            if kind not in ("BlueprintCue", "BlueprintAnswer"):
                continue
            text = data.get("Text") or {}
            key = text.get("m_Key")
            if key and not text.get("Shared"):
                if kind == "BlueprintCue":
                    yield key
                elif answers is not None:
                    answers.add(key)


def valid_format(text):
    # Recognize the local build's narrator, encyclopedia and dynamic tokens.
    if re.search(r"[<>\x00-\x08\x0b\x0c\x0e-\x1f]", text):
        return False
    stack = []
    for part in re.split(r"(\{[^{}]*\})", text):
        if not re.fullmatch(r"\{[^{}]*\}", part):
            if "{" in part or "}" in part:
                return False
            continue
        fields = part[1:-1].split("|")
        tag = fields[0]
        if part == "{n}" or (tag in ("g", "d") and len(fields) == 2 and fields[1]):
            stack.append(tag)
        elif tag.startswith("/") and len(fields) == 1:
            if not stack or tag[1:] != stack.pop():
                return False
        elif part in ("{name}", "{Name}", "{race}", "{br}", "{respec_cost}", "{custom_companion_cost}"):
            continue
        elif tag == "flag" and len(fields) == 2 and fields[1]:
            continue
        elif tag == "mf" and len(fields) == 3:
            # The game uses empty alternatives for optional suffixes.
            continue
        else:
            return False
    return not stack


def select(keys, zh, en, sound, events):
    rows = {}
    counts = collections.Counter()
    for key in sorted(set(keys)):
        event = sound.get(key)
        if not isinstance(event, str) or not event.strip():
            counts["no_sound_mapping"] += 1
        elif event == "StopDialog" or event not in events:
            counts["no_verified_english_media"] += 1
        else:
            cn, gb = zh.get(key), en.get(key)
            if not all(isinstance(t, str) and t.strip() for t in (cn, gb)):
                counts["missing_empty_or_duplicate"] += 1
            elif cn.strip() == gb.strip():
                counts["same_text"] += 1
            elif not valid_format(cn) or not valid_format(gb):
                counts["unsafe_format"] += 1
            elif (cn.lower().count("{name}") != gb.lower().count("{name}") and
                  not (key == "772005bb-6784-4dd8-aab4-0779f3e992ff" and
                       event == "CH0_MeetCamelia_02" and "{Name}" in cn and "{" not in gb)):
                counts["name_mismatch"] += 1
            else:
                rows[key] = [event, digest(cn.encode("utf-8")), gb]
                counts["accepted"] += 1
    return rows, dict(counts)


def generate(game, out):
    data = game / "Wrath_Data"
    assets = data / "StreamingAssets"
    audio = assets / "Audio/GeneratedSoundBanks/Windows"
    if (digest((data / "Managed/Assembly-CSharp.dll").read_bytes()) != GAME_SHA or
            digest((assets / "Version.info").read_bytes()) != VERSION_SHA):
        raise ValueError("Unsupported game build. Verify the dialog API before rebuilding.")
    raw = [(assets / "Localization" / (name + ".json")).read_bytes()
           for name in ("zhCN", "enGB", "Sound")]
    zh, en, sound = map(strings, raw)
    packages = list(audio.rglob("*VO*.pck")) + list(audio.rglob("*Narrative.pck"))
    ids = {i for p in packages for i in media_ids(p)}
    events = voice_events(audio / "SoundbanksInfo.xml", ids)
    answers = set()
    keys = set(cue_keys(game / "blueprints.zip", answers))
    rows, counts = select(keys | sound.keys(), zh, en, sound, events)
    missing = collections.Counter()
    for k in keys & sound.keys() - rows.keys():
        missing["stop" if sound[k] == "StopDialog" else "unverified"] += 1
    if not rows:
        raise ValueError("No confirmed voiced dialog")
    info = dict(version="2.7.0x", packages=len(packages), media_ids=len(ids),
                cues=len(keys), sound_keys=len(sound), mapped_cues=len(keys & sound.keys()),
                prologue=sum(value[0].startswith("CH0_") for value in rows.values()),
                dialog_rows=len(keys & rows.keys()), other_rows=len(rows.keys() - keys),
                banter_rows=sum(r[0].startswith("Banter_") for r in rows.values()),
                skipped_dialog=dict(missing), results=counts)
    out.mkdir(parents=True, exist_ok=True)
    # Sorted masks describe eligible positions in the fingerprinted installation.
    # No keys, audio names, language files or dialogue text go into the mod.
    import base64
    supported = set(rows)
    for key in (keys | answers) - supported:
        cn, gb = zh.get(key), en.get(key)
        if (isinstance(cn, str) and isinstance(gb, str) and cn.strip() and gb.strip()
                and cn.strip() != gb.strip() and valid_format(cn) and valid_format(gb)):
            supported.add(key)
    order = sorted(zh)
    def mask(group):
        bits = bytearray((len(order)+7)//8)
        for i, key in enumerate(order):
            if key in group:
                bits[i//8] |= 1 << (i%8)
        return base64.b64encode(bits).decode("ascii")
    info.update(all_dialog=len(keys & supported), answers=len(answers),
                supported_answers=len(answers & supported), indexed=len(supported))
    (out / "report.json").write_text(json.dumps(info, indent=2), encoding="utf-8")
    hashes = dict(Game=GAME_SHA, Version=VERSION_SHA, Eligible=mask(supported), Voiced=mask(rows),
                  Chinese=digest(raw[0]), English=digest(raw[1]), Sound=digest(raw[2]))
    constants = "".join('internal const string %s = "%s";\n' % item for item in hashes.items())
    (out / "Build.cs").write_text("namespace WrathLingua { internal static class Build {\n"
                                  + constants + "} }\n", encoding="ascii")
    print(json.dumps(info, indent=2))
    return {key: (None, None, en[key]) for key in supported}


if __name__ == "__main__":
    import sys
    generate(Path(sys.argv[1]), Path(sys.argv[2]))
