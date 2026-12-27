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


def overlay_clips(back, front):
    # Preserve the two scene trees, their drawing order and the original
    # sample at every tick, including when just one layer has an intro.
    import brotli
    base, top = (json.loads(brotli.decompress(data)) for data in (back, front))
    fields = ("contract", "trigger", "width", "height", "fps", "loop")
    if any(base.get(k) != top.get(k) for k in fields) or not base["loop"]:
        raise ValueError("Mismatched background and overlay timing")
    starts = [layer.get("loopStartFrame", 0) for layer in (base, top)]
    lengths = [len(layer["frames"]) - 1 for layer in (base, top)]
    cycles = [length - start for start, length in zip(starts, lengths)]
    if min(starts) < 0 or min(cycles) <= 0 or max(cycles) % min(cycles):
        raise ValueError("Incompatible source loops")
    # These pairs have nested periods (60 into 240, 120 into 480). Do
    # not extend either past the longest recording, or restart its intro.
    end = max(starts) + max(cycles)
    if end != max(lengths):
        raise ValueError("Merged timeline would need new source frames")
    for layer, start, length, cycle in zip((base, top), starts, lengths, cycles):
        frames = layer["frames"]
        if frames[-1]["nodes"] or frames[-1].get("camera"):
            raise ValueError("Missing terminal frame")
        if length < end:
            layer["frames"] = frames[:-1] + [dict(f, nodes=f["nodes"].copy()) for f in
                                             (frames[start + i % cycle] for i in range(end - length))] + frames[-1:]
    if max(starts):
        base["loopStartFrame"] = max(starts)
    # Masks are rectangles within the states. Only tree and draw indices move.

    nodes, meshes, states = len(base["nodes"]), len(base["geometries"]), len(base["states"])
    for node in top["nodes"]:
        if node["parent"] >= 0:
            node["parent"] += nodes
        if node["geometry"] >= 0:
            node["geometry"] += meshes
    base["nodes"].extend(top["nodes"])
    base["geometries"].extend(top["geometries"])
    base["states"].extend(top["states"])
    for behind, above in zip(base["frames"], top["frames"]):
        if behind.get("camera") != above.get("camera"):
            raise ValueError("Mismatched background and overlay camera")
        behind["nodes"].extend([i + nodes, j + states] for i, j in above["nodes"])
    return brotli.compress(encode(base), quality=5)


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

    def resource(self, key, base, variants=(), *, nearest=False):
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
        if nearest:
            item["filtering"] = "nearest"
        if variants:
            item["variants"] = [dict(when=condition, paths=[put(n) for n in names])
                                for condition, names in variants]
        self.resources.append(item)
        return key

    def themed(self, key, choices):
        if set(choices) != set(self.frames):
            raise ValueError(f"{key} incomplete: {sorted(set(choices) ^ set(self.frames))}")
        # Every frame is known. A shared stage heading needs only one
        # declaration for all frames supplied by the same bank.
        groups = {}
        for name, source in choices.items():
            groups.setdefault(source, []).append(name)
        base = next(iter(groups))
        return self.resource(key, base, [(frame(keys if len(keys) > 1 else keys[0]), [source])
                                         for source, keys in groups.items() if source != base])

    def add(self, kind, name, x, y, w, h, *, colour=None, opacity=1, when=None, side=False, other=None, **fields):
        item = dict(id=name, type=kind, x=x, y=y, width=w, height=h, **fields)
        if colour is not None:
            item["colour"] = colour
        if opacity != 1:
            item["opacity"] = opacity
        if when:
            item["when"] = when if isinstance(when, dict) else dict([when])
        if side:
            other = self.document["width"] - side + x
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

    def digits(self, name, text, *rect, numbers=None, **kw):
        self.add("digits", name, *rect, source=text, digits=numbers or self.numbers, **kw)

    def numbers_from(self, key, names):
        return [self.resource(key + str(i), names.format(i), nearest=True) for i in range(10)]

    def add_entrance(self, key, frames, fps=60):
        self.document.setdefault("entrances", []).append({"id": key, "fps": fps, "frames": frames})

    def prepare_motion(self, root):
        self.motion = root
        self.timeline = json.loads((root / "timeline.json").read_text(encoding="utf-8"))
        self.used = set()
        for key, track in self.timeline["entrances"].items():
            self.add_entrance(key, **track)

    def recorded_texture(self, token):
        if token not in self.used:
            item = self.timeline["textures"][token]
            variants = []
            if "frame32" in item:
                prior = item["frame32"]["source"]
                # The two still backings used on 31 are already the earlier
                # textures paired with the clear and failure timelines.
                choices = ["iidx31", "iidx32"] if prior in (BACK_31_CLEAR, BACK_31_FAILED) else "iidx32"
                variants.append((frame(choices), [prior]))
            self.resource(token, item["source"], variants, nearest=item.get("filter", "nearest") == "nearest")
            resource = self.resources[-1]
            if sha256(self.files[resource["path"]]).hexdigest() != item["sha256"]:
                raise ValueError(f"Timeline sprite mismatch: {token}")
            if variants and sha256(self.files[resource["variants"][0]["paths"][0]]).hexdigest() != item["frame32"]["sha256"]:
                raise ValueError(f"Earlier background mismatch: {token}")
            self.used.add(token)
        return token

    def original(self, name):
        return self.recorded_texture(next(key for key, item in self.timeline["textures"].items()
                                          if name in (item["source"], item.get("frame32", {}).get("source"))))

    def read_clip(self, key):
        clip = self.timeline["clips"][key]
        data = (self.motion / (key + ".json.br")).read_bytes()
        if sha256(data).hexdigest() != clip["sha256"]:
            raise ValueError(f"Recorded projection changed: {key}")
        return clip, data

    def movie(self, name, *, bank=1, x=0, y=0, instance=None, overlay=None, **kw):
        key = f"m{bank}_{name}"
        clip, data = self.read_clip(key)
        identity = f"m{bank}_{instance}" if instance else key
        path = f"results/{identity}.json.br"
        textures = clip["textures"]
        if overlay:
            layer, front = self.read_clip(f"m{bank}_{overlay}")
            data = overlay_clips(data, front)
            textures = list(dict.fromkeys(textures + layer["textures"]))
        for token in textures:
            if token == "score-lamp":
                binding, = (r for r in self.resources if r["id"] == token)
                lamps = kw["when"]["score.clear-type"]
                for lamp in lamps if isinstance(lamps, list) else [lamps]:
                    original = "m1_clear_" + LAMP_MOVIES[lamp]
                    item = self.timeline["lampVariants"][original]
                    paths, = (v["paths"] for v in binding["variants"] if v["when"] == {"score.clear-type": lamp})
                    if (self.read_clip(original)[1] != data or len(paths) != 1 or self.origins[paths[0]] != item["source"]
                            or sha256(self.files[paths[0]]).hexdigest() != item["sha256"]):
                        raise ValueError(f"Wrong clear lamp or timeline bound to {original}")
            else:
                self.recorded_texture(token)
        self.files[path] = data
        self.add("animation", identity, x, y, *clip["size"], path=path, textures=textures, **kw)

    def finish(self):
        # The client reserves each animation's largest frame, including
        # clips that cannot be visible together. Parents with no mesh are free.
        import brotli
        pieces = 0
        for element in self.elements:
            if element["type"] == "animation":
                clip = json.loads(brotli.decompress(self.files[element["path"]]))
                nodes = clip["nodes"]
                pieces += max(sum(nodes[index]["geometry"] >= 0 for index, _ in frame["nodes"])
                              for frame in clip["frames"])
            left = element["x"]
            other = element.get("p2X", left)
            if (min(left, other, element["y"]) < 0 or max(left, other) + element["width"] > self.document["width"]
                    or element["y"] + element["height"] > self.document["height"]):
                raise ValueError(f"Element outside the scorecard: {element['id']}")
        if pieces > 512:
            raise ValueError(f"Scorecard animation budget exceeded: {pieces} pieces (maximum 512)")
        if len(set(e["id"] for e in self.elements)) != len(self.elements):
            raise ValueError("Duplicate result element")
        self.files["skin-pages.json"] = encode({"contract": "oms-skin-pages.v1", "resultsV2": self.document})
        self.files["ResultsV2.json"] = encode({"Version": 1, "DrawableInfo": {"global": [
            {"Type": "osu.Game.Skinning.Pages.AuthoredResultsPanel, osu.Game", "Anchor": "Centre", "Origin": "Centre", "UsesFixedAnchor": True},
            {"Type": "osu.Game.Screens.RankingV2.Argon.ArgonResultsFooter, osu.Game", "UsesFixedAnchor": True},
        ]}})
        stats = Counter(element["type"] for element in self.elements)
        glyph_cost = sum(256 * (e["fontSize"] + 16) ** 2 for e in self.elements if e["type"] == "text")
        # The resource name need not be the file prefix. Count the default
        # and each distinct alternative once, as the page decoder does.
        variant_paths = set()
        for resource in self.resources:
            if "variants" in resource:
                variant_paths.add(resource["path"])
                for variant in resource["variants"]:
                    variant_paths.update(variant["paths"])
        variant_bytes = sum(len(self.files[path]) for path in variant_paths)
        counts = dict(elements=len(self.elements), types=dict(stats), fonts=glyph_cost,
                      resources=len(self.resources), alternatives=len(self.origins) - len(self.resources),
                      variantBytes=variant_bytes, jsonBytes=len(self.files["skin-pages.json"]))
        if (len(self.elements) > 192 or stats["text"] > 56 or stats["digits"] > 32 or glyph_cost > 64 * 1024**2
                or len(self.resources) > 256 or counts["alternatives"] > 128 or variant_bytes > 128 * 1024**2
                or counts["jsonBytes"] > 65536):
            raise ValueError(f"Scorecard over authoring budget: {counts}")
        return counts


