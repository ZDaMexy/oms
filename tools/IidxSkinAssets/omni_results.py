"""Add a native OMS solo scorecard to an existing private Omni package.

No redistributable art lives here. Library identifiers below refer to individual,
unmodified sprites in the owner's verified build_library.py outputs.
"""

import argparse
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path
import re
from urllib.parse import unquote
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED, ZIP_STORED


def encode(value):
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"), allow_nan=False).encode()


class Sources:
    def __init__(self, paths):
        self.index = {}
        for spec in paths:
            family, folder = spec.split("=", 1)
            root = Path(folder).resolve(strict=True)
            for item in json.loads((root / "library.json").read_text(encoding="utf-8-sig"))["textures"]:
                package = item["package"].split("data/graphic/")[-1].removesuffix(".ifs")
                name = family + "/" + package + "/" + Path(item["name"]).stem
                if name in self.index and self.index[name][1]["sha256"] != item["sha256"]:
                    raise ValueError(f"Ambiguous original sprite: {name}")
                self.index[name] = root, item

    def read(self, name):
        root, item = self.index[name]
        file = (root / unquote(item["sprite"])).resolve(strict=True)
        if not file.is_relative_to(root) or file.suffix.lower() != ".png" or file.stat().st_size > 8 * 1024**2:
            raise ValueError(f"Unexpected asset path or size: {name}")
        data = file.read_bytes()
        if sha256(data).hexdigest() != item["sha256"]:
            raise ValueError(f"Original art changed: {name}")
        return data


def frame(choice):
    return {"skin.choice": choice}


def lane(family, number):
    stem = f"lane{number:03}"
    return f"{family}/{stem}/{stem}"


BMS = ("score.ruleset", "bms")
MANIA = ("score.ruleset", "mania")
NO_HEALTH = ("score.has-health", False)
HEALTH = ("score.has-health", True)
WHITE = "F8FBFFFF"
CYAN = "53E5FFFF"
PINK = "FF75D4FF"
JUDGES = ("perfect", "great", "good", "meh", "miss", "ok")
JUDGE_COLOURS = (PINK, "FFED49FF", "FFBA44FF", "FF8D35FF", "FF413FFF", "A3D6FFFF")


class Scorecard:
    def __init__(self, sources, frames):
        self.sources = sources
        self.frames = frames
        self.resources = []
        self.elements = []
        self.files = {}
        self.origins = {}
        self.document = dict(width=1920, height=1080, choiceOption="frame",
                             resources=self.resources, elements=self.elements)

    def resource(self, key, base, variants=()):
        paths = {}

        def put(name):
            if name not in paths:
                data = self.sources.read(name)
                path = f"results/{key}-{len(paths):03}.png"
                self.files[path] = data
                self.origins[path] = name
                paths[name] = path
            return paths[name]

        item = dict(id=key, path=put(base))
        if variants:
            item["variants"] = [dict(when=condition, paths=[put(n) for n in names])
                                for condition, names in variants]
        self.resources.append(item)
        return key

    def themed(self, key, choices):
        if set(choices) != set(self.frames):
            raise ValueError(f"{key} incomplete: {sorted(set(choices) ^ set(self.frames))}")
        return self.resource(key, next(iter(choices.values())), [(frame(k), [v]) for k, v in choices.items()])

    def add(self, kind, name, x, y, w, h, *, colour=None, opacity=1, when=None, side=False, other=None, **fields):
        item = dict(id=name, type=kind, x=x, y=y, width=w, height=h, **fields)
        if colour is not None:
            item["colour"] = colour
        if opacity != 1:
            item["opacity"] = opacity
        if when:
            item["visibleWhen"] = dict(source=when[0], value=when[1])
        if side:
            other = 1920 - side + x
        if other is not None:
            item["p2X"] = other
        self.elements.append(item)

    def image(self, name, source, *rect, fit=False, **kw):
        if "/" in source:
            source = self.resource(name, source)
        self.add("sprite", name, *rect, resource=source, **({"keepAspect": True} if fit else {}), **kw)

    def box(self, name, colour, *rect, **kw):
        self.add("box", name, *rect, colour=colour, **kw)

    def text(self, name, text, *rect, size, align="left", **kw):
        field = {"source": text[1:]} if text.startswith("$") else {"literal": text}
        self.add("text", name, *rect, fontSize=size, align=align, **field, **kw)

    def digits(self, name, text, *rect, **kw):
        self.add("digits", name, *rect, source=text, digits=self.numbers, **kw)

    def finish(self):
        self.files["skin-pages.json"] = encode({"contract": "oms-skin-pages.v1", "resultsV2": self.document})
        self.files["ResultsV2.json"] = encode({"Version": 1, "DrawableInfo": {"global": [
            {"Type": "osu.Game.Skinning.Pages.AuthoredResultsPanel, osu.Game", "Anchor": "Centre", "Origin": "Centre", "UsesFixedAnchor": True},
            {"Type": "osu.Game.Screens.RankingV2.Argon.ArgonResultsFooter, osu.Game", "UsesFixedAnchor": True},
        ]}})
        stats = Counter(element["type"] for element in self.elements)
        glyph_cost = sum(256 * (e["fontSize"] + 16) ** 2 for e in self.elements if e["type"] == "text")
        variants = [r["id"] for r in self.resources if "variants" in r]
        variant_bytes = sum(len(data) for path, data in self.files.items()
                            if any(path.startswith("results/" + key + "-") for key in variants))
        counts = dict(elements=len(self.elements), types=dict(stats), fonts=glyph_cost,
                      resources=len(self.resources), alternatives=len(self.origins) - len(self.resources),
                      variantBytes=variant_bytes, jsonBytes=len(self.files["skin-pages.json"]))
        if (len(self.elements) > 128 or stats["text"] + stats["digits"] > 32 or glyph_cost > 64 * 1024**2
                or len(self.resources) > 32 or counts["alternatives"] > 128 or variant_bytes > 128 * 1024**2
                or counts["jsonBytes"] > 65536):
            raise ValueError(f"Scorecard over authoring budget: {counts}")
        return counts


