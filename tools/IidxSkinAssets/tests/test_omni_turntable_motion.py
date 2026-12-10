import copy
import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
from zipfile import ZipFile

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from omni_turntable_motion import CATALOG, encode, upgrade_scene, write_package


def node(identity, children=None, resource=None):
    return {"id": identity, "type": "projective-sprite" if resource else "container", "resource": resource,
            "properties": {"origin": "centre", "x": .2, "y": .6}, "children": children or []}


def rotation(target, clock, period, angle=360):
    return {"id": target + ".rotation", "type": "tween", "target": target, "property": "rotation",
            "easing": "linear", "clock": clock, "loop": True, "keyframes": [
                {"id": target + ".start", "time": 0, "value": 0}, {"id": target + ".end", "time": period, "value": angle}]}


def scene(nested):
    left, right = node("left", resource="disc"), node("right", resource="disc")
    tracks = [rotation("left", "input.motion-revolutions-1", 1),
              rotation("right", "input.motion-revolutions-2", 1, -360),
              {"id": "quad", "target": "right", "property": "projective-quad"}]
    if nested:
        left = node("idle", [node("counts", [left])])
        tracks.extend([rotation("counts", "input.motion-counts-1", 360), rotation("idle", "timing.time", 1000)])
    return {"root": node("root", [left, right]), "templates": [], "tracks": tracks}


class TestOmniTurntableMotion(unittest.TestCase):
    def test_keeps_projected_art_and_mirrored_dp_angle(self):
        for nested in (False, True):
            with self.subTest(nested=nested):
                data = scene(nested)
                original = copy.deepcopy(data)
                result = upgrade_scene(data)
                self.assertEqual(result["removedMotorTracks"], 2 if nested else 0)
                self.assertEqual(data["root"], original["root"])
                expected = original["tracks"][:3]
                expected[0]["clock"] = "input.turntable-revolutions-1"
                expected[1]["clock"] = "input.turntable-revolutions-2"
                self.assertEqual(data["tracks"], expected)

    def test_another_sides_counts_cannot_be_removed(self):
        data = scene(True)
        data["tracks"][3]["clock"] = "input.motion-counts-2"
        original = copy.deepcopy(data)
        with self.assertRaises(ValueError):
            upgrade_scene(data)
        self.assertEqual(data, original)

    def test_shared_frame_scene_is_rehashed_once_across_choices_and_variants(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source, output = root / "old.osk", root / "new.osk"
            raw = encode(scene(True))
            old = f"config/s{hashlib.sha256(raw).hexdigest()}.json"
            choices = [{"value": f"t{index}", "scene": old, "variants": [{"when": {"frame": "team"}, "scene": old}]}
                       for index in range(2)]
            with ZipFile(source, "w") as archive:
                archive.writestr(CATALOG, encode({"modules": [{"id": "turntable", "choices": choices}]}))
                archive.writestr(old, raw)
                archive.writestr("art/disc.png", b"existing texture")
            receipt = write_package(source, output)
            self.assertEqual(len(receipt["scenes"]), 1)
            with ZipFile(output) as archive:
                values = json.loads(archive.read(CATALOG))["modules"][0]["choices"]
                new = values[0]["scene"]
                self.assertEqual(new, f"config/s{hashlib.sha256(archive.read(new)).hexdigest()}.json")
                self.assertEqual({v["scene"] for c in values for v in [c, *c["variants"]]}, {new})
                self.assertNotIn(old, archive.namelist())
                self.assertEqual(archive.read("art/disc.png"), b"existing texture")
            with self.assertRaises(FileExistsError):
                write_package(source, output)