TEAMS = {"apina": 278, "gigo": 279, "gamepanic": 280, "silkhat": 281,
         "supernova-hd": 282, "tradz": 283, "round1": 284, "leisureland": 285}
RESULT = "ldj/1/result/"
BACK_31_CLEAR = "ldj/0/result/31re_bg_clear"
BACK_31_FAILED = "ldj/0/result/31re_bg_failed"
AWARD_POOLS = {"AAA": 6, "AA": 6, "A": 2}


def award_paths(bank, grade):
    return [f"ldj/{bank}/result_get_{grade.lower()}{i:02}/result_bg" for i in range(AWARD_POOLS[grade])]


def illustration_cases(gallery):
    if not gallery:
        # The observed 33 B–F clears keep the blue motion background.
        return [({**frame("iidx33"), "score.cleared": True, "score.ruleset": "bms", "score.grade": grade},
                 award_paths(1, grade)) for grade in AWARD_POOLS]
    gallery -= 1
    # A single immutable score chooses one illustration per grade. The other collections
    # let an author rotate the retained seasonal groups without installing duplicate skins.
    cases = []
    for era, bank in ((33, 1), (32, 0)):
        choice = frame(f"iidx{era}")
        if gallery == 0 and era == 33:
            grades = {g: [f"ldj/1/result_get_{g}/bg{i:02}" for i in range(n)]
                      for g, n in (("aaa", 6), ("aa", 6), ("a", 4), ("b", 3), ("c", 2))}
        elif gallery == 0 or era == 33:
            grades = {g.lower(): award_paths(bank, g) for g in AWARD_POOLS}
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
    return cases


def lightning_art(page, gallery):
    cases = illustration_cases(gallery)
    if gallery:
        cases.extend([
            ({**frame("iidx31"), "score.cleared": True}, [BACK_31_CLEAR]),
            ({**frame("iidx31"), "score.cleared": False}, [BACK_31_FAILED]),
        ])
    cases.extend([
        (frame("iidx30"), ["ldj/gmframe30/center_frame_bg_sp"]),
        (frame("iidx29"), ["ldj/gmframe29/center_frame_bg"]),
        (frame("iidx28"), ["ldj/gmframe28/center_frame_bg"]),
        (frame("iidx27"), ["ldj/gmframe27/center_frame_bg"]),
    ])
    page.box("back", "080D17FF", 0, 0, 1920, 1080)
    # The eight team-specific archives share a byte-identical centre. Use one copy
    # and the individual team pennants. The result archive has seven team
    # plates. Supernova keeps its original pennant without borrowing a logo.
    page.resource("art", "ldj/1/gmframe_bpl_apina/center_frame_bg", cases)
    if gallery:
        page.image("art", "art", 0, 0, 1920, 1080)
    else:
        # Bind the original backings once. Sharing the artwork between movie
        # and sprite leaves room for the fourteen full-screen illustrations.
        earlier = ["iidx31", "iidx32"]
        recent = [*earlier, "iidx33"]
        page.image("art", "art", 0, 0, 1920, 1080, when=frame([key for key in page.frames if key not in recent]))
        page.image("back-clear", page.original(RESULT + "33re_bg_clear"), 0, 0, 1920, 1080, when=frame(recent))
        page.image("back-early", page.original(BACK_31_FAILED), 0, 0, 1920, 1080,
                   when={**frame(earlier), "score.cleared": False})
        page.image("back-failed", page.original(RESULT + "33re_bg_failed"), 0, 0, 1920, 1080,
                   when={**frame("iidx33"), "score.cleared": False})
    page.image("vignette", page.original(RESULT + "33re_bg_shadow_outer"), 0, 0, 1920, 1080, opacity=0.6)
    if not gallery:
        # The fitted movie already bakes in the outer shadow. Match the measured
        # edge brightness in the exposed margins without dimming the scorecard.
        page.box("margin-shade", "000000FF", 0, 0, 1920, 1080, opacity=0.84, when=frame(["iidx32", "iidx33"]))
    banners = {f"bpl-{team}": lane("ldj", n) for team, n in TEAMS.items()}
    banners.update({f"iidx{era}": lane("ldj", n) for era, n in [(27, 220), (28, 226), (29, 247)]})
    page.resource("banner", banners["iidx27"], [(frame(k), [v]) for k, v in banners.items()])
    page.image("pennant", "banner", 768, 102, 432, 724, fit=True, when=frame(list(banners)), other=720)
    for era in (30, 31):
        page.movie("portrait", bank=era, x=677, y=54, other=593, when=frame(f"iidx{era}"))
    logos = {"iidx30": "ldj/lane308_anim/lane_anim_logo", "iidx31": "ldj/lane306_anim/lane306_anim_logo"}
    logos.update({"bpl-" + team: RESULT + "bpl_team_logo_" + team for team in TEAMS if team != "supernova-hd"})
    page.resource("brand", logos["iidx30"], [(frame(k), [v]) for k, v in logos.items()])
    page.image("wordmark", "brand", 789, 814, 432, 76, fit=True, when=frame(["iidx30", "iidx31"]), other=703)
    page.image("team", "brand", 1406, 367, 434, 154, fit=True,
               when=frame([key for key in logos if key.startswith("bpl-")]), other=80)
    if not gallery:
        for era, bank in ((32, 0), (33, 1)):
            for passed, movie in ((True, "bg1_clear"), (False, "bg1_failed")):
                # Keep the diagonal frame, song strip and graph on one canvas.
                # The static backing still fills the margins outside it.
                page.movie(movie, bank=bank, when={**frame(f"iidx{era}"), "score.cleared": passed})
        page.image("award", "art", 0, 0, 1920, 1080,
                   when={**frame("iidx33"), "score.cleared": True, "score.ruleset": "bms", "score.grade": list(AWARD_POOLS)})
    page.movie("stage")


GRADES = ("AAA", "AA", "A", "B", "C", "D", "E", "F")
LAMPS = {"ASSIST EASY CLEAR": "asclear", "EASY CLEAR": "eclear", "NORMAL CLEAR": "clear", "HARD CLEAR": "hclear",
         "EX-HARD CLEAR": "exclear", "FULL COMBO": "full", "PERFECT": "full", "CLEAR": "clear", "FAILED": "failed"}


LAMP_MOVIES = {"ASSIST EASY CLEAR": "assist", "EASY CLEAR": "easy", "NORMAL CLEAR": "clear", "HARD CLEAR": "hard",
               "EX-HARD CLEAR": "ex", "CLEAR": "clear", "FAILED": "failed"}


