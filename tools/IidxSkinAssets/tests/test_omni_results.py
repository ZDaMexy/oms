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
        with patch.object(panel, "guest_textures", return_value=("reference-left", "reference-right", "mode", True)):
            results.standard(page, object())
        page.finish()
        cls.page = page
        cls.elements = {item["id"]: item for item in page.elements}
        cls.clips = {item["id"]: json.loads(brotli.decompress(page.files[item["path"]]))
                     for item in page.elements if item["type"] == "animation"}

    def test_source_budget_counts_actual_paths_once_even_when_named_by_bank(self):
        page = FixturePage()
        sp, dp = "results/reference-present-22.jpg", "results/reference-double-22.jpg"
        page.files.update({sp: b"abc", dp: b"defg"})
        page.origins.update({sp: "reference22/sp", dp: "reference22/dp"})
        page.resources.append(dict(id="mode", path=sp, variants=[
            dict(when={"score.double": True}, paths=[dp]), dict(when={"score.double": False}, paths=[sp])]))
        self.assertEqual(7, page.finish()["variantBytes"])

    def test_page_reserves_each_recording_peak_even_for_different_frame_choices(self):
        page = FixturePage()
        square = panel.Surface(8, 8)
        square.rect("FFFFFFFF", 0, 0, 8, 8)

        def include_parent(clip):
            clip["nodes"].append({"parent": -1, "geometry": -1, "blend": "normal"})
            clip["frames"][0]["nodes"].append([len(clip["nodes"]) - 1, 0])

        for i in range(16):
            panel.publish(page, f"clip-{i}", 8, 8, square.meshes() * 32, [], animate=include_parent,
                          when=("skin.choice", results.SPADA if i % 2 else results.TRICORO))
        page.finish()
        panel.publish(page, "extra", 8, 8, square.meshes(), [])
        with self.assertRaisesRegex(ValueError, "513 pieces"):
            page.finish()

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

    def test_target_labels_use_the_outer_edge_and_death_counts_have_their_own_alphabet(self):
        for key in ("target", "graph-mode"):
            label = self.elements[key]
            self.assertEqual("left", label.get("align", "left"))
            self.assertEqual("right", label["p2Align"])
            self.assertEqual(1240, label["p2X"] + label["width"])
        for layout in self.page.document["arrangements"][1:3]:
            x, _, width, _, other = layout["bounds"]["target"]
            self.assertEqual(41, x)
            self.assertEqual(1240, other + width)
        resources = {r["id"]: r for r in self.page.resources}
        for key in ("dead-note", "dead-measure", "gold-note", "gold-measure"):
            digits = self.elements[key]["digits"]
            self.assertNotEqual(self.elements["score-score"]["digits"], digits)
            for i, token in enumerate(digits):
                self.assertEqual(f"21/graph/gr_sco_{i:02}", self.page.origins[resources[token]["path"]])
        entrances = {entry["id"] for entry in self.page.document["entrances"]}
        self.assertEqual(4, len(entrances))
        self.assertEqual(entrances, {e["entrance"] for e in self.elements.values() if "entrance" in e})

    def test_plate_tabs_use_only_the_inactive_pair_of_captions(self):
        tabs, left, right = [p for p in self.clips["plates"]["geometries"] if p["resource"]]
        self.assertEqual("reference-left", left["resource"])
        self.assertEqual("reference-right", right["resource"])
        self.assertEqual(["reference-root"], self.elements["root-fail"]["textures"])
        for side, cell in [("l", left), ("r", right)]:
            for name in ("s0", "s3", "j6", "j7"):
                self.assertNotIn(side + "-" + name, self.elements)
            self.assertEqual(16, len(cell["vertices"]))
            for x, y, _, u, v in cell["vertices"]:
                self.assertEqual((x, y), (round(u * 1280), round(v * 720)))
                self.assertIn(y, (258, 291, 363, 396, 618, 645, 646, 673))
                self.assertLessEqual(x if side == "l" else 1280 - x, 175)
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
        for i in range(5):
            self.assertIsNone(tri[f"j-{i}"])
        self.assertIsNone(tri["j-5"])
        self.assertLess(tri["score-score"][1], tri["best-score"][1])
        self.assertEqual(16, spada["history"][1])
        self.assertLess(spada["dead-note"][1], self.elements["gold-note"]["y"])
        self.assertEqual(28, spada["dead-measure"][1] - spada["dead-note"][1])
        self.assertIsNone(spada["difference"])
        self.assertNotIn("difference", jp)
        self.assertNotIn("difference", six)
        self.assertIsNone(pendual["style"])
        self.assertEqual([266, 198, 48, 13, 907], pendual["notes"])

    def test_tricoro_replaces_only_the_normal_gauge_underlay(self):
        field = self.elements["field20"]
        self.assertEqual({"skin.choice": results.TRICORO, "score.gauge-threshold": "80%"}, field["when"])
        self.assertEqual([60, 73, 305, 134, 915], [field[k] for k in ("x", "y", "width", "height", "p2X")])
        self.assertLess(list(self.elements).index("field20"), list(self.elements).index("history"))
        for arrangement in self.page.document["arrangements"]:
            positions = arrangement["bounds"]
            if arrangement["when"]["skin.choice"] == results.TRICORO:
                self.assertIsNone(positions["bottom-0"])
                self.assertEqual(field["y"], positions["border-0"][1])
                self.assertEqual(field["x"], positions["history"][0])
                for name in ("bottom-1", "bottom-2", "hard"):
                    self.assertIsNotNone(positions[name])
            elif "bottom-0" in positions:
                self.assertIsNotNone(positions["bottom-0"])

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
                        if name in ("tri-trays", "tri-mania") and right:
                            if y1 == 0:
                                self.assertEqual((0, 1280, 22), (x1, x2, y2))
                                continue
                            if y1 == 637:
                                self.assertEqual(668, y2)
                                self.assertTrue(518 <= x1 < x2 <= 548 or 700 <= x1 < x2 <= 722 or 749 <= x1 < x2 <= 762)
                                continue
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
        for name in ("info", "badge-0", "badge-1"):
            clip = self.clips[name]
            word, = (mesh for mesh in clip["geometries"] if mesh["resource"] == "nt")
            self.assertEqual({0, 1}, {v[3] for v in word["vertices"]})
            self.assertAlmostEqual(11 / 21, max(v[4] for v in word["vertices"]))
            # The two earlier layouts use a lime label. The rounded one stays white.
            state, = (s for n, s in clip["frames"][0]["nodes"]
                      if clip["geometries"][clip["nodes"][n]["geometry"]] is word)
            rgba = clip["states"][state]["multiply"]
            self.assertEqual(name == "info", rgba == [1, 1, 1, 1])
        self.assertEqual("beatmap.difficulty", self.elements["diff"]["source"])
        self.assertEqual("beatmap.level", self.elements["level"]["source"])
        for side in ("x", "p2X"):
            right = self.elements["level"][side] + self.elements["level"]["width"]
            self.assertLess(right, self.elements["notes"][side])

    def test_death_labels_exclude_both_original_number_columns(self):
        for right in (0, 1):
            token = "reference-left" if right else "reference-right"
            key = f"point-22-{right}"
            element = self.elements[key]
            self.assertEqual(bool(right), element["when"]["skin.p2"])
            self.assertTrue(element["when"]["score.has-death"])
            mesh, = self.clips[key]["geometries"]
            self.assertEqual(token, mesh["resource"])
            for offset in range(0, len(mesh["vertices"]), 4):
                rect = mesh["vertices"][offset:offset + 4]
                x = [round(1280 * (1 - p[3] if right else p[3])) for p in rect]
                y = [round(p[4] * 720) for p in rect]
                self.assertTrue(max(y) <= 164 or max(x) <= 466 or min(x) >= 536)
            for era, row, edge in ((21, 134, 466), (24, 184, 470)):
                for index in (0, 1):
                    element = self.elements[f"point-{era}-{right}-{index}"]
                    self.assertEqual(token, element["resource"])
                    self.assertEqual(bool(right), element["when"]["skin.p2"])
                    x, y, w, h = element["crop"]
                    self.assertTrue(round((y + h) * 720) <= row or round(1280 * (1 - x if right else x + w)) <= edge)

    def test_blade_grade_reuses_only_the_required_letters(self):
        blades = [e for e in self.page.elements if e["id"].startswith("blade-")]
        resources = {r["id"]: r for r in self.page.resources}
        for grade in results.GRADES:
            visible = []
            for element in blades:
                if grade not in element["when"]["score.grade"]:
                    continue
                sprite = resources[element["resource"]]
                face = next((v["paths"][0] for v in sprite["variants"] if v["when"]["score.grade"] == grade), sprite["path"])
                visible.append(self.page.origins[face][-1])
            if self.elements["spada-f"]["when"]["score.grade"] == grade:
                visible.append("f")
            self.assertEqual(grade.lower(), "".join(visible))

    def test_spada_f_excludes_both_the_threshold_and_the_depleted_trace(self):
        f = self.elements["spada-f"]
        self.assertEqual({"skin.choice": results.SPADA, "score.ruleset": "bms", "score.grade": "F"}, f["when"])
        self.assertEqual(857, f["p2X"] - f["x"])
        blade, = self.clips["spada-f"]["geometries"]
        self.assertEqual("reference-right", blade["resource"])
        for x, y, _, u, v in blade["vertices"]:
            self.assertEqual((x + f["x"], y + f["y"]), (round(u * 1280), round(v * 720)))
        for i in range(0, len(blade["triangles"]), 3):
            tri = [blade["vertices"][j] for j in blade["triangles"][i:i + 3]]
            xs = [x + f["x"] for x, *_ in tri]
            ys = [y + f["y"] for _, y, *_ in tri]
            if min(ys) <= 52 <= max(ys):
                self.assertTrue(min(xs) >= 66 and max(xs) <= 94)
            if max(ys) >= 146:
                self.assertGreaterEqual(min(xs), 59)
                self.assertLessEqual(max(x + y for x, y, *_ in tri) + f["x"] + f["y"], 221)

    def test_matrix_f_matches_the_same_six_by_eight_cells_in_both_graph_layouts(self):
        cells = {}
        for mesh in self.clips["dj-f"]["geometries"]:
            if mesh["colour"][1] != 1:
                continue
            for index in range(0, len(mesh["vertices"]), 4):
                left, top, *_ = mesh["vertices"][index]
                right, bottom, *_ = mesh["vertices"][index + 3]
                self.assertEqual((10, 7), (right - left, bottom - top))
                cells.setdefault(top, []).append(left)
        self.assertEqual({8 + 9 * row: [9 + 12 * col for col in range(n)]
                          for row, n in enumerate((6, 2, 2, 5, 2, 2, 2, 2))}, cells)
        tri, jp, *_ = self.page.document["arrangements"]
        self.assertIsNone(jp["bounds"]["dj-f"])
        x, y, *_ = tri["bounds"]["dj-f"]
        self.assertEqual((72, 124), (x + min(cells[8]), y + min(cells)))
        self.assertEqual((86, 91), (self.elements["dj-f"]["x"] + min(cells[8]), self.elements["dj-f"]["y"] + min(cells)))

    def test_guest_grade_uses_the_correct_row_only_when_the_current_bms_grade_is_f(self):
        variants = {"f263": results.SPADA, "f296": [*results.PENDUAL, "iidx24"]}
        for ident, expected in variants.items():
            glyph = self.elements[ident]
            self.assertEqual({"score.grade": "F", "skin.choice": expected, "score.ruleset": "bms"}, glyph["when"])
            self.assertEqual("reference-right", glyph["resource"])
            self.assertEqual([321, int(ident[1:]), 24, 25], [round(v * w) for v, w in zip(glyph["crop"], [1280, 720, 1280, 720])])
            self.assertEqual((321, 1041, int(ident[1:])), (glyph["x"], glyph["p2X"], glyph["y"]))
            row = self.elements["score-letter"]
            self.assertLess(abs(glyph["x"] + glyph["width"] / 2 - row["x"] - row["width"] / 2), 2)
        self.assertEqual("score.grade", self.elements["score-letter"]["source"])

    def test_hazard_text_gets_a_blank_lamp_in_both_columns(self):
        resources = {r["id"]: r for r in self.page.resources}
        for field in ("best", "score"):
            lamp = resources[self.elements[field + "-lamp"]["resource"]]
            wanted = {field + ".clear-type": "HAZARD CLEAR"}
            plate, = (v for v in lamp["variants"] if v["when"] == wanted)
            self.assertEqual("24/0/common/sys_kuro", self.page.origins[plate["paths"][0]])
            self.assertEqual("24/0/common/bingo_w_noplay", self.page.origins[lamp["path"]])
            self.assertEqual(wanted, self.elements[field + "-hazard"]["when"])
            self.assertNotIn(field + "-hazard-bg", self.elements)
            self.assertNotIn(field + "-hazard-bg", self.page.document["arrangements"][0]["bounds"])

    def test_pendual_level_free_beginner_uses_only_the_observed_badge(self):
        token = self.elements["diff"]["images"]["beginner"]
        label, = (res for res in self.page.resources if res["id"] == token)
        custom, = label["variants"]
        self.assertEqual({"skin.choice": results.PENDUAL[2:4]}, custom["when"])
        self.assertEqual("22/gmframe8/playm_beginner", self.page.origins[custom["paths"][0]])
        self.assertEqual("26/gmframe03/playm_beginner", self.page.origins[label["path"]])
        self.assertEqual({"HARD": "FF201AFF", "EX-HARD": "FFF520FF"}, self.elements["history"]["gaugeColours"])
        easy = self.elements["easy"]
        self.assertEqual({"skin.choice": ["source22-gmframe8", "source22-gmframe9"],
                          "beatmap.version": "Beginner", "score.ruleset": "bms"}, easy["when"])
        self.assertEqual("reference-right", easy["resource"])
        self.assertEqual([169, 194, 25, 21], [round(v * w) for v, w in zip(easy["crop"], [1280, 720, 1280, 720])])
        self.assertEqual("beatmap.level", self.elements["level"]["source"])
        bounds = self.page.document["arrangements"][2]["bounds"]["level"]
        for left, x in ((easy["x"], bounds[0]), (easy["p2X"], bounds[4])):
            self.assertTrue(left <= x and x + bounds[2] <= left + easy["width"])

    def test_standard_level_uses_one_live_counter_per_difficulty(self):
        counters = [e for e in self.elements.values() if e.get("source") == "beatmap.level"]
        for name, colour in (("Beginner", "B8F04BFF"), ("Normal", results.CYAN), ("Hyper", "FFDC5CFF"),
                             ("Another", "FF5C5CFF"), ("Insane", results.CYAN)):
            counter, = (e for e in counters if name in e["when"]["beatmap.difficulty"])
            self.assertEqual(colour, counter["colour"])
            for layout in self.page.document["arrangements"]:
                self.assertEqual(layout["bounds"]["level"], layout["bounds"][counter["id"]])

    def test_tricoro_uses_live_white_judgements_and_empty_red_best_fields(self):
        for i, name in enumerate(("hit.perfect", "hit.great", "hit.good", "hit.meh", "score.poor")):
            column = self.elements[f"tri-j{i}"]
            self.assertEqual(name, column["source"])
            self.assertEqual({"skin.choice": results.TRICORO, "score.ruleset": "bms"}, column["when"])
            self.assertNotIn("colour", column)
            self.assertEqual(self.elements["notes"]["digits"], column["digits"])
            self.assertEqual(4, column["minimumDigits"])
            self.assertEqual((63 + i * 62.5, 527, 54, 14), tuple(column[k] for k in ("x", "y", "width", "height")))
            self.assertEqual(column["x"] + 853, column["p2X"])
        for i, condition in enumerate(("best.exists", "best.has-miss-count")):
            line = self.elements[f"tri-dash{i}"]
            self.assertEqual({"skin.choice": results.TRICORO, condition: False}, line["when"])
            self.assertEqual("FF635FFF", line["colour"])
            self.assertEqual(line["x"] + 853, line["p2X"])
            for index in (0, 3):
                self.assertIsNone(self.page.document["arrangements"][index]["bounds"][f"best-dash-{i + 2}"])

    def test_tricoro_totals_remain_empty_on_both_sides(self):
        ids = list(self.elements)
        self.assertLess(ids.index("tri-ornament"), ids.index("first"))
        for i, x in enumerate((97, 255)):
            bar = self.elements[f"total-{i}"]
            self.assertEqual({"skin.choice": results.TRICORO}, bar["when"])
            self.assertEqual([x, x + 853, 582, 74, 2], [bar[k] for k in ("x", "p2X", "y", "width", "height")])
        for name in ("tri-trays", "tri-mania"):
            _, label = self.clips[name]["geometries"]
            self.assertEqual("reference-right", label["resource"])
            self.assertEqual({518, 548, 700, 722, 749, 762}, {v[0] for v in label["vertices"]})
            self.assertEqual({637, 668}, {v[1] for v in label["vertices"]})

    def test_tricoro_first_stage_and_grade_never_supply_the_chart_level_or_lamp(self):
        for i in (0, 3):
            self.assertIsNone(self.page.document["arrangements"][i]["bounds"]["first"])
        for key in ("tri-trays", "tri-mania"):
            tray = self.clips[key]["geometries"][0]
            self.assertEqual({0, 22}, {v[1] for v in tray["vertices"] if v[1] < 23})
        for name, guard, rect in (("normal20", {"beatmap.difficulty": "Normal"}, [520, 637, 193, 27]),
                                  ("f20", {"score.grade": "F"}, [227, 247, 40, 33])):
            field = self.elements[name]
            self.assertEqual({"skin.choice": results.TRICORO, "score.ruleset": "bms", **guard}, field["when"])
            self.assertEqual("reference-right", field["resource"])
            self.assertEqual(rect, [round(v * w) for v, w in zip(field["crop"], (1280, 720, 1280, 720))])
            self.assertEqual(rect, [field[k] for k in ("x", "y", "width", "height")])
        self.assertEqual(1080, self.elements["f20"]["p2X"])
        self.assertEqual(713, self.page.document["arrangements"][0]["bounds"]["level"][0])

    def test_sinobuz_chart_strip_preserves_a_thin_white_rim_and_live_round_digits(self):
        strip = self.elements["info"]
        self.assertEqual([44, 976, 196, 262, 20], [strip[k] for k in ("x", "p2X", "y", "width", "height")])
        edge, body, _ = self.clips["info"]["geometries"]
        self.assertEqual(1, edge["colour"][3])
        self.assertLess(body["colour"][3], 1)
        self.assertEqual([4, 258], sorted({v[0] for v in edge["vertices"] if not v[1]}))
        for token in ("notes", "level"):
            self.assertEqual(self.elements["dead-note"]["digits"], self.elements[token]["digits"])
        for arrangement in self.page.document["arrangements"][:3]:
            self.assertIsNone(arrangement["bounds"]["info"])

    def test_readout_frames_change_side_without_mirroring_text(self):
        spada = self.page.document["arrangements"][1]["bounds"]
        for side in (0, 1):
            ident = f"badge-{side}"
            box = self.elements[ident]
            self.assertEqual(bool(side), box["when"]["skin.p2"])
            self.assertEqual("bms", box["when"]["score.ruleset"])
            self.assertEqual([results.SPADA, *results.PENDUAL], box["when"]["skin.choice"])
            self.assertEqual(box["y"] - 33, spada[ident][1])
            self.assertEqual(["tier", "nt", "mode"], box["textures"])
            badge, = (m for m in self.clips[ident]["geometries"] if m["resource"] == "mode")
            for x, y, _, u, v in badge["vertices"]:
                self.assertEqual((44 + x - 304 * side, 194 + y), (round(1280 * u), round(720 * v)))
                self.assertLessEqual(1280 * u, 73)
                self.assertLessEqual(720 * v, 215)
            # Level and note count look up the current chart. All the ink
            # for the coloured outline samples the same blank patch.
            for g in self.clips[ident]["geometries"]:
                if g["resource"] == "tier":
                    self.assertNotIn("colour", g)
                    self.assertTrue(all(v[3:] == [.66, .5] for v in g["vertices"]))
        self.assertIsNone(spada["style"])
        self.assertEqual([266, 165, 48, 13, 907], spada["notes"])

    def test_original_nine_references_still_use_the_live_style_sprite(self):
        page = FixturePage()
        with patch.object(panel, "guest_textures", return_value=("reference-left", "reference-right", None, False)):
            results.standard(page, object())
        for arrangement in page.document["arrangements"][1:3]:
            fields = arrangement["bounds"]
            self.assertLess(fields["style"][0], fields["notes"][0])
            self.assertGreater(fields["style"][4], fields["notes"][4])
        self.assertFalse(any("mode" in item.get("textures", []) for item in page.elements))
        page.finish()
        self.assertNotIn("style-bg", self.elements)
        indexed = {e["id"]: e for e in page.elements}
        backing = indexed["style-bg"]
        self.assertEqual("bms", backing["when"]["score.ruleset"])
        self.assertEqual([results.SPADA, *results.PENDUAL], backing["when"]["skin.choice"])
        self.assertEqual([45, 195, 27, 19, 1207], [backing[k] for k in ("x", "y", "width", "height", "p2X")])
        self.assertEqual([45, 162, 27, 19, 1207], page.document["arrangements"][1]["bounds"]["style-bg"])
        self.assertLess(page.elements.index(backing), page.elements.index(indexed["badge-0"]))
        for i in (0, 3):
            self.assertEqual([565, 1, 150, 21], page.document["arrangements"][i]["bounds"]["first"])
        import brotli
        # The full page uses all 512 pieces including the recovered motion.
        # Keep the legacy badges within the same two frame budgets.
        for key in ("badge-0", "badge-1"):
            badge = json.loads(brotli.decompress(page.files[indexed[key]["path"]]))
            self.assertEqual(len(self.clips[key]["frames"][0]["nodes"]), len(badge["frames"][0]["nodes"]))
        for key in ("tri-trays", "tri-mania"):
            clip = json.loads(brotli.decompress(page.files["results/" + key + ".json.br"]))
            self.assertGreaterEqual(min(v[1] for v in clip["geometries"][0]["vertices"]), 23)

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
        self.assertEqual({"HARD": "FF100FFF", "EX-HARD": "FFF520FF"}, fields["gauge"]["gaugeColours"])
        self.assertEqual(set(results.LAMP_MOVIES),
                         {v["when"]["score.clear-type"] for v in resources["score-lamp"]["variants"]})
        self.assertEqual(set(results.LAMPS),
                         {v["when"]["best.clear-type"] for v in resources["best-lamp"]["variants"]})
        self.assertEqual([49, 72, 498, 248, 1373], [fields["gauge"][k] for k in ("x", "y", "width", "height", "p2X")])
        self.assertEqual("E6B16FFF", fields["target-dash"]["colour"])
        self.assertEqual({"target.available": False}, fields["target-dash"]["when"])
        self.assertEqual(fields["target-dash"]["when"], fields["no-delta"]["when"])
        self.assertNotIn("colour", fields["score-miss-none"])

    def test_only_backing_fills_the_margins_behind_the_live_result_board(self):
        page = FixturePage()
        with patch.object(page, "original", side_effect=lambda name: name), patch.object(page, "movie") as movie:
            results.lightning_art(page, 0)
        backdrops = [call for call in movie.call_args_list if call.args[0].startswith("bg1_")]
        self.assertEqual(4, len(backdrops))
        for call in backdrops:
            self.assertFalse(call.kwargs.get("cover", False))
        fields = {item["id"]: item for item in page.elements}
        self.assertEqual(["back", "art", "back-clear", "back-early", "back-failed", "vignette", "margin-shade"],
                         [e["id"] for e in page.elements[:7]])
        self.assertEqual("art", fields["award"]["resource"])
        self.assertNotIn("colour", fields["award"])
        self.assertEqual({"skin.choice": "iidx33", "score.ruleset": "bms", "score.cleared": True,
                          "score.grade": ["AAA", "AA", "A"]}, fields["award"]["when"])
        self.assertEqual(["iidx31", "iidx32"], fields["back-early"]["when"]["skin.choice"])
        self.assertNotIn("iidx33", fields["art"]["when"]["skin.choice"])
        shade = fields["margin-shade"]
        self.assertEqual({"skin.choice": ["iidx32", "iidx33"]}, shade["when"])
        self.assertEqual(("box", 1920, 1080, 0.84), (shade["type"], shade["width"], shade["height"], shade["opacity"]))
        gallery = FixturePage()
        with patch.object(gallery, "original", side_effect=lambda name: name):
            results.lightning_art(gallery, 1)
        self.assertNotIn("margin-shade", [element["id"] for element in gallery.elements])

    def test_graph_level_survives_a_failed_attempt_without_awarding_a_clear_illustration(self):
        page = FixturePage()
        page.frames = ["iidx32", "iidx33"]
        with patch.object(page, "movie") as movie:
            results.lightning_score(page)
        levels = {c.kwargs["when"]["score.grade"]: c for c in movie.call_args_list if c.args[0].startswith("level_")}
        self.assertEqual({"C", "B", "A", "AA", "AAA"}, set(levels))
        for grade, call in levels.items():
            self.assertEqual({"skin.choice": "iidx33", "score.ruleset": "bms", "score.has-clear": True,
                              "score.grade": grade}, call.kwargs["when"])
            self.assertEqual(LEVEL_SHIFT, call.kwargs["other"])
        for condition, _ in results.illustration_cases(0):
            self.assertTrue(condition["score.cleared"])

    def test_guest_song_title_and_artist_draw_on_separate_lines_only_on_33(self):
        page = FixturePage()
        page.frames = [f"iidx{i}" for i in range(27, 34)] + ["bpl-" + t for t in results.TEAMS]
        with patch.object(page, "original", side_effect=lambda n: n):
            results.lightning(page, 0)
        for choice in page.frames:
            with self.subTest(choice=choice):
                visible = [e for e in page.elements if e.get("source") in ("beatmap.title", "beatmap.artist")
                           and choice in e["when"]["skin.choice"]]
                if choice != "iidx33":
                    self.assertEqual(["title", "artist"], [e["id"] for e in visible])
                    continue
                *edge, title, artist = visible
                self.assertEqual(4, len(edge))
                self.assertTrue(all(e["source"] == title["source"] == "beatmap.title" and e["colour"] == "090B0EFF" for e in edge))
                self.assertEqual(("BBBBBBFF", "beatmap.artist"), (title["colour"], artist["source"]))
                self.assertTrue(all(e["x"] + e["width"] / 2 == 960 and e["entrance"] == "title" for e in (title, artist)))
                self.assertLess(title["y"] + title["fontSize"], artist["y"])

    def test_guest_brightness_is_applied_once_at_the_end_of_33_only(self):
        for gallery in (0, 1, 5):
            with self.subTest(gallery=gallery):
                page = FixturePage()
                page.frames = [f"iidx{i}" for i in range(27, 34)] + ["bpl-" + t for t in results.TEAMS]
                with patch.object(page, "original", side_effect=lambda n: n):
                    results.lightning(page, gallery)
                shade, = (e for e in page.elements if e["id"] == "shade-33")
                self.assertIs(shade, page.elements[-1])
                self.assertEqual(("box", 0, 0, 1920, 1080), tuple(shade[k] for k in ("type", "x", "y", "width", "height")))
                self.assertEqual("00000010", shade["colour"])
                self.assertEqual({"skin.choice": "iidx33"}, shade["when"])

    def test_percent_label_and_assisted_guest_display(self):
        page = FixturePage()
        page.frames = ["iidx32", "iidx33", "bpl-round1"]
        results.lightning_score(page)
        fields = {e["id"]: e for e in page.elements}
        pacemaker = next(r for r in page.resources if r["id"] == "pacemaker")
        label, = (v for v in pacemaker["variants"] if v["when"]["target.kind"] == "floor-percent")
        self.assertEqual(results.RESULT + "sg_pacemaker", page.origins[label["paths"][0]])
        self.assertEqual("target.percent", fields["target-percent"]["source"])
        for key in ("pm-percent", "target-percent"):
            self.assertEqual(label["when"], fields[key]["when"])
            self.assertEqual(1350, fields[key]["p2X"] - fields[key]["x"])

        def visible(item):
            return all(inputs[k] in (v if isinstance(v, list) else [v]) for k, v in item["when"].items())

        for choice in page.frames:
            for auto in (True, False):
                for lamp in (*results.LAMPS, "HAZARD CLEAR", ""):
                    inputs = {"score.auto-scratch": auto, "score.has-clear": bool(lamp), "score.has-miss-count": True,
                              "skin.choice": choice, "score.clear-type": lamp}
                    hide = choice == "iidx33" and auto and lamp in ("ASSIST EASY CLEAR", "NORMAL CLEAR", "FAILED")
                    self.assertEqual(hide, visible(fields["as-none"]))
                    self.assertEqual(0 if hide else 1, sum(visible(e) for e in fields.values() if e.get("source") == "score.miss-count"))
                    inputs["score.has-miss-count"] = False
                    self.assertFalse(visible(fields["as-none"]))
                    self.assertTrue(visible(fields["score-miss-none"]))
        self.assertNotIn("when", fields["best-miss"])

    def test_auto_scratch_uses_the_assist_lamp_only_on_the_observed_normal_clear(self):
        page = FixturePage()
        page.frames = ["iidx32", "iidx33", "bpl-round1"]
        results.lightning_score(page)
        resources = {item["id"]: item for item in page.resources}
        fields = {item["id"]: item for item in page.elements}
        for field in ("score", "best"):
            variants = resources[field + "-lamp"]["variants"]
            for choice in page.frames:
                for auto in (False, True):
                    for lamp in results.LAMP_MOVIES:
                        inputs = {"skin.choice": choice, "score.auto-scratch": auto, field + ".clear-type": lamp}
                        first = next(v for v in variants if all(inputs[k] == x for k, x in v["when"].items()))
                        assist = field == "score" and choice == "iidx33" and auto and lamp == "NORMAL CLEAR"
                        expected = "asclear" if assist else results.LAMPS[lamp]
                        self.assertEqual(results.RESULT + "l_" + expected, page.origins[first["paths"][0]])
            for key in ("-hazard", "-hazard-bg"):
                when = fields[field + key]["when"]
                self.assertEqual("HAZARD CLEAR", when[field + ".clear-type"])
                self.assertIs(False if field == "score" else None, when.get("score.full-combo"))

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
        primary = results.illustration_cases(0)
        self.assertEqual({"AAA": 6, "AA": 6, "A": 2}, {c["score.grade"]: len(p) for c, p in primary})
        for condition, paths in primary:
            grade = condition["score.grade"]
            self.assertEqual({"skin.choice": "iidx33", "score.cleared": True, "score.ruleset": "bms",
                              "score.grade": grade}, condition)
            self.assertEqual([f"ldj/1/result_get_{grade.lower()}{i:02}/result_bg" for i in range(len(paths))], paths)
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
        self.assertTrue({name for _, paths in primary for name in paths} <= originals)


if __name__ == "__main__":
    unittest.main()
