"""Regression checks for the two private solo authoring recipes. No artwork required."""

from pathlib import Path
import json
import sys
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from omni_result_motion import LEVEL_SECTIONS, LEVEL_SHIFT, level_sections, pair_backgrounds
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

    def test_signed_target_counter_and_note_of_death_do_not_leak_to_other_layouts(self):
        shelf = self.elements["target-shelf"]
        amount = self.elements["target-amount"]
        digits = self.elements["gap"]
        sign = self.elements["sign"]
        self.assertEqual("target.value", amount["source"])
        self.assertEqual("target.distance", digits["source"])
        self.assertEqual("target.sign", sign["source"])
        self.assertEqual("target.difference", self.elements["difference"]["source"])
        self.assertEqual(4, digits["minimumDigits"])
        self.assertEqual(amount["digits"], digits["digits"])
        self.assertEqual("FF665CFF", digits["colour"])
        self.assertTrue(shelf["when"]["target.available"])
        self.assertEqual([results.SPADA, *results.PENDUAL], shelf["when"]["skin.choice"])
        for item in (digits, sign, amount):
            self.assertEqual({"skin.choice": [results.TRICORO, results.SPADA, *results.PENDUAL],
                              "score.ruleset": "bms"}, item["when"])
        for layout in self.page.document["arrangements"][:3]:
            self.assertIsNone(layout["bounds"]["difference"])
        for side in ("x", "p2X"):
            self.assertLessEqual(shelf[side], sign[side])
            self.assertLessEqual(sign[side] + sign["width"], digits[side])
            self.assertLessEqual(digits[side] + digits["width"], shelf[side] + shelf["width"])
        self.assertGreater(sign["x"], amount["x"] + amount["width"])
        self.assertLess(digits["p2X"] + digits["width"], amount["p2X"])
        self.assertEqual("score.dead-note", self.elements["dead-note"]["source"])
        for tag in ("dead", "gold"):
            for source in ("note", "measure"):
                name = tag + "-" + source
                self.assertEqual("score.dead-" + source, self.elements[name]["source"])
                self.assertEqual(4, self.elements[name]["minimumDigits"])
                self.assertTrue(self.elements[name]["when"]["score.has-death"])
                if tag == "gold":
                    self.assertEqual(results.PENDUAL, self.elements[name]["when"]["skin.choice"])
                else:
                    for i in (0, 2):
                        self.assertIsNone(self.page.document["arrangements"][i]["bounds"][name])
        for tag in ("dead-bg", "dead", "note", "measure"):
            self.assertNotIn(results.TRICORO, self.elements[tag]["when"]["skin.choice"])
            self.assertTrue(self.elements[tag]["when"]["score.has-death"])

    def test_plate_tabs_use_only_the_inactive_pair_of_captions(self):
        tabs, = [p for p in self.clips["plates"]["geometries"] if p["resource"]]
        self.assertEqual("reference-right", tabs["resource"])
        for x, y, _, u, v in tabs["vertices"]:
            self.assertIn(round(u * 1280), (902, 1101))
            self.assertIn(round(v * 720), (235, 254))
            self.assertIn(x, (179, 378, 902, 1101))
            self.assertIn(y, (235, 254))

    def test_two_synchronised_layers_preserve_clips_masks_and_the_terminal_frame(self):
        import brotli

        def packed(name, fps=60, camera=None):
            data = dict(width=1280, height=720, fps=fps, loop=True, trigger="gameplay.attach",
                        geometries=[{"resource": name}],
                        nodes=[dict(parent=-1, geometry=-1), dict(parent=0, geometry=0)],
                        states=[dict(mask=None), dict(mask=[0, 0, 1280, 302])],
                        frames=[dict(camera=camera, nodes=[[0, 0], [1, 1]]), dict(camera=None, nodes=[])])
            return brotli.compress(results.encode(data))

        backdrop = packed("background")
        movie = json.loads(brotli.decompress(results.overlay_clips(backdrop, packed("rays"))))
        self.assertEqual([{"resource": "background"}, {"resource": "rays"}], movie["geometries"])
        self.assertEqual([{"parent": -1, "geometry": -1}, {"parent": 2, "geometry": 1}], movie["nodes"][2:])
        self.assertEqual([[0, 0], [1, 1], [2, 2], [3, 3]], movie["frames"][0]["nodes"])
        self.assertEqual([0, 0, 1280, 302], movie["states"][3]["mask"])
        self.assertEqual([], movie["frames"][-1]["nodes"])
        for front in (packed("rays", fps=30), packed("rays", camera=[0, 0, 0, 1])):
            with self.assertRaises(ValueError):
                results.overlay_clips(backdrop, front)

    def test_spada_result_sweep_ends_before_the_settled_scorecard(self):
        sweep = self.clips["spada-fail"]
        self.assertEqual({"skin.choice": results.SPADA, "score.cleared": False}, self.elements["spada-fail"]["when"])
        self.assertFalse(self.elements["spada-fail"]["textures"])
        self.assertTrue(all(g["resource"] is None for g in sweep["geometries"]))
        self.assertEqual(60, sweep["fps"])
        self.assertGreater(len(sweep["frames"][22]["nodes"]), len(sweep["frames"][53]["nodes"]))
        self.assertTrue(sweep["frames"][53]["nodes"])
        self.assertTrue(all(not f["nodes"] for f in sweep["frames"][sweep["loopStartFrame"]:]))
        self.assertLess(sweep["loopStartFrame"], 85)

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
        self.assertLess(spada["dead-note"][1], self.elements["gold-note"]["y"])
        self.assertEqual(28, spada["dead-measure"][1] - spada["dead-note"][1])
        self.assertIsNone(spada["difference"])
        self.assertNotIn("difference", jp)
        self.assertNotIn("difference", six)
        self.assertGreater(pendual["notes"][0], pendual["style"][0])
        self.assertLess(pendual["notes"][4], pendual["style"][4])

    def test_no_sample_of_guest_results_or_operator_fields(self):
        for name in ("guest-trays", "guest-ornament", "tri-trays", "tri-ornament",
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
        self.assertEqual([results.SPADA, *results.PENDUAL, "iidx24"], self.elements["guest-trays"]["when"]["skin.choice"])
        for name in ("guest-trays", "tri-trays"):
            self.assertEqual("bms", self.elements[name]["when"]["score.ruleset"])
        for name in ("spada-mania", "tri-mania"):
            self.assertEqual("mania", self.elements[name]["when"]["score.ruleset"])

    def test_badges_use_only_the_printed_style_and_the_independent_chart_level(self):
        self.assertEqual([46 / 200, 1 / 64, 110 / 200, 43 / 64], self.elements["style"]["crop"])
        self.assertEqual([0, 0, 1, 11 / 21], self.elements["notes-label"]["crop"])
        self.assertEqual("beatmap.difficulty", self.elements["diff"]["source"])
        self.assertEqual("beatmap.level", self.elements["level"]["source"])
        for side in ("x", "p2X"):
            right = self.elements["level"][side] + self.elements["level"]["width"]
            self.assertLess(right, self.elements["notes"][side])

    def test_death_labels_exclude_both_original_number_columns(self):
        for right in (0, 1):
            token = "reference-left" if right else "reference-right"
            for era, row, edge in ((21, 134, 549), (22, 164, 536)):
                key = f"point-{era}-{right}"
                element = self.elements[key]
                self.assertEqual(bool(right), element["when"]["skin.p2"])
                self.assertTrue(element["when"]["score.has-death"])
                mesh, = self.clips[key]["geometries"]
                self.assertEqual(token, mesh["resource"])
                for offset in range(0, len(mesh["vertices"]), 4):
                    rect = mesh["vertices"][offset:offset + 4]
                    x = [round(1280 * (1 - p[3] if right else p[3])) for p in rect]
                    y = [round(p[4] * 720) for p in rect]
                    self.assertTrue(max(y) <= row or max(x) <= 466 or min(x) >= edge)
            for index in (0, 1):
                element = self.elements[f"point-24-{right}-{index}"]
                self.assertEqual(token, element["resource"])
                self.assertEqual(bool(right), element["when"]["skin.p2"])
                x, y, w, h = element["crop"]
                self.assertTrue(round((y + h) * 720) <= 184 or round(1280 * (1 - x if right else x + w)) <= 470)

    def test_blade_grade_reuses_only_the_required_letters(self):
        blades = [e for e in self.page.elements if e["id"].startswith("blade-")]
        for grade in results.GRADES:
            def applies(element):
                value = element["when"]["score.grade"]
                return grade in value if isinstance(value, list) else grade == value
            visible = [e["resource"][-1] for e in blades if applies(e)]
            self.assertEqual(grade.lower(), "".join(visible))

    def test_overlay_repeats_each_short_loop_but_never_its_intro(self):
        import brotli

        def packed(states, start):
            return brotli.compress(results.encode(dict(trigger="gameplay.attach", width=1280, height=720,
                fps=60, loop=True, loopStartFrame=start, geometries=[{"resource": "tile"}],
                nodes=[dict(parent=-1, geometry=0)], states=[{} for _ in states],
                frames=[dict(nodes=[[0, i]]) for i in states] + [dict(nodes=[])])))

        base = packed(range(6), 2)
        short = packed(range(3), 1)
        merged = json.loads(brotli.decompress(results.overlay_clips(base, short)))
        self.assertEqual(2, merged["loopStartFrame"])
        self.assertEqual([6, 7, 8, 7, 8, 7], [row["nodes"][1][1] for row in merged["frames"][:-1]])
        self.assertFalse(merged["frames"][-1]["nodes"])
        with self.assertRaises(ValueError):
            results.overlay_clips(base, packed(range(4), 1))

    def test_rootage_keeps_the_brace_after_the_failed_word_fades(self):
        program = self.clips["root-fail"]
        self.assertTrue(program["loop"])
        self.assertEqual(85, program["loopStartFrame"])
        hold = program["frames"][-2]["nodes"]
        self.assertEqual(hold, program["frames"][8]["nodes"][:-1])
        self.assertEqual(len(program["geometries"]) - 1, len(hold))
        self.assertEqual([], program["frames"][-1]["nodes"])


class TestLightning(unittest.TestCase):
    def test_white_ranks_do_not_recolour_score_or_pacemaker_digits(self):
        page = FixturePage()
        results.lightning_score(page)
        resources = {r["id"]: r for r in page.resources}
        for field in ("best", "score"):
            rank = resources[field + "-rank"]
            grades = {v["when"][field + ".grade"]: page.origins[v["paths"][0]] for v in rank["variants"]}
            for grade in results.GRADES:
                self.assertEqual(results.RESULT + "level_s_" + grade.lower(), grades[grade])
        self.assertEqual(results.RESULT + "score0_color", page.origins[resources["b0"]["path"]])

        fields = {item["id"]: item for item in page.elements}
        self.assertEqual(36, fields["score-value"]["advance"])
        self.assertEqual(36, fields["target-value"]["advance"])
        self.assertEqual([368, 687, 1718], [fields["target-value"][k] for k in ("x", "y", "p2X")])
        self.assertEqual("target.distance", fields["difference"]["source"])
        self.assertEqual(16, fields["difference"]["advance"])
        self.assertEqual(4, fields["difference"]["minimumDigits"])
        for token in fields["difference"]["digits"] + [fields["sign"]["resource"]]:
            resource = resources[token]
            alternative, = resource["variants"]
            self.assertEqual({"target.sign": "+"}, alternative["when"])
            self.assertIn("_w", page.origins[alternative["paths"][0]])
            self.assertNotIn("_w", page.origins[resource["path"]])
        self.assertEqual("FF100FFF", fields["gauge"]["aboveThresholdColour"])

    def test_lightning_note_bar_and_unavailable_measure(self):
        page = FixturePage()
        with patch.object(page, "original", side_effect=lambda n: n):
            results.lightning_counts(page)
        items = {e["id"]: e for e in page.elements}
        self.assertEqual("00B4FFFF", items["pie"]["colours"]["hit.perfect"])
        for metric in ("fast", "slow"):
            self.assertEqual(17, items[metric]["advance"])
            self.assertEqual(0.5, items["bar-" + metric]["fullAtNoteRatio"])
        self.assertEqual("score.dead-measure", items["measure"]["source"])
        self.assertEqual(items["note"]["digits"], items["measure"]["digits"])
        self.assertEqual({"score.has-death": True, "score.has-dead-measure": False}, items["no-measure"]["when"])

    def test_named_loops_require_their_own_in_and_loop_labels_in_playback_order(self):
        from types import SimpleNamespace
        from export_customization_animations import root_loop_control

        def branch(name):
            tag = type("AP2DoActionTag", (), {})()
            tag.bytecode = SimpleNamespace(as_dict=lambda: {"actions": [
                {"action": "PUSH", "objects": [repr(name + "_loop"), "THIS", "2", "(name: aeplib)"]},
                {"action": "GET_VARIABLE"},
                {"action": "PUSH", "objects": ["(name: deepGotoAndPlay)"]},
                {"action": "CALL_METHOD"}, {"action": "END"}]})
            return tag

        movie = SimpleNamespace(labels={"c_in": 0, "c_loop": 1, "b_in": 3, "b_loop": 4},
                                tags=[branch("c"), branch("b")],
                                frames=[SimpleNamespace(start_tag_offset=n // 3, num_tags=int(n % 3 == 2))
                                        for n in range(6)])
        sections = ("c", "b")
        controls, tags = root_loop_control(movie, sections=sections)
        self.assertEqual({id(tag) for tag in movie.tags}, tags)
        self.assertEqual([(0, 1, 2), (3, 4, 5)], [
            (row["startFrame"], row["loopStartFrame"], row["sourceFrame"]) for row in controls])
        for order in (("b", "c"), ("c", "b", "a"), ("c",), ("c", "c")):
            with self.subTest(order=order), self.assertRaises(ValueError):
                root_loop_control(movie, sections=order)
        with self.assertRaises(ValueError):
            root_loop_control(movie, sections=sections, playback_loop=True)
        for labels in ({"b_in": 2}, {"c_loop": 3}, {"b_loop": 6}):
            with self.subTest(labels=labels), patch.dict(movie.labels, labels), self.assertRaises(ValueError):
                root_loop_control(movie, sections=sections)

    def test_grade_sections_validate_the_right_side_and_clamp_each_loop(self):
        def sequence(offset):
            states = [{"matrix": [1, 0, 0, 0, 1, 0, 0, 0, 1, offset, 0, 0]}]
            cuts, geometries, nodes, frames = [], [], [], []
            for i, code in enumerate(LEVEL_SECTIONS):
                cuts.append(dict(section=code, startFrame=3 * i, loopStartFrame=3 * i + 1, sourceFrame=3 * i + 1))
                geometries.append(dict(resource="level_b_" + code[0]))
                nodes.append(dict(parent=-1, geometry=i))
                frames.extend([dict(nodes=[[i, 0]])] * 2 + [dict(nodes=[])])
            return dict(width=1920, height=1080, fps=60, states=states, geometries=geometries, nodes=nodes, frames=frames), cuts

        left = sequence(0)
        sections = list(level_sections(left, sequence(LEVEL_SHIFT)))
        self.assertEqual(list(LEVEL_SECTIONS), [name for name, _ in sections])
        for key, clip in sections:
            self.assertEqual(1920 - LEVEL_SHIFT, clip["width"])
            self.assertEqual(1, clip["loopStartFrame"])
            self.assertEqual(3, len(clip["frames"]))
            self.assertFalse(clip["frames"][-1]["nodes"])
            self.assertTrue(all(g["resource"] == "level_b_" + key[0] for g in clip["geometries"]))
        with self.assertRaises(ValueError):
            list(level_sections(left, sequence(LEVEL_SHIFT - 1)))
        right = sequence(LEVEL_SHIFT)
        right[1][-1]["sourceFrame"] -= 1
        with self.assertRaises(ValueError):
            list(level_sections(left, right))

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