def lightning_score(page):
    # Both data columns intentionally retain the source's left-to-right reading
    # order on 2P. Only the graph itself is mirrored into its other aperture.
    slide = dict(side=570, entrance="slide")
    legends = dict(side=570, entrance="labels")
    for index in (1, 2):
        page.movie(f"score_info_{index}p", when={"skin.p2": index == 2})
    page.image("dl", RESULT + "score_panel_dl", 28, 475, 220, 40, when=BMS, **legends)
    page.text("rank", "RANK", 40, 476, 150, 38, size=29, when=MANIA, **legends)

    # Old data without a stored gauge rule gets a plain dark chart aperture.
    page.resource("band", RESULT + "graph_normal",
                  [({"score.gauge-type": "EX-HARD"}, [RESULT + "graph_exhard"])] +
                  [({"score.gauge-threshold": t}, [RESULT + "graph_" + asset])
                   for t, asset in (("60%", "aeasy"), ("0%", "hard"))])
    graph = dict(other=1372, entrance="graph")
    for n, threshold in enumerate(("80%", "60%", "0%")):
        page.image(f"zone-{n}", "band", 48, 71, 500, 256, when=("score.gauge-threshold", threshold), **graph)
    # A 5-key 75% border has no matching source picture.
    page.box("top", "550900FF", 48, 71, 500, 64, when=("score.gauge-threshold", "75%"), **graph)
    page.box("bottom", "042C05FF", 48, 135, 500, 192, when=("score.gauge-threshold", "75%"), **graph)
    # The line spans y=74 to 318 inside the larger plate, including the
    # two-pixel path clearance. A stopped assist gauge stays above the rim.
    page.add("health-graph", "gauge", 49, 72, 498, 248, colour="16EC0DFF", aboveThresholdColour="FF100FFF",
             gaugeColours={"HARD": "FF100FFF", "EX-HARD": "FFF520FF"}, other=1373, entrance="graph")
    # The 33 graph keeps the DJ level on both early and completed failures.
    # Only the illustration follows the clear state.
    from omni_result_motion import LEVEL_SHIFT
    for grade, name in [("C", "c"), ("B", "b"), ("A", "a"), ("AA", "a2"), ("AAA", "a3")]:
        page.movie("level_" + name, other=LEVEL_SHIFT, when={"skin.choice": "iidx33", "score.ruleset": "bms",
                                                            "score.has-clear": True, "score.grade": grade})

    white = page.numbers_from("w", RESULT + "score{}")
    blue = page.numbers_from("b", RESULT + "score{}_color")
    page.resource("no", RESULT + "score_no")
    for field, left, figures in [("best", 206, white), ("score", 368, blue)]:
        prior = field == "best"
        # The current F-COMBO lamp uses its own movie. Only the best needs a static full-combo sprite.
        lamps = [({field + ".clear-type": name}, [RESULT + "l_" + kind])
                 for name, kind in LAMPS.items() if prior or name in LAMP_MOVIES]
        if not prior:
            # The 33 guest with the normal 80% border still showed A-CLEAR on AUTO SCRATCH.
            # Reuse the verified ASSIST sprite and shared motion. Never replace the saved best.
            lamps.insert(0, ({"skin.choice": "iidx33", "score.auto-scratch": True, "score.clear-type": "NORMAL CLEAR"},
                             [RESULT + "l_asclear"]))
        page.resource(field + "-lamp", RESULT + "score_no_clear", lamps)
        if prior:
            page.image("best-lamp", "best-lamp", left - 3, 416, 150, 22, when=("best.has-lamp", True), **slide)
        else:
            # Five recordings have exactly the same motion after binding the
            # lamp texture. Keep the HARD geometry separate and check all six.
            shared = [key for key, movie in LAMP_MOVIES.items() if movie != "hard"]
            for rule, movie in ((shared, "clear"), ("HARD CLEAR", "hard")):
                page.movie("clear_" + movie, x=left - 3, y=416,
                           when={"score.clear-type": rule, "score.full-combo": False}, **slide)
        page.image(field + "-absent", field + "-lamp", left + 17, 418, 109, 17,
                   when=("best.has-lamp" if prior else "score.has-clear", False), **slide)
        hazard = {field + ".clear-type": "HAZARD CLEAR"}
        if not prior:
            hazard["score.full-combo"] = False
        page.box(field + "-hazard-bg", "101318FF", left, 415, 142, 24, when=hazard, **slide)
        page.text(field + "-hazard", "HAZARD", left - 3, 411, 150, 32, size=26, align="centre", colour="FF7357FF",
                  when=hazard, **slide)
        # All eight small grades use white ink. Both counters stay blue.
        page.resource(field + "-rank", RESULT + "score_no_djlevel",
                      [({field + ".grade": grade}, [RESULT + "level_s_" + grade.lower()]) for grade in GRADES], nearest=True)
        page.image(field + "-level", field + "-rank", left, 475, 142, 40, fit=True,
                   when={"score.ruleset": "bms", ("best.exists" if prior else "score.has-grade"): True}, **slide)
        page.text(field + "-mania", "$" + field + ".grade", left, 475, 142, 40, size=40, align="centre",
                  when=MANIA, colour=WHITE if prior else CYAN, **slide)
        page.image(field + "-blank", field + "-rank", left + 29, 486, 80, 18,
                   when=("best.exists" if prior else "score.has-grade", False), **slide)
        page.digits(field + "-value", field + ".value", left, 551, 142, 24, numbers=figures, advance=36, **slide)
        miss = dict(numbers=figures, advance=36, **slide)
        if prior:
            page.digits("best-miss", "best.miss-count", left, 619, 142, 24, **miss)
        else:
            # A 33 guest had a numeric MC on ASSIST EASY alone. With AUTO SCRATCH the
            # 60% and 80% clears and a completed failure kept the dash even with MC data.
            assisted = ["ASSIST EASY CLEAR", "NORMAL CLEAR", "FAILED"]
            auto = {"skin.choice": "iidx33", "score.auto-scratch": True}
            states = {"score-miss": {"score.auto-scratch": False},
                      "as-other": {"skin.choice": [key for key in page.frames if key != "iidx33"], "score.auto-scratch": True},
                      "as-no-lamp": {**auto, "score.has-clear": False},
                      "as-lamp": {**auto, "score.clear-type": [k for k in (*LAMPS, "HAZARD CLEAR") if k not in assisted]}}
            for name, condition in states.items():
                page.digits(name, "score.miss-count", left, 619, 142, 24, when=condition, **miss)
            page.image("as-none", "no", left + 29, 623, 80, 17,
                       when={**auto, "score.clear-type": assisted, "score.has-miss-count": True}, **slide)
        page.image(field + "-miss-none", "no", left + 29, 623, 80, 17,
                   when=("best.has-miss-count" if prior else "score.has-miss-count", False), **slide)
    page.movie("clear_fullcombo", x=365, y=416, when=("score.full-combo", True), **slide)
    page.image("old-score-none", "no", 235, 555, 80, 17, when=("best.exists", False), **slide)
    for row, flag in enumerate(("improved-lamp", "improved-grade", "improved", "improved-miss-count")):
        page.movie("newrecord", instance=None if row == 2 else f"newrecord_{row}", x=508, y=397 + 68 * row, other=1858,
                   when=("best." + flag, True))
    names = {"a": 146, "aa": 162, "aaa": 176, "next": 184}
    page.resource("pacemaker", "ldj/1/result_j/sg_fno",
                  [({"target.kind": key}, [RESULT + "sg_pacemaker_" + key]) for key in names] +
                  [({"target.kind": "floor-percent"}, [RESULT + "sg_pacemaker"])])
    page.image("no-target", "pacemaker", 39, 685, 180, 28, when=("target.enabled", False), **legends)
    # The eight target-off records agree on the orange stroke inside
    # the outlined dash, including 2P, DP and assisted results.
    no_target = ("target.available", False)
    page.image("no-delta", "no", 395, 690.5, 80, 17, when=no_target, colour="FFC479FF", **slide)
    page.box("target-dash", "E6B16FFF", 398, 697.5, 73, 3, when=no_target, **slide)
    for key, width in names.items():
        page.image("pm-" + key, "pacemaker", 39, 685, width, 27, when=("target.kind", key), **legends)
    percent = ("target.kind", "floor-percent")
    page.image("pm-percent", "pacemaker", 39, 685, 126, 27, when=percent, **legends)
    page.text("target-percent", "$target.percent", 165, 680, 90, 38, size=28, align="right", font="inter",
              when=percent, colour="FFAA16FF", **legends)
    for key in ("maximum", "personal-best", "unavailable"):
        page.text("target-" + key, "$target.label", 39, 680, 288, 38, size=24, font="venera",
                  when=("target.kind", key), colour="FFB049FF", **legends)
    target = page.numbers_from("pm", RESULT + "score{}_target")
    # The 33 panel keeps the target in orange and the signed gap on a second
    # line. Each glyph's advance is independent of its transparent margin.
    positive = {"target.sign": "+"}
    gap = [page.resource(f"gap-{i}", RESULT + f"ranking_sabun{i}",
                         [(positive, [RESULT + f"ranking_sabun_w{i}"])], nearest=True) for i in range(10)]
    sign = page.resource("gap-sign", RESULT + "ranking_sabun_minus", [(positive, [RESULT + "ranking_sabun_plus_w"])], nearest=True)
    page.digits("target-value", "target.value", 368, 687, 142, 24, numbers=target, advance=36, **slide)
    page.image("sign", sign, 430, 716, 18, 16, when=("target.available", True), **slide)
    page.digits("difference", "target.distance", 446, 716, 66, 16, numbers=gap, minimumDigits=4, advance=16, **slide)


