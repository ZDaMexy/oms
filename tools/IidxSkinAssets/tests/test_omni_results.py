"""Regression checks for the two private solo authoring recipes. No artwork required."""

from pathlib import Path
import json
import sys
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from omni_result_motion import pair_backgrounds
import omni_results as results
import omni_standard_panel as panel


class FixturePage(results.Scorecard):
    """Capture what the page would bind without reading a game archive."""

    def __init__(self):
        frames = [results.TRICORO, results.SPADA, *results.PENDUAL, "iidx21", "iidx23", "iidx24", "iidx25", "iidx26"]
        super().__init__(self, frames + ["iidx" + number for number in results.ARC])

    def read(self, name):
        return name.encode()

    def movie(self, name, **kwargs):
        pass


class TestStandard(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        import brotli
        page = FixturePage()
        with patch.object(panel, "guest_textures", return_value=("reference-left", "reference-right")):
            results.standard(page, object())
        page.finish()
        cls.page = page
        cls.elements = {item["id"]: item for item in page.elements}
        cls.clips = {item["id"]: json.loads(brotli.decompress(page.files[item["path"]]))
                     for item in page.elements if item["type"] == "animation"}

    def test_optional_references_have_no_effect_on_the_standalone_recipe(self):
        page = FixturePage()
        results.standard(page)
        page.finish()
        self.assertNotIn("arrangements", page.document)
        self.assertFalse(any(e["id"].startswith(("tri-", "guest-", "blade-")) for e in page.elements))

    def test_combo_break_rows_count_notes_without_relabelling_mania(self):
        lightning = FixturePage()
        with patch.object(lightning, "original", side_effect=lambda name: name):
            results.lightning_counts(lightning)
        elements = {element["id"]: element for element in lightning.elements}
        for item in (self.elements["j-5"], elements["breaks"]):
            self.assertEqual("score.combo-break-notes", item["source"])
            self.assertEqual({"score.ruleset": "bms", "score.has-combo-break": True}, item["when"])
        self.assertEqual("score.max-combo", elements["combo-value"]["source"])
        self.assertEqual("hit.miss", self.elements["m-5"]["source"])

    def test_changed_layouts_never_relabel_or_cover_mania_statistics(self):
        layouts = self.page.document["arrangements"]
        for layout in layouts:
            self.assertIn(layout["when"]["score.ruleset"], ("bms", "mania"))
            for name, bounds in layout["bounds"].items():
                self.assertIn(name, self.elements)
                if bounds is None:
                    continue
                x, y, width, height, *right = bounds
                self.assertGreaterEqual(min(bounds), 0)
                self.assertLessEqual(max([x] + right) + width, 1280)
                self.assertLessEqual(y + height, 720)
        tri, spada, pendual, six, jp = (layout["bounds"] for layout in layouts)
        names = ("j-0", "j-1", "j-2", "m-3", "m-4", "m-5")
        self.assertEqual(6, len({six[k][0] for k in names}))
        self.assertEqual(1, len({six[k][1] for k in names}))
        self.assertEqual("hit.miss", self.elements["m-5"]["source"])
        for i, name in enumerate(names):
            self.assertEqual(six[name][4], six[name][0] + 853)
            self.assertLess(six[f"l-note-{i}"][1], six[name][1])
        self.assertEqual(jp["history"], spada["history"])
        self.assertNotIn("l-note-5", jp)
        self.assertEqual(1, len({tri[f"j-{i}"][1] for i in range(5)}))
        self.assertIsNone(tri["j-5"])
        self.assertLess(tri["score-score"][1], tri["best-score"][1])
        self.assertEqual(16, spada["history"][1])
        self.assertGreater(spada["difference"][0], 390)
        self.assertLess(spada["difference"][4] + spada["difference"][2], 890)
        self.assertGreater(pendual["notes"][0], pendual["style"][0])
        self.assertLess(pendual["notes"][4], pendual["style"][4])

    def test_no_sample_of_guest_results_or_operator_fields(self):
        for name in ("guest-trays", "spada-trays", "guest-ornament", "tri-trays", "tri-ornament",
                     "spada-mania", "tri-mania", "root-fail"):
            for piece in self.clips[name]["geometries"]:
                if piece["resource"] is None:
                    continue
                right = piece["resource"] == "reference-right"
                for start in range(0, len(piece["triangles"]), 3):
                    tri = [piece["vertices"][i] for i in piece["triangles"][start:start + 3]]
                    us = [round(v[3] * 1280, 2) for v in tri]
                    vs = [round(v[4] * 720, 2) for v in tri]
                    x1, x2, y1, y2 = min(us), max(us), min(vs), max(vs)
                    self.assertLessEqual(y2, 674, name)
                    if name.startswith("tri-"):
                        self.assertGreaterEqual(y1, 23, "fixed 2nd stage")
                        if right:
                            self.assertGreaterEqual(x1, 886, "use only the empty right tray")
                        if name in ("tri-trays", "tri-mania") and y1 < 215:
                            self.assertTrue(904 <= x1 and x2 <= 1231 and y1 >= 30 and y2 <= 214, "red fringe")
                        self.assertTrue(x1 >= 395 or x2 <= 33 or y1 >= 624, "active 20 tray")
                        self.assertTrue(y2 <= 637 or x2 <= 518 or x1 >= 762, "guest difficulty")
                    elif name.startswith("root-"):
                        self.assertFalse(x2 > 740 and x1 < 1250 and y2 > 154 and y1 < 232, "DEAD")
                        self.assertTrue(x2 < 1000 or x1 >= 1252 or y1 >= 435 and x2 <= 1002, "active 26 tray")
                        self.assertTrue(y1 >= 50 or x2 < 1200 or x1 >= 1252, "operator indicator")
                    elif right:
                        self.assertGreaterEqual(x1, 640)
                        self.assertTrue(y1 >= 50 or x1 >= 890, "2nd stage header")
                    else:
                        self.assertLessEqual(x2, 890)
                        self.assertTrue(x2 <= 707 or y1 >= 234 or y2 <= 80, "DEAD")
                        self.assertTrue(x2 <= 740 or y1 >= 439 or y2 <= 396, "SPADA target delta")
        for name in ("guest-trays", "spada-trays", "tri-trays"):
            self.assertEqual("bms", self.elements[name]["when"]["score.ruleset"])
        for name in ("spada-mania", "tri-mania"):
            self.assertEqual("mania", self.elements[name]["when"]["score.ruleset"])

    def test_badges_use_only_the_printed_style_and_the_independent_chart_level(self):
        style = self.clips["style"]["geometries"][0]
        self.assertEqual({46, 156}, {round(v[3] * 200) for v in style["vertices"]})
        self.assertLess(max(v[4] * 64 for v in style["vertices"]), 45)
        self.assertEqual("beatmap.difficulty", self.elements["diff"]["source"])
        self.assertEqual("beatmap.level", self.elements["level"]["source"])
        for side in ("x", "p2X"):
            right = self.elements["level"][side] + self.elements["level"]["width"]
            self.assertLess(right, self.elements["notes"][side])

    def test_rootage_keeps_the_brace_after_the_failed_word_fades(self):
        program = self.clips["root-fail"]
        self.assertTrue(program["loop"])
        self.assertEqual(85, program["loopStartFrame"])
        hold = program["frames"][-2]["nodes"]
        self.assertEqual(hold, program["frames"][8]["nodes"][:-1])
        self.assertEqual(len(program["geometries"]) - 1, len(hold))
        self.assertEqual([], program["frames"][-1]["nodes"])


class TestLightning(unittest.TestCase):
    def test_only_mutually_exclusive_backgrounds_share_texture_slots(self):
        def movie(*tokens):
            return {"geometries": [{"resource": t} for t in tokens]}

        shared = "ldj/1/result/33re_bg_shadow_outer"
        source = {"past": "old", "today": "current", "hud": "title", "shadow": shared, "unused": "other"}
        textures = {key: {"source": name} for key, name in source.items()}
        sizes = {name: {"width": 16, "height": 16} for name in source.values()}
        clips = {"m0_bg1_failed": movie("past", "hud", None), "m1_bg1_failed": movie("today", "shadow"),
                 "m1_stage": movie("hud"), "m30_portrait": movie("unused")}
        pair_backgrounds(clips, textures, sizes)
        self.assertEqual({"today", "hud", "shadow", "unused"}, set(textures))
        self.assertEqual({"source": "current", "frame32": {"source": "old"}}, textures["today"])
        self.assertEqual(movie("today", "hud", None), clips["m0_bg1_failed"])
        self.assertEqual(movie("today", "shadow"), clips["m1_bg1_failed"])
        self.assertEqual(movie("hud"), clips["m1_stage"])

    def test_gallery_outcomes_and_bank_ownership(self):
        self.assertEqual([], results.illustration_cases(0))
        originals = set()
        for gallery in range(1, 6):
            rules = results.illustration_cases(gallery)
            for condition, paths in rules:
                choice = condition["skin.choice"]
                bank = {"iidx32": 0, "iidx33": 1}[choice]
                self.assertTrue(paths)
                self.assertTrue(all(path.startswith(f"ldj/{bank}/result_get_") for path in paths))
                originals.update(paths)
                if "score.grade" in condition:
                    self.assertEqual("bms", condition["score.ruleset"])
                    self.assertTrue(condition["score.cleared"])
            for bank, version in ((1, "iidx33"), (0, "iidx32")):
                for passed, result in ((True, "clear"), (False, "failed")):
                    when = {"skin.choice": version, "score.cleared": passed}
                    default = [f"ldj/{bank}/result_get_{result}/result_bg"]
                    self.assertIn((when, default), rules)
                    for mode in ("bms", "mania"):
                        score = {**when, "score.ruleset": mode, "score.grade": "AAA"}
                        art = next(paths for test, paths in rules if test.items() <= score.items())
                        if mode == "bms" and passed:
                            self.assertTrue(all("result_get_aaa" in name for name in art))
                        else:
                            self.assertEqual(default, art)
        self.assertEqual(139, len(originals))


if __name__ == "__main__":
    unittest.main()