def health(page, x, y, w, h, width, summary=True):
    kw = dict(side=width, when=HEALTH)
    page.box("meter", "061521FF", x, y, w, h, **kw)
    if summary:
        page.resource("bands", RESULT + "graph_bg1",
                      [({"score.gauge-threshold": threshold}, [RESULT + name])
                       for threshold, name in (("80%", "graph_normal"), ("60%", "graph_aeasy"), ("0%", "graph_hard"))])
        page.image("bands", "bands", x, y, w, h, **kw)
    for i in range(1, 5):
        page.box(f"grid{i}", "BFE2FF28", x, y + int(i * h / 5), w, 1, **kw)
    steps = 8 if summary else 4
    for i in range(1, steps):
        page.box(f"time{i}", "BFE2FF1F", x + int(i * w / steps), y, 1, h, **kw)
    page.add("health-graph", "timeline", x + 3, y + 4, w - 6, h - 8, colour="90FF90FF", **kw)
    page.text("gauge", "$score.final-gauge", x + w - 160, y + h + 5 if summary else y - 52, 148, 36,
              size=30, colour=CYAN, align="right", side=width, when=("score.has-gauge", True))
    if not summary:
        return
    # No timeline in some saved scores. Never draw a fabricated flat line or substitute a pass.
    page.text("summary-grade", "$score.grade", x + 12, y + 8, w - 24, h - 84,
              size=104, align="centre", colour=CYAN, side=width, when=NO_HEALTH)
    page.text("summary-accuracy", "$score.accuracy", x, y + h - 82, w, 62,
              size=48, align="centre", side=width, when=NO_HEALTH)


def song(page):
    page.box("song-shadow", "04080BE0", 598, 862, 724, 130)
    page.box("song-line", "E4F8FF99", 598, 862, 724, 2)
    page.text("title", "$beatmap.title", 611, 866, 698, 49, size=41, align="centre", colour=WHITE)
    page.text("artist", "$beatmap.artist", 611, 913, 698, 32, size=28, align="centre")
    page.text("keys", "$score.keys", 644, 950, 90, 36, size=30, align="right", colour=CYAN)
    page.box("key-line", "B7D7E696", 751, 954, 2, 24)
    page.text("difficulty", "$beatmap.version", 771, 950, 504, 36, size=29, colour=WHITE)


TEAMS = {"apina": 278, "gigo": 279, "gamepanic": 280, "silkhat": 281,
         "supernova-hd": 282, "tradz": 283, "round1": 284, "leisureland": 285}