def lightning_counts(page):
    figures = page.numbers_from("j", RESULT + "result_judge_num{}")
    page.image("pie-rim", RESULT + "usr_circle_graph", 52, 744, 202, 202, other=1395, entrance="circle")
    page.add("judgement-chart", "pie", 59, 751, 188, 188, other=1402, entrance="circle",
             colours={"hit.perfect": "00B4FFFF", "hit.great": "FFFF00FF", "hit.good": "FFCA00FF",
                      "hit.meh": "FF822FFF", "hit.miss": "FF0505FF"})
    for index in (1, 2):
        page.movie(f"graph_pos_{index}p", when={"skin.p2": index == 2, "score.ruleset": "bms"})
    # mania has a sixth row and a different middle judgement order.
    page.image("shine", page.original(RESULT + "circle_graph_ref"), 52, 744, 202, 202, when=MANIA, other=1395, entrance="circle")
    page.image("legend", page.original(RESULT + "circle_graph_bg"), 247, 744, 300, 220, when=MANIA, other=1596, entrance="circle")
    for index, field in enumerate(("hit.perfect", "hit.great", "hit.good", "hit.meh", "score.poor")):
        page.digits(f"count-{index}", field, 390, 786 + 28 * index, 112, 20, numbers=figures,
                    when=BMS, other=1739, entrance="counts")
    for index, hit in enumerate(("perfect", "great", "good", "ok", "meh", "miss")):
        y = 767 + 27 * index
        page.text("label-" + hit, "$hit." + hit + ".label", 277, y, 123, 26, size=24, when=MANIA,
                  colour=JUDGE_COLOURS[JUDGES.index(hit)], other=1626, entrance="counts")
        page.digits("hit-" + hit, "hit." + hit, 390, y + 2, 112, 20, numbers=figures,
                    when=MANIA, other=1739, entrance="counts")
    page.image("cb", RESULT + "waku_combobreak", 315, 971, 230, 40, other=1665, entrance="slide",
               when={"score.has-combo-break": True, "score.ruleset": "bms"})
    page.digits("breaks", "score.combo-break-notes", 421, 979, 112, 20, numbers=figures, other=1771,
                entrance="breaks", when={"score.has-combo-break": True, "score.ruleset": "bms"})
    page.text("combo", "MAX COMBO", 308, 975, 166, 28, size=24, other=1658, when=MANIA, entrance="slide")
    page.digits("combo-value", "score.max-combo", 427, 979, 112, 20, numbers=figures,
                other=1777, when=MANIA, entrance="breaks")

    timing = page.numbers_from("f", RESULT + "fs_num_{}")
    dead = page.numbers_from("d", RESULT + "dead_{}")
    for index in (1, 2):
        page.movie(f"fast_slow_{index}p", when={"skin.p2": index == 2, "score.has-timing": True})
        page.movie(f"deadpoint_{index}p", when={"skin.p2": index == 2, "score.has-death": True})
    for metric, y in [("fast", 977), ("slow", 993)]:
        page.digits(metric, "score." + metric, 104, y, 69, 16, numbers=timing, advance=17, other=1448, entrance="timing")
        page.add("timing-bar", "bar-" + metric, 176, y + 2, 100, 12, source="score." + metric,
                 resource=page.resource("bar-" + metric, RESULT + "bar_" + metric), fullAtNoteRatio=0.5, other=1520, entrance="timing")
    page.digits("note", "score.dead-note", 692, 311, 72, 16, numbers=dead, minimumDigits=4, other=1264, entrance="dead")
    page.digits("measure", "score.dead-measure", 692, 329, 72, 16, numbers=dead, minimumDigits=4, other=1264, entrance="measure")
    page.image("no-measure", "no", 692, 329, 72, 15, when={"score.has-death": True, "score.has-dead-measure": False},
               other=1264, entrance="measure")


def lightning(page, gallery):
    expected = {f"iidx{i}" for i in range(27, 34)} | {"bpl-" + t for t in TEAMS}
    if set(page.frames) != expected:
        raise ValueError("This revision does not have the supported Lightning catalog.")
    policies = {key: key for key in ("none", "maximum", "personal-best", "aaa", "aa", "a", "next")}
    policies["percentage"] = "floor-percent"
    page.document["scoreTarget"] = dict(option="graph-target", visibleOption="graph-visible", fallbackOption="graph-sub-target",
                                         percentOption="pacemaker-percent", policies=policies)
    lightning_art(page, gallery)
    lightning_score(page)
    lightning_counts(page)
    page.movie("musicinfo_sp")
    page.movie("diff_sp")
    # Keep the guest title legible over both the bright illustration and the regular motion background.
    others = frame([f for f in page.frames if f != "iidx33"])
    page.text("title", "$beatmap.title", 580, 956, 760, 39, size=36, align="centre", entrance="title", when=others)
    page.text("artist", "$beatmap.artist", 620, 992, 680, 34, size=31, align="centre", entrance="title", when=others)
    for index, (dx, dy) in enumerate(((-1.5, 0), (1.5, 0), (0, -1.5), (0, 1.5), (0, 0))):
        page.text(f"title33-{index}", "$beatmap.title", 580 + dx, 954 + dy, 760, 39, size=33, align="centre",
                  entrance="title", font="inter", colour="090B0EFF" if dx or dy else "BBBBBBFF", when=frame("iidx33"))
    page.text("artist33", "$beatmap.artist", 620, 990, 680, 34, size=32, align="centre", font="inter",
              entrance="title", when=frame("iidx33"))
    # Exact chart names only. Never infer a level from star difficulty or a song name.
    labels = {}
    for name, levels in (("BEGINNER", range(1, 4)), ("NORMAL", range(1, 13)), ("HYPER", range(1, 13)),
                         ("ANOTHER", range(1, 13)), ("LEGGENDARIA", range(9, 13))):
        base = RESULT + "diff_" + name.lower()
        versions = {f"{name} {level}": RESULT + f"diff_{name[0].lower()}{level:02}" for level in levels}
        # Animated backgrounds need texture slots. Gallery editions instead
        # reserve their alternative-file budget for the illustration pools.
        group = not gallery and name != "LEGGENDARIA" and name != "ANOTHER"
        variants = [({"beatmap.version": text}, [source]) for text, source in versions.items()] if group else []
        labels[name] = page.resource("diff-" + name.lower(), base, variants)
        for text, source in versions.items():
            labels[text] = labels[name] if group else page.resource("diff-" + source[-3:], source)
    page.text("diff", "$beatmap.version", 719, 1033, 200, 28, size=25, align="centre", entrance="difficulty", images=labels)
    page.resource("play", RESULT + "diff_sp", [({"score.double": True}, [RESULT + "diff_dp"])])
    page.image("play", "play", 920, 1030, 80, 50, entrance="play", when=BMS)
    page.text("keys", "$score.keys", 920, 1032, 80, 36, size=33, align="centre", when=MANIA, entrance="play")
    page.digits("notes", "score.notes", 1001, 1037, 85, 20, minimumDigits=4, advance=21, entrance="notes",
                numbers=page.numbers_from("n", RESULT + "notes_n{:02}"))
    for movie, condition in (("failed", {"score.cleared": False}),
                             ("clear", {"score.cleared": True, "score.full-combo": False}),
                             ("fullcombo", {"score.full-combo": True})):
        page.movie("header_" + movie, when=condition)
    # The 33 guest captures show the same attenuation on the artwork, regular
    # motion backgrounds and counters. Keep this off the native OMS footer.
    page.box("shade-33", "00000010", 0, 0, 1920, 1080, when=frame("iidx33"))


