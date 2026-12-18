import json
import struct
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import catalog as c
import lexicon


class CatalogTests(unittest.TestCase):
    def test_only_verified_name_omission(self):
        key = "772005bb-6784-4dd8-aab4-0779f3e992ff"
        event = "CH0_MeetCamelia_02"
        rows, _ = c.select([key], {key: "{Name}，早"}, {key: "Morning"},
                           {key: event}, {event})
        self.assertIn(key, rows)
        self.assertFalse(c.select([key], {key: "{Name}，早"}, {key: "Morning"},
                                  {key: "another"}, {"another"})[0])

    def test_vocabulary(self):
        words = lexicon.vocab({"a": ["event", "hash", "{n}Ready{/n} {name} {g|City}home{/g}"]})
        self.assertEqual(words, {"ready", "home"})

    def test_exact_pairs(self):
        zh = {"A": "早安", "B": "再见", "C": "闲聊", "D": "无配音"}
        en = {"B": "Bye", "A": "Hello", "C": "Chat", "D": "Silent"}
        rows, report = c.select(["B", "A", "D"], zh, en, {"A": "x", "B": "y", "C": "z"}, {"x", "y", "z"})
        self.assertEqual(list(rows), ["A", "B"])
        self.assertEqual(rows["A"][-1], "Hello")
        self.assertEqual(report["no_sound_mapping"], 1)
        self.assertEqual(zh["A"], "早安")

    def test_rejected_inputs(self):
        for text, sound, event in [("Hi", "StopDialog", "StopDialog"),
                                   ("Hi", "x", "X"), ("same", "x", "x"),
                                   (" ", "x", "x"), (None, "x", "x"),
                                   ("Hi {name}", "x", "x"), ("<b>bad", "x", "x")]:
            rows, _ = c.select(["k"], {"k": "same"}, {"k": text},
                               {"k": sound}, {event})
            self.assertFalse(rows)
        self.assertFalse(c.select(["k"], {"k": "a"}, {"K": "b"}, {"k": "x"}, {"x"})[0])

    def test_duplicate_and_unknown_structure(self):
        self.assertIsNone(c.strings(b'{"strings":{"x":"a","x":"b"}}')["x"])
        for raw in (b'{"strings":[]}', b'invalid', b'{}', b'{"strings":{},"strings":{}}', b'\xff'):
            with self.assertRaises(ValueError):
                c.strings(raw)
        text = '{"strings":{"x":"中文\\n第二行"}}'.encode("utf-8-sig")
        self.assertEqual(c.strings(text)["x"], "中文\n第二行")

    def test_templates(self):
        for text in ("{n}{name}{/n}", "{g|City}Town{/g}", "{mf||ine}", "{mf||}",
                     "{d|a}B{/d}", "a\nb", "{mf|he|she}"):
            self.assertTrue(c.valid_format(text))
        for text in ("{n}bad", "a}", "{other}", "{n}{/d}", "{mf|a}", "{{name}}", "<br>"):
            self.assertFalse(c.valid_format(text))

    def test_blueprint_filter(self):
        with tempfile.TemporaryDirectory() as folder:
            p = Path(folder) / "test.zip"
            with zipfile.ZipFile(p, "w") as z:
                for name, kind in (("test", "BlueprintCue"), ("Cue_wrong", "BlueprintAnswer")):
                    z.writestr(name + ".jbp", json.dumps({"Data": {
                        "$type": "abc, " + kind, "Text": {"m_Key": name}}}))
            self.assertEqual(list(c.cue_keys(p)), ["test"])

    def test_media_and_events(self):
        with tempfile.TemporaryDirectory() as folder:
            p = Path(folder) / "test.pck"
            table = struct.pack("<4s6I", b"AKPK", 44, 1, 0, 0, 24, 0)
            p.write_bytes(table + struct.pack("<6I", 1, 17, 1, 60, 52, 0) + bytes(60))
            self.assertEqual(list(c.media_ids(p)), ["17"])
            p.write_bytes(p.read_bytes()[:-1])
            self.assertFalse(list(c.media_ids(p)))
            p.write_bytes(b"bad!" + p.read_bytes()[4:])
            with self.assertRaises(ValueError):
                list(c.media_ids(p))
            xml = Path(folder) / "test.xml"
            xml.write_text(r'<Events><Event Name="line"><ReferencedStreamedFiles>'
                           r'<File Id="17"><ShortName>Voices\English\Dialogs\a.wav</ShortName></File>'
                           r'</ReferencedStreamedFiles></Event><Event Name="StopDialog"/></Events>')
            self.assertEqual(c.voice_events(xml, {"17"}), {"line"})
            self.assertFalse(c.voice_events(xml, {"18"}))

    def test_reproducible(self):
        args = ({"a": "甲", "b": "乙"}, {"a": "foo", "b": "bar"},
                {"a": "s", "b": "t"}, {"s", "t"})
        self.assertEqual(json.dumps(c.select(["a", "b"], *args)),
                         json.dumps(c.select(["b", "a", "a"], *args)))