RESULT = "ldj/1/result/"


def lightning_art(page, gallery):
    # A single immutable score chooses one illustration per grade. The other collections
    # let an author rotate the retained seasonal groups without installing duplicate skins.
    cases = []
    for era, bank in ((33, 1), (32, 0)):
        choice = frame(f"iidx{era}")
        if gallery == 0 and era == 33:
            grades = {g: [f"ldj/1/result_get_{g}/bg{i:02}" for i in range(n)]
                      for g, n in (("aaa", 6), ("aa", 6), ("a", 4), ("b", 3), ("c", 2))}
        elif gallery == 0 or era == 33:
            grades = {g: [f"ldj/{bank}/result_get_{g}{i:02}/result_bg" for i in range(n)]
                      for g, n in (("aaa", 6), ("aa", 6), ("a", 2))}
            if era == 32:
                grades["b"] = [f"ldj/0/result_get_b_autumn/bg{i:02}" for i in (0, 3, 6)]
            else:
                grades.update({"b": [f"ldj/1/result_get_b/bg{i:02}" for i in range(3)],
                               "c": [f"ldj/1/result_get_c/bg{i:02}" for i in range(2)]})
                grades = {g: paths[gallery - 1::4] or [paths[(gallery - 1) % len(paths)]] for g, paths in grades.items()}
        else:
            grades = {g: [f"ldj/0/result_get_{folder}/bg{i:02}" for i in range(gallery - 1, n, 4)]
                      for g, folder, n in (("aaa", "aaa", 18), ("aa", "aa", 24), ("a", "a", 20), ("b", "b_autumn", 24))}
        for grade, paths in grades.items():
            if paths:
                cases.append(({**choice, "score.cleared": True, "score.ruleset": "bms", "score.grade": grade.upper()}, paths))
        for state in (True, False):
            art = "clear" if state else "failed"
            cases.append(({**choice, "score.cleared": state}, [f"ldj/{bank}/result_get_{art}/result_bg"]))
    cases.extend([
        (frame("iidx32"), ["ldj/0/result/31re_bg_clear"]),
        (frame("iidx33"), [RESULT + "33re_bg_clear"]),
        (frame("iidx31"), ["ldj/gmframe31/center_frame_sp"]),
        (frame("iidx30"), ["ldj/gmframe30/center_frame_bg_sp"]),
        (frame("iidx29"), ["ldj/gmframe29/center_frame_bg"]),
        (frame("iidx28"), ["ldj/gmframe28/center_frame_bg"]),
        (frame("iidx27"), ["ldj/gmframe27/center_frame_bg"]),
    ])
    page.box("back", "080D17FF", 0, 0, 1920, 1080)
    # The eight team-specific archives share a byte-identical centre. Use one copy
    # and the individual team pennants, with the league emblem on the opposite side.
    page.resource("art", "ldj/1/gmframe_bpl_apina/center_frame_bg", cases)
    page.image("art", "art", 0, 0, 1920, 1080)
    banners = {f"bpl-{team}": lane("ldj", n) for team, n in TEAMS.items()}
    banners.update({f"iidx{era}": lane("ldj", n) for era, n in [(27, 220), (28, 226), (29, 247)]})
    banners["iidx30"] = "ldj/lane308_anim/lane308_ameto_res_main"
    banners["iidx31"] = "ldj/lane306_anim/lane306_celica_epo_main"
    page.resource("banner", banners["iidx27"], [(frame(k), [v]) for k, v in banners.items()])
    for key in banners:
        if key in ("iidx30", "iidx31"):
            page.image("banner-" + key, "banner", 695, 81, 604, 771, fit=True,
                       when=("skin.choice", key), other=621)
        else:
            page.image("banner-" + key, "banner", 768, 102, 432, 724, fit=True,
                       when=("skin.choice", key), other=720)
    logos = {"iidx30": "ldj/lane308_anim/lane_anim_logo", "iidx31": "ldj/lane306_anim/lane306_anim_logo"}
    page.resource("brand", "ldj/0/sub_premium_area/bottom_logo_bpl", [(frame(k), [v]) for k, v in logos.items()])
    for key in logos:
        page.image("brand-" + key, "brand", 773, 764, 432, 76, fit=True, when=("skin.choice", key), other=715)
    for team in TEAMS:
        page.image("league-" + team, "brand", 1413, 383, 427, 122, fit=True,
                   when=("skin.choice", "bpl-" + team), other=80)
    page.image("vignette", RESULT + "33re_bg_shadow_outer", 0, 0, 1920, 1080, opacity=0.81)


