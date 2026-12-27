"""No game data. Three marker selectors, one terminal clip and a compact archive fixture."""

import copy
from hashlib import sha256
import json
from pathlib import Path
import sys
import tempfile
import unittest
from zipfile import ZipFile

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from build_omni_skin import correct_scene_author_contracts, scene_document
from lighting_full_combo import correct_archive, correct_full_combo_scene, full_combo_root
from lighting_package_compaction import json_bytes


def original_scene(duration=2500, compact=False):
    scene = scene_document("l2i" if compact else "omni.fc.root")
    scene["completionOutro"] = duration
    for index, layout in enumerate(("p1", "p2", "dp")):
        name = "omni.fc." + layout
        local = f"l{index}" if compact else name + ".template"
        original = {"id": name, "type": "recorded-animation", "animation": name, "target": {"kind": "global"},
                    "blend": "inherit", "slot": "decoration", "properties": {"visible": False, "z": -100},
                    "effects": [], "children": []}
        scene["templates"].append({"id": local, "root": original})
        scene["instances"].append({"id": name + ".instance", "template": local,
                                    "material": {"slot": "decoration", "resource": f"markers/frame-{layout}-information"}})
        scene["bindings"].append({"id": name + ".visible", "target": name, "property": "visible", "source": "gameplay.full-combo"})
        scene["tracks"].append({"id": name + ".lifecycle", "target": name, "type": "tween", "property": "opacity",
                                "trigger": "gameplay.complete", "loop": False, "easing": "step",
                                "keyframes": [{"id": name + ".start", "time": 0, "value": 1},
                                              {"id": name + ".end", "time": duration, "value": 0}]})
    return scene


class FullComboGateTests(unittest.TestCase):
    def assert_separate(self, scene):
        for pair, binding, track in zip(scene["templates"], scene["bindings"], scene["tracks"]):
            gate = pair["root"]
            self.assertEqual("container", gate["type"])
            self.assertEqual("decoration", gate["slot"])
            self.assertEqual({"visible": False, "z": -100}, gate["properties"])
            self.assertEqual(gate["id"], binding["target"])
            clip, = gate["children"]
            self.assertEqual(gate["id"], clip["animation"])
            self.assertEqual("recorded-animation", clip["type"])
            self.assertNotIn("slot", clip)
            self.assertNotEqual(track["target"], binding["target"])
            self.assertEqual(clip["id"], track["target"])
            self.assertEqual(gate, full_combo_root(binding["target"]))

    def test_repackaging_keeps_markers_and_timing_and_is_idempotent(self):
        for duration in (2500, 3000, 3500):
            scene = original_scene(duration)
            del scene["templates"][0]["root"]["slot"]
            before = copy.deepcopy(scene)
            changes = correct_scene_author_contracts(scene)
            self.assertEqual(["omni.fc.p1"], changes["fullComboSlotRoots"])
            self.assertEqual(["omni.fc.p1", "omni.fc.p2", "omni.fc.dp"], changes["fullComboGateRoots"])
            self.assert_separate(scene)
            for field in ("instances", "bindings", "completionOutro"):
                self.assertEqual(before[field], scene[field])
            for track, original in zip(scene["tracks"], before["tracks"]):
                self.assertEqual(original, dict(track, target=original["target"]))
            repaired = copy.deepcopy(scene)
            self.assertFalse(any(correct_scene_author_contracts(scene).values()))
            self.assertEqual(repaired, scene)

    def test_refuse_unverified_marker_animation_or_lifecycle(self):
        for edit in (lambda s: s["instances"][1]["material"].update(resource="markers/frame-p1-information"),
                     lambda s: s["templates"][0]["root"].update(animation="other"),
                     lambda s: s["templates"][0]["root"].update(slot="playfield.lane-surface"),
                     lambda s: s["bindings"][0].update(source="gameplay.complete"),
                     lambda s: s["tracks"][1]["keyframes"][1].update(time=1200),
                     lambda s: s["tracks"][2].update(loop=True),
                     lambda s: s["tracks"].append(s["tracks"][0])):
            scene = original_scene()
            edit(scene)
            with self.assertRaises(ValueError):
                correct_full_combo_scene(scene)

    def test_compact_parent_retargets_shared_paths_and_preserves_every_other_member(self):
        with tempfile.TemporaryDirectory() as tmp:
            source, dest = Path(tmp) / "parent.osk", Path(tmp) / "new.osk"
            with ZipFile(source, "x") as pack:
                pack.writestr("gameplay-skin.json", json_bytes({"contentCatalog": "gameplay/content.json"}))
                paths = []
                for duration in (2500, 3000, 3500):
                    data = json_bytes(original_scene(duration, compact=True))
                    paths.append("config/s" + sha256(data).hexdigest() + ".json")
                    pack.writestr(paths[-1], data)
                choices = [{"value": f"fc{i:02}", "scene": paths[i % 3]} for i in range(25)]
                pack.writestr("gameplay/content.json", json_bytes({"modules": [{"id": "full-combo", "choices": choices}]}))
                pack.writestr("clip.json.br", b"unchanged-clip")
            old = source.read_bytes()
            receipt = correct_archive(source, dest)
            self.assertEqual(source.read_bytes(), old)
            self.assertEqual(2, receipt["preservedMembers"])
            with ZipFile(dest) as pack:
                self.assertTrue(set(paths).isdisjoint(pack.namelist()))
                self.assertEqual(b"unchanged-clip", pack.read("clip.json.br"))
                new = json.loads(pack.read("gameplay/content.json"))["modules"][0]["choices"]
                self.assertEqual([dict(c, scene=receipt["changed"][c["scene"]]) for c in choices], new)
                for c in new[:3]:
                    data = pack.read(c["scene"])
                    self.assertEqual(c["scene"], "config/s" + sha256(data).hexdigest() + ".json")
                    self.assert_separate(json.loads(data))
            with self.assertRaises(FileExistsError):
                correct_archive(source, dest)
            with self.assertRaisesRegex(ValueError, "already"):
                correct_archive(dest, source)


if __name__ == "__main__":
    unittest.main()