# These are source identities, not claims about the original games' result screens.
# The 26 ARC SCORE and 22 CUSTOM selections retain their supplying bank.
# Triptychs use the original sizes and aspect ratios of three different covers.
ARC = {"03": (159, 4, 39), "08": (112, 2, 125), "12": (154, 3, 162),
       "14": (28, 7, 38), "16": (18, 17, 19), "17": (23, 12, 160),
       "19": (32, 37, 36)}
PRESENT, FUTURE = "source22-gmframe0-00", "source22-gmframe0-01"
TRICORO, SPADA = "source20-gmframe0", "source21-gmframe0"
PENDUAL = [PRESENT, FUTURE, "source22-gmframe8", "source22-gmframe9", "source22-gmframe10"]


def standard_art(page, references):
    # Source banks are the same as the gameplay choices. A CUSTOM or ARC
    # SCORE frame is an arrangement from its supplying revision.
    custom8, custom9, custom10 = PENDUAL[2:]
    designs = {
        TRICORO: ("20/title/c_bg2", "20/title/logo"),
        SPADA: ("21/title/title_bg01", "21/title/t_spada"),
        PRESENT: ("22/title/bg_00_polygon", "22/common/inyo_parts01"),
        FUTURE: ("22/title/bg", "22/common/inyo_parts01"),
        custom8: ("22/gmframe8/center_frame", lane(22, 58)),
        custom9: ("22/gmframe9/center_frame", lane(22, 40)),
        custom10: ("22/gmframe10/center_frame", "22/gmframe10/dp_top"),
        "iidx21": ("26/gmframe21/center_frame_bg", lane(26, 78)),
        "iidx23": ("24/title/title_bg01", "24/title/logo_full"),
        "iidx24": ("24/0/title/mesh_bg_boke", "24/0/title/24logo_full"),
        "iidx25": ("26/1/basic_frame/bg_area_dot", "26/1/basic_frame/main_frame03"),
        "iidx26": ("26/0/common/dl_gra_white", "26/0/common/dl_shield_delta04"),
    }
    for generation, (_, centre, _) in ARC.items():
        designs["iidx" + generation] = (f"26/gmframe{generation}/main{generation}_dp", lane(26, centre))
    page.box("back", "0C0E17FF", 0, 0, 1280, 720)
    page.themed("world", {choice: row[0] for choice, row in designs.items()})
    page.themed("crest", {choice: row[1] for choice, row in designs.items()})
    page.image("surface", "world", 0, 0, 1280, 720)
    from omni_standard_panel import lower_deck

    # Only the decorative children of these source timelines are present.
    # Transitions remain native to the supplying generation. The choice of
    # when to play them on this page belongs to OMS.
    def movie(bank, title, choice, clear_only=False, *, overlay=None):
        condition = frame(choice)
        if clear_only:
            condition["score.cleared"] = True
        page.movie(title, bank=bank, cover=True, when=condition, overlay=overlay)

    movie(22, "present", PRESENT, references)
    movie(23, "rail", "iidx23")
    # Fade the hard lower edges of the short title backgrounds before
    # drawing the full-stage layers, including CANNON BALLERS' bottom wing.
    lower_deck(page)
    movie(20, "rings", TRICORO)
    movie(21, "sparks", SPADA, references)
    movie(22, "future", FUTURE, references, overlay="rays")
    movie(24, "ink", "iidx24", clear_only=True)
    movie(25, "wind", "iidx25", overlay="engine")
    movie(26, "delta", "iidx26", references, overlay="frame")
    page.box("shade", "02051056", 0, 0, 1280, 720)
    page.box("warning", "781D202F", 0, 0, 1280, 720, when=("score.cleared", False))

    # The 24 reference retains the large four-point crest, fine mesh and
    # two-line emblem in the centre even with a single active player.
    shinobi = frame("iidx24")
    dark = [SPADA, *PENDUAL, "iidx24", "iidx26"] if references else ["iidx24"]
    page.box("red", "0F0609FF", 0, 0, 1280, 720, when={"skin.choice": dark, "score.cleared": False})
    page.box("blue", "2048758A", 0, 0, 1280, 720, when={**shinobi, "score.cleared": True})
    page.image("mesh", "24/0/common/dlbg_mesh", 0, 0, 1280, 720, opacity=0.13, when={**shinobi, "score.cleared": True})
    page.image("shuriken", "24/0/title/title_syuriken", 376, 61, 528, 528, opacity=0.42, when=shinobi)
    page.image("mon", "24/0/basic_frame/header_shinobi_mark", 590, 441, 100, 94, fit=True,
               colour="FFD79FFF", when=shinobi, entrance="hero")
    page.image("word", "24/0/common/dlbg_txt_sinobuz", 535, 543, 210, 14, fit=True, when=shinobi)
    page.image("subtitle", "24/0/title/txt_shinobi_style", 570, 557, 140, 19, fit=True, when=shinobi)
    for side, x, index, player in (("left", 394, 0, "1p"), ("right", 741, 2, "2p")):
        flanks = {"iidx" + gen: lane(26, artwork[index]) for gen, artwork in ARC.items()}
        flanks[custom8] = "22/gmframe8/sp_frame_" + player
        flanks[custom10] = "22/gmframe10/dp_sword_" + side[0]
        flanks["iidx21"] = "26/gmframe21/dp_sword_" + side[0]
        page.resource(side, flanks["iidx03"], [(frame(k), [v]) for k, v in flanks.items() if k != "iidx03"])
        # Both sets of covers fit by width. Keep the common centre and
        # the taller CUSTOM aperture instead of duplicating the entrance.
        page.image(side + "-arc", side, x, 156, 145, 374, fit=True, opacity=0.82,
                   when=frame(["iidx" + gen for gen in ARC] + [custom8]), entrance="hero")
    page.image("motor-l", "26/1/basic_frame/engine_parts_01", 355, 136, 436, 246, when=frame("iidx25"))
    page.image("motor-r", "26/1/basic_frame/engine_parts_02", 409, 350, 650, 222, when=frame("iidx25"))
    rootage = frame("iidx26")
    if references:
        rootage["score.cleared"] = True
    page.image("grid", "26/0/basic_frame/grid_delta", 0, 447, 1280, 202, when=rootage)
    page.image("arch", "26/0/basic_frame/ev2_frame01_parts1", 0, 103, 1280, 302, when=rootage)
    for side, key, colour in (("p", PRESENT, "FFE79BFF"), ("f", FUTURE, "FF427DFF")):
        for i, (name, size) in enumerate([("cps_gear01", 510), ("inyo_parts05", 478), ("inyo_parts04", 420)]):
            if key == PRESENT:
                page.resource(name, "22/common/" + name)
            page.image(f"ring-{side}-{i}", name, 640 - size // 2, 343 - size // 2, size, size, when=frame(key), colour=colour)
    page.image("halo", "22/gmframe9/playm_ring01", 405, 108, 470, 470, fit=True, when=frame(custom9))
    page.image("root-lens", "26/0/common/ex_orb_glow02", 403, 106, 474, 474, when=frame("iidx26"))
    page.image("crest-art", "crest", 405, 134, 470, 359, fit=True, entrance="hero")
    page.image("root-trim", "26/0/basic_frame/frame02_parts03", 399, 418, 482, 100, when=frame("iidx26"))
    page.image("root-light", "26/0/common/ex_orb_light02", 402, 360, 474, 180, fit=True, when=frame("iidx26"))
    for side, x in (("left", 401), ("right", 785)):
        page.image(side + "-blade", side, x, 111, 94, 464, fit=True, when=frame([custom10, "iidx21"]))
    page.image("hilt", "22/gmframe10/gear_turn", 519, 228, 242, 242, fit=True, when=frame(custom10))


def standard_legend(page, use_tabs):
    if not use_tabs:
        page.resource("pb", "24/0/graph/gr_score_tag_1")
        page.resource("now", "24/0/graph/gr_score_tag_0")
    for right in (False, True):
        prefix = "r" if right else "l"
        if not use_tabs:
            for n, (button, legend) in enumerate([("pb", "BEST SCORE"), ("now", "SCORE")]):
                x = (903 if right else 180) + 104 * n
                page.image(f"{prefix}-{button}", button, x, 235, 94, 19, entrance="plate")
                page.text(f"{prefix}-{button}-text", legend, x, 235, 94, 19, size=12, align="centre",
                          font="inter", entrance="plate")
        for i, label in enumerate(("CLEAR TYPE", "DJ LEVEL", "EX SCORE", "MISS COUNT")):
            if use_tabs and i in (0, 3):
                continue  # Printed on both of the shared trays.
            kw = dict(size=20, align="right" if right else "left", font="inter", colour="DEDCDBFF", entrance="plate")
            rect = (1109 if right else 40, 257 + 35 * i, 130, 33)
            page.text(f"{prefix}-s{i}", label, *rect, **kw, when=BMS if i in (1, 2) else None)
        rows = ("GREAT", "GREAT", "GOOD", "BAD", "POOR", "COMBO BREAK", "FAST", "SLOW")
        for i, label in enumerate(rows):
            if use_tabs and i >= 6:
                continue  # FAST and SLOW are common to both rulesets.
            yy = (438, 466, 494, 522, 550, 583, 618, 646)[i]
            kw = dict(size=18 if i == 5 else 20, align="right" if right else "left", font="inter",
                      colour="CAF1FFFF" if i == 0 else "DEDCDBFF", entrance="plate")
            rect = (1102 if right else 40, yy - 1, 137, 27)
            if i != 5:
                label = " ".join(label)
            page.text(f"{prefix}-j{i}", label, *rect, when=BMS if i < 6 else None, **kw)


def mania_legend(page):
    # The Japanese and early trays already supply the shared names. These
    # labels go over the blank cells and retain mania's own six judgements.
    for prefix, right in (("l", False), ("r", True)):
        kw = dict(align="right" if right else "left", font="inter", entrance="plate", when=MANIA)
        for i, name in enumerate(("RANK", "SCORE"), 1):
            page.text(f"{prefix}-alt-{i}", name, 1109 if right else 40, 257 + 35 * i, 130, 33,
                      size=19, colour="DEDCDBFF", **kw)
        for i, name in enumerate(("perfect", "great", "good", "ok", "meh", "miss")):
            yy = (438, 466, 494, 522, 550, 583)[i]
            page.text(f"{prefix}-note-{i}", "$hit." + name + ".label", 1102 if right else 40, yy - 1, 137, 27,
                      size=14 if i == 0 else 16, colour="CAF1FFFF" if i == 0 else "DEDCDBFF", **kw)


# A level is present only for a recognised BMS chart. Preserve the neutral
# blue for Insane, which has no exact match on the retained scorecards.
LEVELS = (("level", ["Normal", "Insane"], CYAN), ("lb", "Beginner", "B8F04BFF"),
          ("lh", "Hyper", "FFDC5CFF"), ("la", "Another", "FF5C5CFF"))


def standard_score(page, reference):
    import omni_standard_panel as panel

    # PF and speed digits, unlike the round graph font, retain their dark
    # outlines. The shared glyphs are byte-identical in all five banks.
    # The primary counter IDs 0..9 recur across every score and judgement row.
    page.numbers = page.numbers_from("", "24/0/gameparts/playm_spd_{:02}")
    panel.frame(page, use_tabs=reference is not None)
    standard_legend(page, use_tabs=reference is not None)
    if reference is not None:
        choices = {20: [TRICORO], 21: [SPADA], 22: PENDUAL, 24: ["iidx24"], 26: ["iidx26"]}
        mode, first_stage = panel.guest_panels(page, reference, choices)
        page.box("target-shelf", "140E12DA", 394, 402, 134, 31, other=751,
                 when={"skin.choice": [SPADA, *PENDUAL], "score.ruleset": "bms", "target.available": True}, entrance="figures")
        counter = dict(when={"skin.choice": [TRICORO, SPADA, *PENDUAL], "score.ruleset": "bms"}, entrance="figures")
        page.digits("target-amount", "target.value", 292, 409, 80, 17, minimumDigits=4, other=904, colour=CYAN, **counter)
        # The observed minus and the tied +0000 share a red counter.
        page.text("sign", "$target.sign", 407, 403, 20, 29, size=24, align="centre", font="venera", other=764,
                  colour="FF665CFF", **counter)
        page.digits("gap", "target.distance", 428, 409, 80, 17, minimumDigits=4, other=785, colour="FF665CFF", **counter)
        # The two arcade counters have no exact equivalent in a solo OMS score.
        for i, x in enumerate((97, 255)):
            page.box(f"total-{i}", "AAA8A9FF", x, 582, 74, 2, other=x + 853, when=frame(TRICORO), entrance="figures")
    mania_legend(page)
    if reference is not None:
        # The 20 aperture is nearly opaque. Later normal gauges reveal
        # much more of the cabinet plate below the live trace.
        page.box("field20", "15431BB0", 60, 73, 305, 134, other=915, entrance="plate",
                 when={"skin.choice": TRICORO, "score.gauge-threshold": "80%"})
    graph = dict(other=898, entrance="plate")
    for n, (threshold, y) in enumerate([("80%", 85), ("75%", 93), ("60%", 118)]):
        page.box(f"top-{n}", "540B04C4", 38, 49, 344, y - 49, **graph, when=("score.gauge-threshold", threshold))
        green = "084C2359" if reference is not None and threshold == "80%" else "0E431BB0"
        page.box(f"bottom-{n}", green, 38, y, 344, 220 - y, **graph, when=("score.gauge-threshold", threshold))
        page.box(f"border-{n}", "D7DAE280", 38, y, 344, 1, **graph, when=("score.gauge-threshold", threshold))
    page.box("hard", "700D09B0", 38, 49, 344, 171, **graph, when=("score.gauge-threshold", "0%"))
    page.add("health-graph", "history", 38, 49, 344, 171, other=898, colour="39EE20FF",
             aboveThresholdColour="FF201AFF", gaugeColours={"HARD": "FF201AFF", "EX-HARD": "FFF520FF"}, entrance="grade")
    for grade in GRADES:
        panel.grade_matrix(page, grade)
    if reference is not None:
        # The retained grade F has its own gradient. For the other blade
        # shapes use the same bank's STAGE FAILED and READY alphabets.
        panel.spada_grade_f(page, SPADA)
        face = "21/gameparts/txt_stage_failed_"
        token = page.resource("blade", face + "a", [({"score.grade": l.upper()}, [face + l]) for l in "de"])
        for i, grades in enumerate((["D", "E", "A", "AA", "AAA"], ["AA", "AAA"], ["AAA"])):
            # Only the middle 64 x 80 cells of these 120 x 120 glyphs carry ink.
            x = 41 + i * 108
            page.image(f"blade-{i}", token, x, 17, 110, 144, other=x + 860, crop=[.24, .175, .54, .67],
                       colour="12EBFFFF", entrance="grade",
                       when={"skin.choice": SPADA, "score.ruleset": "bms", "score.grade": grades})
        other = page.resource("ready", "21/gameparts/ready_font_b",
                              [({"score.grade": "C"}, ["21/gameparts/ready_font_c"])])
        page.image("blade-bc", other, 47, 27, 108, 123, other=907, colour="12EBFFFF", entrance="grade",
                   when={"skin.choice": SPADA, "score.ruleset": "bms", "score.grade": ["B", "C"]})
    page.text("mania-rank", "$score.grade", 75, 65, 276, 116, size=104, align="left", font="venera",
              colour=CYAN, other=935, when=MANIA, entrance="grade")
    panel.chart_strip(page)
    round_digits = None
    if reference is not None:
        panel.readouts(page, SPADA, PENDUAL, mode)
        # The graph alphabet is rounder than the thin EX counters. All ten
        # digits are byte-identical across the five retained banks.
        round_digits = page.numbers_from("d", "21/graph/gr_sco_{:02}")
    page.text("keys", "$score.keys", 46, 196, 34, 19, size=16, align="centre", other=980, entrance="plate", font="venera", when=MANIA)
    labels = {}
    for name in ("beginner", "normal", "hyper", "another"):
        # Use the light, narrow face inside the SPADA/PENDUAL outline.
        # The pale SINOBUZ strip needs the darker outline seen on tricoro.
        base = "26/gmframe03/playm_" if name in ("beginner", "normal") else "24/0/common/bingo_diff_"
        if name == "beginner":
            variants = [(frame(PENDUAL[2:4]), ["22/gmframe8/playm_beginner"])]
        else:
            choices = [TRICORO, "iidx24"] if name == "normal" else TRICORO
            variants = [(frame(choices), ["20/gameparts/playm_" + name])]
        labels[name] = page.resource("t" + name[0], base + name, variants)
    page.text("diff", "$beatmap.difficulty", 76, 196, 80, 20, size=17, other=1010, entrance="plate", font="inter", images=labels)
    for key, tier, ink in LEVELS:
        page.digits(key, "beatmap.level", 154, 198, 18, 15, numbers=round_digits, other=1088, colour=ink,
                    when=("beatmap.difficulty", tier), entrance="plate")
    if reference is not None:
        # Keep the chart level to the right of the printed word live.
        page.image("normal20", "reference-right", 520, 637, 193, 27, entrance="plate",
                   crop=[520 / 1280, round(637 / 720, 6), 193 / 1280, 27 / 720],
                   when={"skin.choice": TRICORO, "score.ruleset": "bms", "beatmap.difficulty": "Normal"})
        # The two PENDUAL CUSTOM captures show 易 in place of a number.
        # Exact version matching excludes "Beginner 1" and other rated charts.
        page.image("easy", "reference-right", 169, 195, 25, 21, other=1085, entrance="plate",
                   crop=[169 / 1280, round(194 / 720, 6), 25 / 1280, round(21 / 720, 6)],
                   when={"skin.choice": PENDUAL[2:4], "beatmap.version": "Beginner", "score.ruleset": "bms"})
    page.digits("notes", "score.notes", 181, 198, 56, 15, numbers=round_digits, minimumDigits=4, other=1115, entrance="plate")
    panel.notes(page)

    states = {"ascr_clear": "ASSIST EASY CLEAR", "easyc": "EASY CLEAR", "clear": ["NORMAL CLEAR", "CLEAR"], "hdcle": "HARD CLEAR",
              "exhdcle": "EX-HARD CLEAR", "fcb": "FULL COMBO", "fcw": "PERFECT", "faile": "FAILED"}
    for field, x in (("best", 183), ("score", 293)):
        prior = field == "best"
        hue = "F8FDFFFF" if prior else "23DDFFFF"
        kw = dict(other=x + 720, entrance="figures")
        # Select a blank plate for HAZARD. Never draw the NO PLAY legend
        # behind this live value, even during the entrance fade.
        variants = [({field + ".clear-type": value}, ["24/0/common/bingo_w_" + stem]) for stem, value in states.items()]
        variants.append(({field + ".clear-type": "HAZARD CLEAR"}, ["24/0/common/sys_kuro"]))
        lamp = page.resource(field[0] + "l", "24/0/common/bingo_w_noplay", variants)
        page.image(field + "-lamp", lamp, x, 265, 82, 17, when=("best.has-lamp" if prior else "score.has-clear", True), **kw)
        page.text(field + "-hazard", "HAZARD", x, 263, 82, 21, size=16, font="inter", align="centre", colour="FF7357FF",
                  when=(field + ".clear-type", "HAZARD CLEAR"), **kw)
        page.text(field + "-letter", "$" + field + ".grade", x, 296, 82, 25, size=23, font="inter", align="centre", colour=hue, **kw)
        page.digits(field + "-score", field + ".value", x, 334, 82, 18, minimumDigits=4, colour=hue, **kw)
        page.digits(field + "-mc", field + ".miss-count", x, 369, 82, 18, minimumDigits=4, colour=hue, **kw)
        for i, flag in enumerate((("best.has-lamp", "best.exists", "best.exists", "best.has-miss-count") if prior else
                                  ("score.has-clear", "score.has-grade", None, "score.has-miss-count"))):
            if flag:
                page.box(f"{field}-dash-{i}", "10D9F4FF", x + 4, 271 + i * 35, 74, 3, when=(flag, False), other=x + 724, entrance="figures")

    if reference is not None:
        # The taller tricoro glyph sits above CLEAR TYPE.
        page.image("f20", "reference-right", 227, 247, 40, 33, other=1080, entrance="figures",
                   crop=[227 / 1280, round(247 / 720, 6), 40 / 1280, round(33 / 720, 6)],
                   when={"skin.choice": TRICORO, "score.ruleset": "bms", "score.grade": "F"})
        # The same small F appears on three captured trays. Its dark edge
        # covers the text glyph only for the observed BMS grade and frames.
        # Use the field in the original left player's column on either side.
        for y, frames in ((263, SPADA), (296, [*PENDUAL, "iidx24"])):
            page.image(f"f{y}", "reference-right", 321, y, 24, 25, other=1041, entrance="figures",
                       crop=[321 / 1280, round(y / 720, 6), 24 / 1280, round(25 / 720, 6)],
                       when={"skin.choice": frames, "score.ruleset": "bms", "score.grade": "F"})

    page.text("graph-mode", "グラフ表示なし", 41, 403, 160, 29, size=24, font="inter", other=1080, p2Align="right",
              when=("target.enabled", False), entrance="figures")
    page.text("target", "$target.label", 41, 403, 219, 29, size=23, font="inter", other=1021, p2Align="right",
              colour="FFB654FF", entrance="figures")
    page.text("difference", "$target.difference", 266, 403, 108, 29, size=20, font="venera",
              align="centre", other=893, colour=CYAN, entrance="figures")
    page.box("delta", CYAN, 295, 417, 74, 3, other=905, entrance="figures", when=("target.available", False))
    for i, (source, mania) in enumerate([("hit.perfect", None), ("hit.great", None), ("hit.good", None),
                                        ("hit.meh", "hit.ok"), ("score.poor", "hit.meh"), ("score.combo-break-notes", "hit.miss"),
                                        ("score.fast", None), ("score.slow", None)]):
        rect = (184, (442, 470, 498, 526, 554, 588, 622, 650)[i], 80, 18)
        kw = dict(minimumDigits=4, colour=CYAN, other=1012, entrance="figures")
        when = {"score.ruleset": "bms", "score.has-combo-break": True} if i == 5 else BMS if mania else None
        page.digits(f"j-{i}", source, *rect, when=when, **kw)
        if mania:
            page.digits(f"m-{i}", mania, *rect, when=MANIA, **kw)
        if reference is not None and i < 5:
            # The five tricoro counters are white and round. Keep the
            # judgement sources separate from mania's six live values.
            x = 63 + 62.5 * i
            page.digits(f"tri-j{i}", source, x, 527, 54, 14, numbers=round_digits, minimumDigits=4, other=x + 853,
                        when={"skin.choice": TRICORO, "score.ruleset": "bms"}, entrance="figures")

    if reference is not None:
        for offset, flag in enumerate(("best.exists", "best.has-miss-count")):
            page.box(f"tri-dash{offset}", "FF635FFF", 258, 360 + offset * 60, 74, 3, other=1111, entrance="figures",
                     when={"skin.choice": TRICORO, flag: False})
        # The original inactive trays contain no chart data. For early failure
        # keep only the fixed captions, with separate live note and bar fields.
        generic = ["iidx21", "iidx23", "iidx25", "iidx26", *("iidx" + n for n in ARC)]
        panel.death_labels(page, SPADA, PENDUAL, generic)
        for row, source in enumerate(("note", "measure")):
            page.digits("dead-" + source, "score.dead-" + source, 470, 187 + row * 18, 60, 14, minimumDigits=4,
                        numbers=round_digits, other=750, colour="FF302CFF", when=("score.has-death", True), entrance="figures")
            page.digits("gold-" + source, "score.dead-" + source, 468, 166 + row * 28, 64, 20, minimumDigits=4,
                        numbers=round_digits, other=748, colour="FFC114FF",
                        when={"skin.choice": PENDUAL, "score.has-death": True}, entrance="figures")
        panel.spada_fail(page, SPADA)
        panel.rootage_fail(page)
        standard_arrangements(page, mode, first_stage)


def standard_arrangements(page, mode, first_stage):
    # Keep all live values bound to the original elements. Only placement
    # changes. A hidden legend is supplied by a texture of the empty tray.
    elements = {e["id"]: e for e in page.elements}
    # The left/right score (s) and judgement (j) captions recur in four arrangements.
    replace_trays = {k: None for k in elements if k == "plates" or k.startswith(("l-s", "r-s", "l-j", "r-j"))}
    graph = [k for k in elements if k.startswith(("top-", "bottom-", "border-")) or k in ("hard", "history")]

    tri = {**replace_trays, "first": None if first_stage else [565, 1, 150, 21], "stage": None, "info": None,
           "notes": None, "style": None, "diff": [525, 638, 177, 25],
           **{key: [713, 643, 37, 16] for key, _, _ in LEVELS},
           "score-letter": [188, 247, 119, 32, 1041], "score-lamp": [165, 293, 96, 17, 1018],
           "score-hazard": [165, 291, 96, 21, 1018],
           "score-score": [207, 323, 80, 17, 1060], "best-score": [251, 353, 80, 17, 1104],
           "score-mc": [207, 383, 80, 17, 1060], "best-mc": [251, 413, 80, 17, 1104],
           "score-dash-0": [176, 300, 74, 2, 1029], "score-dash-1": [210, 263, 74, 2, 1063],
           "score-dash-3": [210, 390, 74, 2, 1063], "best-dash-2": None,
           "best-dash-3": None, "best-lamp": None, "best-letter": None,
           "best-hazard": None, "best-dash-0": None, "best-dash-1": None,
           "target-amount": [207, 443, 80, 17, 1060], "graph-mode": [161, 437, 186, 28, 1014],
           "target": None, "difference": None, "sign": [245, 467, 20, 28, 1098], "gap": [266, 473, 80, 17, 1119],
           "dead-note": None, "dead-measure": None,
           "delta": [257, 480, 74, 2, 1110], "j-5": None, "j-6": None, "j-7": None}
    for key in graph:
        e = elements[key]
        y = e["y"] - 12
        tri[key] = None if key == "bottom-0" else [60, y, 305, min(e["height"], 207 - y), 915]
    for grade in GRADES:
        tri["dj-" + grade.lower()] = [63, 116, 276, 94, 918] if grade == "F" else [64, 115, 276, 94, 919]
    for i in range(5):
        tri[f"j-{i}"] = None

    spada = replace_trays.copy()
    for key in elements:
        if key in graph or key.startswith(("best-", "score-")):
            e = elements[key]
            spada[key] = [e["x"], e["y"] - 33, e["width"], e["height"], e["p2X"]]
    # SPADA and PENDUAL put the note count on the inside of each aperture.
    def badges(dy):
        return {"info": None, "style": None if mode else [47, 198 + dy, 23, 14, 1209],
                "diff": [82, 196 + dy, 78, 17, 1120],
                **{key: [172, 197 + dy, 18, 15, 1089] for key, _, _ in LEVELS},
                "notes": [266, 198 + dy, 48, 13, 907]}

    spada.update(badges(-33))
    if not mode:
        spada["style-bg"] = [45, 162, 27, 19, 1207]
    spada.update({"badge-0": [44, 161, 333, 21], "badge-1": [902, 161, 333, 21], "dead-bg": [393, 104, 160, 89, 727]})

    spada.update({"dead-note": [466, 136, 80, 20, 734], "dead-measure": [466, 164, 80, 20, 734]})

    target = {"difference": None, "target": [41, 403, 231, 29, 1009]}
    spada.update(target)
    # Only the blade alphabet belongs in the SPADA graph.
    for grade in GRADES:
        spada["dj-" + grade.lower()] = None
    def mania_bounds(layout):
        # Drop overrides for BMS-only values, leaving the real mania totals.
        return {name: rect for name, rect in layout.items()
                if name != "difference" and elements[name].get("when", {}).get("score.ruleset") != "bms"
                and not name.startswith(("l-alt-", "r-alt-", "l-note-", "r-note-"))}

    six = mania_bounds(tri)
    six.update({"mania-rank": [66, 56, 276, 129, 920], "keys": [524, 641, 41, 20],
                "diff": [566, 638, 186, 24], **{key: None for key, _, _ in LEVELS}})
    jp = mania_bounds(spada)
    jp.update({"mania-rank": [75, 32, 276, 116, 935], "keys": [45, 162, 34, 19, 1202]})
    for side, offset in (("l", 0), ("r", 853)):
        for i, y, width in ((1, 248, 48), (2, 318, 60)):
            six[f"{side}-alt-{i}"] = [97 + offset - width // 2, y, width, 30 if i == 1 else 26]
            jp[f"{side}-alt-{i}"] = [40 if side == "l" else 1109, 224 + 35 * i, 130, 33]
        for i, width in enumerate((46, 38, 36, 24, 34, 34)):
            six[f"{side}-note-{i}"] = [round(83 + 313 * i / 6) + offset - width // 2, 505, width, 20]
    for i, name in enumerate(("j-0", "j-1", "j-2", "m-3", "m-4", "m-5")):
        x = round(60 + 313 * i / 6)
        six[name] = [x, 528, 46, 13, x + 853]

    page.document["arrangements"] = [
        {"when": {"skin.choice": TRICORO, "score.ruleset": "bms"}, "bounds": tri},
        {"when": {"skin.choice": SPADA, "score.ruleset": "bms"}, "bounds": spada},
        {"when": {"skin.choice": PENDUAL, "score.ruleset": "bms"}, "bounds": {**badges(0), **target, "dead-note": None, "dead-measure": None}},
        {"when": {"skin.choice": TRICORO, "score.ruleset": "mania"}, "bounds": six},
        {"when": {"skin.choice": SPADA, "score.ruleset": "mania"}, "bounds": jp},
    ]


def standard(page, reference=None):
    page.document.update(width=1280, height=720, scoreTarget=dict(
        option="graph-target", visibleOption="graph-visible", percentOption="graph-custom-percent",
        policies={"aaa": "aaa", "aa": "aa", "a": "a", "custom": "floor-percent", "next": "next-midpoint", "next-plus": "next-increment"}))
    # These are short OMS fades, not inferred Standard AFP timings.
    for key, delay, dy, length in [("plate", 0, -6, 14), ("figures", 8, 4, 9), ("grade", 14, -8, 12), ("hero", 10, 12, 18)]:
        page.add_entrance(key, [[0, 0, 0]] * delay +
                          [[0, round(dy * (1 - n / length) ** 2, 2), round(n / length, 3)] for n in range(length + 1)])
    standard_art(page, reference is not None)
    if reference is None:
        page.box("rail", "D5D4D692", 0, 52, 1280, 2)
    # Use the 1st-stage heading of each supplying frame, including the
    # distinct 23 and 25 namespaces in the 24 / 26 banks.
    stages = {TRICORO: "20", SPADA: "21", "iidx23": "24", "iidx24": "24/0", "iidx25": "26/1"}
    page.themed("first", {key: stages.get(key, "22" if key.startswith("source22-") else "26/0") + "/gameparts/playm_st_1st"
                          for key in page.frames})
    if reference is not None:
        from omni_standard_panel import tricoro_failure
        tricoro_failure(page, TRICORO)
    page.image("first", "first", 441, 18, 198, 34, fit=True)
    page.resource("kamon", "24/0/basic_frame/efp_kamon")
    for x in (400, 856):
        page.image("kamon-" + str(x), "kamon", x, 40, 24, 24, colour="FFC967FF", when=frame("iidx24"))
    page.text("stage", "R E S U L T", 635, 18, 196, 34, size=23, align="centre", font="venera")
    page.text("song", "$beatmap.title", 320, 680, 640, 29, size=23, align="centre", font="inter")
    standard_score(page, reference)
    # Share short entrance IDs across the many live tray fields so the
    # uncompressed page including both digit alphabets stays within 64 KiB.
    ids = {"figures": "f", "plate": "p", "grade": "g", "hero": "h"}
    for entry in page.document["entrances"]:
        entry["id"] = ids[entry["id"]]
    for item in page.elements:
        if "entrance" in item:
            item["entrance"] = ids[item["entrance"]]
        if item.get("align") == "left":
            del item["align"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--library", action="append", required=True, metavar="BANK=DIR")
    parser.add_argument("--references", type=Path, help="private inventory of the audited Standard guest captures")
    parser.add_argument("--motion", required=True, type=Path, help="projection from omni_result_motion.py or omni_standard_motion.py")
    parser.add_argument("--gallery", type=int, default=0, choices=range(6), help="0 for regular play, 1–5 for Lightning illustration sets")
    args = parser.parse_args()
    with ZipFile(args.input) as parent:
        manifest = json.loads(parent.read("gameplay-skin.json"))
        modules = json.loads(parent.read(manifest["contentCatalog"]))["modules"]
        frames = {item["value"]: item["label"] for item in next(m for m in modules if m["id"] == "frame")["choices"]}
        page = Scorecard(Sources(args.library), frames)
        page.prepare_motion(args.motion)
        if "iidx33" in frames:
            if args.references is not None:
                parser.error("Standard references cannot be used for Lightning")
            lightning(page, args.gallery)
        elif args.gallery == 0:
            standard(page, args.references)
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
                              clips={k: sha256(v).hexdigest() for k, v in page.files.items() if k.endswith(".json.br")},
                              gallery=args.gallery), ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