def lightning(page, gallery):
    expected = {f"iidx{i}" for i in range(27, 34)} | {"bpl-" + t for t in TEAMS}
    if set(page.frames) != expected:
        raise ValueError("This revision does not have the supported Lightning catalog.")
    lightning_art(page, gallery)
    page.image("stage", RESULT + "stage_1st_c", 570, 0, 780, 70)
    page.image("under", RESULT + "stage_under_line", 403, 58, 1114, 2)
    page.text("frame", "$skin.choice.label", 1350, 12, 542, 42, size=31, align="right", colour=WHITE, other=28)
    page.numbers = [page.resource("figure" + str(i), RESULT + f"score{i}_color") for i in range(10)]
    panel = 590
    kw = dict(side=panel)
    page.image("graph", RESULT + "waku_graph_bg", 14, 40, 560, 340, **kw)
    health(page, 46, 65, 496, 248, panel)
    page.text("player", "$score.player", 54, 318, 308, 34, size=28, align="left", colour=WHITE, **kw)
    row = page.resource("row", RESULT + "waku_score_1p")
    for i in range(5):
        page.image(f"row-{i}", row if i != 4 else RESULT + "waku_target_1p", 18, 357 + i * 67, 548, 74, **kw)
    page.image("ct", RESULT + "score_panel_ct", 25, 372, 220, 40, **kw)
    page.image("dj", RESULT + "score_panel_dl", 25, 441, 220, 40, when=BMS, **kw)
    page.text("rank", "RANK", 55, 440, 173, 41, size=30, when=MANIA, **kw)
    page.image("ex", RESULT + "score_panel_exs", 68, 517, 132, 19, when=BMS, **kw)
    page.text("score", "SCORE", 55, 506, 164, 42, size=30, when=MANIA, **kw)
    page.text("max", "$score.max-combo.label", 53, 574, 212, 39, size=29, **kw)
    page.text("acc", "$score.accuracy.label", 53, 641, 208, 39, size=29, **kw)
    page.text("lamp", "$score.clear-type", 220, 372, 292, 41, size=29, align="right", colour=CYAN, **kw)
    page.text("failed", "$score.clear-type", 220, 372, 292, 41, size=29, align="right", colour="FF6333FF",
              when=("score.cleared", False), **kw)
    page.resource("grade", RESULT + "key_level_none",
                  [({"score.grade": grade}, [RESULT + "level_s_" + grade.lower() + "_color"])
                   for grade in ("AAA", "AA", "A", "B", "C", "D", "E", "F")])
    page.image("level", "grade", 361, 440, 152, 39, when=BMS, fit=True, **kw)
    page.text("mania-rank", "$score.grade", 331, 436, 181, 46, size=43, colour=CYAN, align="right", when=MANIA, **kw)
    page.digits("exscore", "score.value", 238, 513, 276, 28, **kw)
    page.digits("combo", "score.max-combo", 247, 580, 267, 28, **kw)
    page.text("accuracy", "$score.accuracy", 263, 637, 249, 47, size=40, align="right", colour=CYAN, **kw)
    page.box("judge-bg", "030711AD", 31, 706, 522, 277, **kw)
    page.add("judgement-chart", "judge", 51, 718, 194, 194, **kw)
    page.image("reflection", RESULT + "circle_graph_ref", 47, 714, 202, 202, **kw)
    page.image("rim", RESULT + "circle_graph_waku", 47, 714, 202, 202, **kw)
    for i, (hit, name) in enumerate(zip(JUDGES, ("gre01", "gre", "gd", "bad", "por", None))):
        y = 714 + i * 35
        if name:
            page.image("judge-" + hit, RESULT + "score_panel_" + name, 286, y + 7, 99, 22, when=BMS, **kw)
        page.text("label-" + hit, "$hit." + hit + ".label", 285, y, 135, 34, size=28,
                  colour=JUDGE_COLOURS[i], when=MANIA if name else None, **kw)
        page.text("hit-" + hit, "$hit." + hit, 407, y, 111, 34, size=31, align="right", **kw)
        page.box("separator-" + hit, "B4CAD950", 282, y + 34, 237, 1, **kw)
    page.image("break-label", RESULT + "waku_combobreak", 49, 934, 230, 40, when=BMS, **kw)
    page.text("break-count", "$hit.combo_break", 369, 930, 147, 44, size=36, align="right", when=BMS, **kw)
    song(page)


# These are source identities, not claims about the original games' result screens.
# The 26 ARC SCORE and 22 CUSTOM selections retain their supplying bank.
# Triptychs use the original sizes and aspect ratios of three different covers.
ARC = {"03": (159, 4, 39), "08": (112, 2, 125), "12": (154, 3, 162),
       "14": (28, 7, 38), "16": (18, 17, 19), "17": (23, 12, 160),
       "19": (32, 37, 36)}
PRESENT, FUTURE = "source22-gmframe0-00", "source22-gmframe0-01"
TRICORO, SPADA = "source20-gmframe0", "source21-gmframe0"


def standard_art(page):
    # Each frame selects its own originals, down to the score numeral bank.
    custom8, custom9, custom10 = ("source22-gmframe" + str(n) for n in (8, 9, 10))
    designs = {
        TRICORO: ("20/title/c_bg2", "20/title/logo", "20/graph"),
        SPADA: ("21/title/title_bg01", "21/title/t_spada", "21/graph"),
        PRESENT: ("22/title/bg_00_polygon", "22/common/inyo_parts01", "22/graph"),
        FUTURE: ("22/title/bg", "22/common/inyo_parts01", "22/graph"),
        custom8: ("22/gmframe8/center_frame", lane(22, 58), "22/graph"),
        custom9: ("22/gmframe9/center_frame", lane(22, 40), "22/graph"),
        custom10: ("22/gmframe10/center_frame", "22/gmframe10/dp_top", "22/graph"),
        "iidx21": ("26/gmframe21/center_frame_bg", lane(26, 78), "26/0/graph"),
        "iidx23": ("24/title/title_bg01", "24/title/logo_full", "24/graph"),
        "iidx24": ("24/0/basic_frame/bg_fri", "24/0/title/24logo_full", "24/0/graph"),
        "iidx25": ("26/1/basic_frame/bg_area_dot", "26/1/basic_frame/main_frame03", "26/1/graph"),
        "iidx26": ("26/0/common/dl_gra_white", "26/0/common/dl_delta_grid", "26/0/graph"),
    }
    for generation, (_, centre, _) in ARC.items():
        base = f"26/gmframe{generation}/main{generation}_dp"
        designs["iidx" + generation] = (base, lane(26, centre), "26/0/graph")
    page.box("back", "0C0E17FF", 0, 0, 1920, 1080)
    page.themed("world", {choice: row[0] for choice, row in designs.items()})
    page.themed("crest", {choice: row[1] for choice, row in designs.items()})
    page.image("surface", "world", 0, 0, 1920, 1080)
    page.box("shade", "02051086", 0, 0, 1920, 1080)
    page.box("headline", "020410D8", 0, 0, 1920, 63)
    page.box("accent", "BDDEDDF3", 0, 61, 1920, 3)
    for side, x, index, player in (("left", 588, 0, "1p"), ("right", 1116, 2, "2p")):
        flanks = {"iidx" + gen: lane(26, artwork[index]) for gen, artwork in ARC.items()}
        flanks[custom8] = "22/gmframe8/sp_frame_" + player
        flanks[custom10] = "22/gmframe10/dp_sword_" + side[0]
        flanks["iidx21"] = "26/gmframe21/dp_sword_" + side[0]
        page.resource(side, flanks["iidx03"], [(frame(k), [v]) for k, v in flanks.items()])
        for key in flanks:
            if key not in (custom10, "iidx21"):
                h = 362 if key.startswith("iidx") else 562
                page.image(side + "-" + key, side, x, 467 - h // 2, 216, h, fit=True,
                           opacity=0.76, when=("skin.choice", key))
    page.image("record", "20/title/c_ring7", 632, 162, 656, 656, when=("skin.choice", TRICORO))
    page.image("smoke", "21/basic_frame/bg_test", 0, 115, 1920, 720, opacity=0.52, when=("skin.choice", SPADA))
    page.image("shuriken", "24/0/title/title_syuriken", 612, 142, 696, 696, when=("skin.choice", "iidx24"))
    page.image("trains", "24/title/title_flash_line", 0, 64, 1920, 928, opacity=0.78, when=("skin.choice", "iidx23"))
    page.image("motor-l", "26/1/basic_frame/engine_parts_01", 592, 181, 673, 380, when=("skin.choice", "iidx25"), other=130)
    page.image("motor-r", "26/1/basic_frame/engine_parts_02", 832, 500, 977, 333, when=("skin.choice", "iidx25"), other=70)
    page.image("grid", "26/0/basic_frame/grid_delta", 0, 674, 1920, 300, when=("skin.choice", "iidx26"))
    page.image("arch", "26/0/basic_frame/ev2_frame01_parts1", 0, 105, 1920, 453, when=("skin.choice", "iidx26"))
    for key, colour in ((PRESENT, "FFE79BFF"), (FUTURE, "FF427DFF")):
        for i, (name, size) in enumerate([("cps_gear01", 788), ("inyo_parts05", 746), ("inyo_parts04", 628)]):
            if key == PRESENT:
                page.resource(name, "22/common/" + name)
            page.image(f"ring-{key}-{i}", name, 960 - size // 2, 467 - size // 2, size, size,
                       when=("skin.choice", key), colour=colour)
    page.image("halo", "22/gmframe9/playm_ring01", 604, 111, 712, 712, fit=True, when=("skin.choice", custom9))
    page.image("crest-art", "crest", 584, 174, 752, 586, fit=True)
    page.image("root-lens", "26/0/common/ex_orb_glow02", 604, 122, 712, 712, when=("skin.choice", "iidx26"))
    page.image("root-trim", "26/0/basic_frame/frame02_parts03", 599, 569, 722, 149, when=("skin.choice", "iidx26"))
    page.image("root-shield", "26/0/common/dl_shield_delta04", 728, 247, 464, 395, fit=True, when=("skin.choice", "iidx26"))
    page.image("root-light", "26/0/common/ex_orb_light02", 605, 477, 710, 277, fit=True, when=("skin.choice", "iidx26"))
    for key in (custom10, "iidx21"):
        for side, x in (("left", 605), ("right", 1175)):
            page.image(side + "-" + key, side, x, 124, 140, 680, fit=True, when=("skin.choice", key))
    page.image("hilt", "22/gmframe10/gear_turn", 781, 257, 358, 358, fit=True, when=("skin.choice", custom10))
    page.themed("rim", {key: f"{row[2]}/gr_ring" for key, row in designs.items()})
    page.text("stage", "1ST STAGE RESULT", 596, 1, 728, 59, size=47, align="centre", colour=WHITE)
    page.text("frame", "$skin.choice.label", 1332, 6, 555, 47, size=31, align="right", other=33)
    page.numbers = [page.themed("figure" + str(i), {key: f"{row[2]}/gr_sco_{i:02}" for key, row in designs.items()})
                    for i in range(10)]


def standard(page):
    standard_art(page)
    side = 590
    kw = dict(side=side)
    page.box("outline", "E7EDF78A", 22, 74, 552, 912, **kw)
    page.box("face", "05070CF2", 24, 76, 548, 908, **kw)
    page.box("glass", "060C17FF", 34, 82, 528, 246, **kw)
    page.text("player", "$score.player", 51, 84, 309, 59, size=32, colour=WHITE, **kw)
    page.add("judgement-chart", "judge", 1473, 207, 300, 300, other=147, opacity=0.94)
    page.image("rim", "rim", 1451, 185, 344, 344, other=125)
    grade = dict(other=112, when=("score.has-grade", True))
    page.box("grade-band", "060A15ED", 1438, 548, 370, 116, **grade)
    page.box("grade-border", "E4F8FFA0", 1438, 548, 370, 2, **grade)
    page.box("grade-edge", "E4F8FFA0", 1438, 662, 370, 2, **grade)
    page.text("grade", "$score.grade", 1438, 550, 370, 112, size=98, colour=CYAN, align="centre", **grade)
    health(page, 34, 148, 528, 180, side, summary=False)
    page.image("no-graph", "crest", 51, 149, 493, 171, fit=True, when=NO_HEALTH, **kw)
    for i, label in enumerate(("clear", "ex", "max", "acc")):
        y = 339 + i * 59
        page.box("row-" + label, "232632F5" if i % 2 == 0 else "121420FF", 27, y, 542, 57, **kw)
        page.box("rule-" + label, "DCE7FB8A", 27, y, 542, 1, **kw)
        page.box("bar-" + label, "BDD0EFAA", 236, y + 16, 2, 25, **kw)
    page.box("failed", "842822DD", 239, 341, 329, 55, when=("score.cleared", False), **kw)
    page.text("lamp-label", "CLEAR TYPE", 45, 339, 187, 57, size=31, **kw)
    page.text("lamp", "$score.clear-type", 244, 339, 303, 57, size=29, colour=CYAN, align="right", **kw)
    page.text("ex-label", "EX SCORE", 45, 398, 187, 57, size=31, when=BMS, **kw)
    page.text("score-label", "SCORE", 45, 398, 187, 57, size=31, when=MANIA, **kw)
    page.digits("ex-score", "score.value", 248, 410, 301, 32, colour=CYAN, **kw)
    page.text("max-label", "$score.max-combo.label", 45, 457, 187, 57, size=29, **kw)
    page.digits("max-combo", "score.max-combo", 248, 470, 301, 32, colour=CYAN, **kw)
    page.text("acc-label", "$score.accuracy.label", 45, 516, 187, 57, size=30, **kw)
    page.text("accuracy", "$score.accuracy", 269, 516, 278, 57, size=40, align="right", colour=CYAN, **kw)
    for i, hit in enumerate((*JUDGES, "combo_break")):
        y = 590 + i * 55
        present = ("score.has-combo-break", True) if hit == "combo_break" else None
        page.box(f"line-{hit}", "E0EBF751", 26, y, 545, 1, when=present, **kw)
        page.box(f"fill-{hit}", "1B2230B7" if i % 2 == 0 else "090B11A7", 26, y + 1, 545, 54, when=present, **kw)
        page.text("label-" + hit, "$hit." + hit + ".label", 46, y, 273, 54,
                  size=33, colour=(*JUDGE_COLOURS, WHITE)[i], **kw)
        page.digits("count-" + hit, "hit." + hit, 319, y + 13, 228, 28, **kw)
    song(page)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--library", action="append", required=True, metavar="BANK=DIR")
    parser.add_argument("--gallery", type=int, default=0, choices=range(5), help="Lightning illustration selection")
    args = parser.parse_args()
    with ZipFile(args.input) as parent:
        manifest = json.loads(parent.read("gameplay-skin.json"))
        modules = json.loads(parent.read(manifest["contentCatalog"]))["modules"]
        frames = {item["value"]: item["label"] for item in next(m for m in modules if m["id"] == "frame")["choices"]}
        page = Scorecard(Sources(args.library), frames)
        if "iidx33" in frames:
            lightning(page, args.gallery)
        elif args.gallery == 0:
            standard(page)
        else:
            raise ValueError("The seasonal selection only applies to Lightning.")
        stats = page.finish()
        original = parent.infolist()
        names = [f.filename.casefold() for f in original] + [n.casefold() for n in page.files]
        if len(names) != len(set(names)) or any(name in ("results.json", "skin-pages.json") for name in names[:-len(page.files)]):
            raise ValueError("Duplicate files or the input already contains a scorecard.")
        total = sum(f.file_size for f in original) + sum(map(len, page.files.values()))
        if total > 512 * 1024**2 or len(names) > 8192:
            raise ValueError("Package too large.")
        args.output.parent.mkdir(parents=True, exist_ok=True)
        with ZipFile(args.output, "x") as result:
            for item in original:
                result.writestr(item, parent.read(item))
            for path, data in sorted(page.files.items()):
                result.writestr(ZipInfo(path), data, ZIP_STORED if path.endswith(".png") else ZIP_DEFLATED)
        with ZipFile(args.output) as result:
            for item in original:
                if parent.read(item.filename) != result.read(item.filename):
                    raise ValueError(f"Changed original: {item.filename}")
            for path, data in page.files.items():
                if result.read(path) != data:
                    raise ValueError(f"Page asset differs: {path}")
        print(json.dumps(dict(unchanged=len(original), total=total, frames=frames, stats=stats, sprites=page.origins,
                              gallery=args.gallery), ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
