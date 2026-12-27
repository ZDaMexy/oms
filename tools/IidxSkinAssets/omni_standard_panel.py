"""OMS-authored, data-free Standard panel geometry for missing result archives.

The layouts use measurements from retained guest references. Optional texture
windows select only empty trays and decoration. The motion here is authored
for OMS. The recovered source clips are built in omni_standard_motion.py.
"""

from collections import defaultdict
import json


class Surface:
    def __init__(self, width, height):
        self.width, self.height = width, height
        self.rectangles = defaultdict(list)

    def rect(self, colour, x, y, w, h):
        self.rectangles[colour].append((x, y, w, h))

    def meshes(self):
        geometries = []
        for colour, boxes in self.rectangles.items():
            vertices, triangles = [], []
            for left, top, width, height in boxes:
                base = len(vertices)
                for u, v in [(0, 0), (1, 0), (0, 1), (1, 1)]:
                    vertices.append([left + width * u, top + height * v, 0, u, v])
                triangles.extend(base + i for i in (0, 1, 2, 2, 1, 3))
            geometries.append(dict(resource=None, vertices=vertices, triangles=triangles,
                                   colour=[v / 255 for v in bytes.fromhex(colour)]))
        return geometries

    def publish(self, page, name, x=0, y=0, **kwargs):
        publish(page, name, self.width, self.height, self.meshes(), [], x, y, **kwargs)


def publish(page, name, width, height, geometries, textures, x=0, y=0, *, opacity_frames=(), animate=None, **kwargs):
    import brotli
    clip = {"contract": "oms-gameplay-recorded-animation.v1", "width": width, "height": height,
            "fps": 60, "trigger": "gameplay.attach", "loop": True,
            "geometries": geometries,
            "nodes": [{"parent": -1, "geometry": i, "blend": "normal"} for i in range(len(geometries))],
            "states": [{"matrix": [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], "origin": [0, 0, 0], "projection": "affine",
                        "multiply": [1, 1, 1, 1], "add": [0, 0, 0, 0], "hsl": [0, 0, 0], "mask": None, "colourMatrix": None}],
            "frames": [{"nodes": [[i, 0] for i in range(len(geometries))], "camera": None}, {"nodes": [], "camera": None}]}
    if opacity_frames:
        # Only the top layer is transient. Hold the empty stage after it
        # fades away. The last frame is the mandatory empty terminator.
        clip["loopStartFrame"] = len(opacity_frames)
        state = clip["states"][0]
        clip["states"].extend(dict(state, multiply=[1, 1, 1, alpha]) for alpha in opacity_frames)
        static = clip["frames"][0]["nodes"][:-1]
        clip["frames"][:-1] = [dict(nodes=static + [[len(static), n + 1]], camera=None)
                               for n in range(len(opacity_frames))] + [dict(nodes=static, camera=None)]
    if animate:
        animate(clip)
    path = f"results/{name}.json.br"
    page.files[path] = brotli.compress(json.dumps(clip, separators=(",", ":")).encode(), quality=5)
    page.add("animation", name, x, y, width, height, path=path, textures=textures, **kwargs)


def lower_deck(page):
    # The retained backgrounds have different heights. Fade out before
    # PENDUAL's first hard edge, including the old gameplay gauge panel.
    deck = Surface(1280, 720)
    # Repeat the same steps on all three edges so a shade costs one mesh.
    # The zero step is fully transparent.
    for i in range(1, 24):
        colour = f"05050B{round(255 * (i / 23) ** 1.35):02X}"
        deck.rect(colour, 0, 336 + i * 6, 1280, 6)
        if i < 22:
            deck.rect(colour, 0, (21 - i) * 6, 1280, 6)
    deck.rect("05050BFF", 0, 480, 1280, 240)
    deck.publish(page, "deck", cover=True)


def chart_strip(page):
    """The shared SINOBUZ plate has a white lip and curved ends on both sides."""
    strip = Surface(262, 20)
    edge = "F9FFF9FF"
    for y in range(20):
        distance = min(y, 19 - y)
        inset = (4, 2, 1, 1, 0)[min(distance, 4)]
        if not distance:
            strip.rect(edge, inset, y, 262 - 2 * inset, 1)
            continue
        rim = 2 if distance == 1 else 1
        strip.rect(edge, inset, y, rim, 1)
        strip.rect(edge, 262 - inset - rim, y, rim, 1)
        strip.rect("797C79C0", inset + rim, y, 262 - 2 * (inset + rim), 1)
    label = page.resource("nt", "24/0/gameparts/txt_notes_time")
    publish(page, "info", 262, 20, [*strip.meshes(), notes_label(label, 194, 4, 66, 13)], [label],
            44, 196, other=976, entrance="plate")


def notes_label(texture, x, y, width, height):
    # TIME occupies the second line on the same texture.
    return windows(texture, [(x, y, x + width, y + height, 0, 0, 1280, 720 * 11 / 21)])


def readouts(page, spada, pendual, mode):
    """Frame the three live labels at the inside edge of the health graph."""
    # The two styles share the same cut corners and right-aligned note box.
    # Sample a solid point on each label for the matching frame and tint.
    base = "21/gameparts/playm_"
    tone = page.resource("tier", base + "normal", [
        ({"beatmap.difficulty": "Beginner"}, ["22/gmframe9/playm_beginner"]),
        ({"beatmap.difficulty": "Hyper"}, [base + "hyper"]),
        ({"beatmap.difficulty": "Another"}, [base + "another"])])
    if not mode:
        # Without the printed SP/DP pair, share one solid backing across
        # both positions. A fill mesh per badge would exceed the page budget.
        page.box("style-bg", "030534FF", 45, 195, 27, 19, other=1207, entrance="plate",
                 when={"skin.choice": [spada, *pendual], "score.ruleset": "bms"})
    for p2 in (False, True):
        face = Surface(333, 21)

        def frame(x, width, colour, fill, cut=0):
            x = 333 - x - width if p2 else x
            if fill:
                face.rect(fill, x + 1, 1, width - 2, 19)
            face.rect(colour, x, 0, width - cut, 2)
            face.rect(colour, x, 19, width, 2)
            face.rect(colour, x, 2, 2, 17)
            face.rect(colour, x + width - 2, 2 + cut, 2, 17 - cut)
            for d in range(cut):
                face.rect(colour, x + width - cut + d - 2, d, 3, 3)

        if not mode:
            frame(0, 29, "FDFDFFFF", None, 5)
        frame(34, 86, "FFFFFFFF", "FFFFFF56", 6)
        frame(125, 25, "FFFFFFFF", "FFFFFF56")
        frame(218, 115, "92C431FF", "182302F0")

        def apply_ink(clip):
            base_state, = clip["states"]
            for index, mesh in enumerate(clip["geometries"]):
                if mesh["resource"] == "nt":
                    clip["frames"][0]["nodes"][index][1] = len(clip["states"])
                    clip["states"].append(dict(base_state, multiply=[.70, .88, .25, 1]))
                    continue
                if mesh["resource"] or mesh["colour"][:3] != [1, 1, 1]:
                    continue
                # Textured meshes use the recorded state for translucency.
                ink = mesh.pop("colour")
                mesh["resource"] = tone
                for vertex in mesh["vertices"]:
                    vertex[3:] = [.66, .5]
                if ink[3] < 1:
                    clip["frames"][0]["nodes"][index][1] = len(clip["states"])
                    clip["states"].append(dict(base_state, multiply=ink))

        meshes = [*face.meshes(), notes_label("nt", 55 if p2 else 272, 3, 53, 15)]
        textures = [tone, "nt"]
        if mode:
            # The 21 and 22 badges are identical. Follow the cut corner to
            # keep the green life trace outside the current SP/DP label.
            x = 304 if p2 else 0
            rows = [(i, i + 1, 24 + i) for i in range(5)] + [(5, 21, 29)]
            meshes.append(windows(mode, [(x, a, x + w, b, 44, 194 + a, 44 + w, 194 + b) for a, b, w in rows]))
            textures.append(mode)
        publish(page, f"badge-{int(p2)}", 333, 21, meshes, textures, 902 if p2 else 44, 194, entrance="plate",
                animate=apply_ink, when={"skin.choice": [spada, *pendual], "score.ruleset": "bms", "skin.p2": p2})


def notes(page):
    # Select only the SP/DP part of the play-style badge, above PLAYSTYLE.
    token = page.resource("style", "24/basic_frame/txt_playstyle_sp",
                          [({"score.double": True}, ["24/basic_frame/txt_playstyle_dp"])])
    page.image("style", token, 46, 199, 31, 13, other=980, when={"score.ruleset": "bms"}, entrance="plate",
               crop=[46 / 200, 1 / 64, 110 / 200, 43 / 64])

# Each pair is listed by the part which is *empty*. tricoro only has two
# captures of an empty right tray. ROOTAGE has one low-resolution transition.
REFERENCES = {
    20: ("dp-final-observed-076.jpg", "checkpoint-current-027.jpg"),
    21: ("p2-natural-failure-048.jpg", "p1-wide-effect-001.jpg"),
    22: ("future-p2-result-01.jpg", "custom9-result-01.jpg"),
    24: ("022-p2-status.jpg", "013-native-current.jpg"),
    26: ("r7-014-p2-gameplay.jpg",),
}


def guest_textures(page, manifest, choices):
    """Use original bytes throughout. Reject an incomplete or changed local inventory."""
    from hashlib import sha256
    from io import BytesIO
    from pathlib import Path
    from PIL import Image

    refs = json.loads(manifest.read_text(encoding="utf-8-sig"))

    def capture(bank, side, filename):
        ref = refs[f"{bank}-{side}"]
        source = Path(ref["path"]).resolve(strict=True)
        if source.name != filename or source.stat().st_size > 8 * 1024**2:
            raise ValueError(f"Expected an audited guest capture for {bank} {side}")
        data = source.read_bytes()
        if sha256(data).hexdigest() != ref["sha256"]:
            raise ValueError(f"Changed guest reference: {source.name}")
        size = (640, 480) if bank == 26 else (1280, 720)
        with Image.open(BytesIO(data)) as image:
            if image.format != "JPEG" or image.size != size or image.getexif():
                raise ValueError(f"Unexpected guest capture: {source.name}")
        path = f"results/reference-{side}-{bank}.jpg"
        page.files[path] = data
        page.origins[path] = f"reference{bank}/" + source.name
        return path

    # Both right trays are empty. Prefer the one with an observed first
    # stage. The earlier inventory has only second stages in this bank.
    first_stage = "20-stage-one" in refs
    textures = []
    for index, side in enumerate(("left", "right")):
        key = "reference-" + side
        layers = []
        for bank, pair in REFERENCES.items():
            if index >= len(pair):
                continue
            if first_stage and bank == 20 and side == "right":
                path = capture(20, "stage-one", "connective-steady-016.jpg")
            else:
                path = capture(bank, side, pair[index])
            # The English tabs have identical bounds on 22 and 24.
            # The shared plate uses 24's tabs where no tray is preserved.
            if bank == 26:
                # The 4:3 transition has no vacant 16:9 caption rows.
                page.resources.append(dict(id="reference-root", path=path))
            elif bank != 24:
                layers.append(dict(when={"skin.choice": choices[bank]}, paths=[path]))
        page.resources.append(dict(id=key, path=f"results/{key}-24.jpg", variants=layers))
        textures.append(key)
    # The original nine-capture inventory remains usable. A partial mode
    # pair cannot safely substitute one play style for the other.
    if "22-present" in refs or "22-double" in refs:
        if not {"22-present", "22-double"}.issubset(refs):
            raise ValueError("Both PENDUAL play styles are required")
        sp = capture(22, "present", "present-sp-graph-play-02.jpg")
        dp = capture(22, "double", "present-dp-graph-before-toggle.jpg")
        page.resources.append(dict(id="mode", path=sp, variants=[dict(when={"score.double": True}, paths=[dp])]))
        return (*textures, "mode", first_stage)
    return (*textures, None, first_stage)


def windows(texture, areas):
    vertices, triangles = [], []
    for area in areas:
        x1, y1, x2, y2 = area[:4]
        u1, v1, u2, v2 = area[4:] or area
        base = len(vertices)
        for x, y, u, v in [(x1, y1, u1, v1), (x2, y1, u2, v1), (x1, y2, u1, v2), (x2, y2, u2, v2)]:
            vertices.append([x, y, 0, u / 1280, v / 720])
        triangles.extend(base + i for i in (0, 1, 2, 2, 1, 3))
    return dict(resource=texture, vertices=vertices, triangles=triangles)


def trim():
    # Keep the falloff on the original 28-pixel edges of the two failed
    # backdrops. ROOTAGE already covers these margins with opaque metal.
    falloff = Surface(1280, 720)
    for j in range(7):
        colour = "10080A" + f"{round(255 * (1 - j / 7) ** 1.4):02X}"
        falloff.rect(colour, 4 * j, 0, 4, 674)
        falloff.rect(colour, 1276 - 4 * j, 0, 4, 674)
        falloff.rect(colour, 280, 670 - 4 * j, 720, 4)
    return falloff.meshes()


def tricoro_failure(page, choice):
    # Paint the header mask and opaque backing before the live stage title.
    back = Surface(1280, 720)
    back.rect("000000FF", 0, 0, 1280, 720)
    left, right = "reference-left", "reference-right"
    # Keep the red scan lines outside the metal frame only on failures.
    edge = windows(right, [(886 - off, y, 1248 - off, bottom, 886, y, 1248, bottom)
                           for off in (853, 0) for y, bottom in ((23, 235), (607, 624))])
    centre = windows(left, [(395, 23, 886, 624), (0, 23, 33, 624), (1248, 23, 1280, 624),
                            (0, 624, 1280, 637), (0, 637, 518, 674), (762, 637, 1280, 674)])
    publish(page, "tri-ornament", 1280, 720, [*back.meshes(), centre, edge, *trim()], [left, right],
            when={"skin.choice": choice, "score.cleared": False})


def guest_panels(page, manifest, choices):
    left, right, mode, first_stage = guest_textures(page, manifest, choices)
    early = choices[20]
    recent = choices[21] + choices[22] + choices[24]
    failed = {"skin.choice": recent, "score.cleared": False}

    # Keep the entire 1st-stage heading on one side of the join. PENDUAL's
    # other reference is a 2nd stage. Stop well short of either DEAD box.
    sides = [(0, 0, 28, 674), (278, 434, 390, 674)]
    trays = [(28, 0, 390, 434), (28, 434, 278, 674)]

    def pair(areas, first=(), second=()):
        return [windows(left, areas + list(first)),
                windows(right, [(1280 - x2, y1, 1280 - x1, y2) for x1, y1, x2, y2 in areas] + list(second))]

    # Both references can be at slightly different points of the animation.
    # Keep the entire central emblem on a single frame, including the text
    # around SPADA's disc. Avoid both the DEAD box and the separate
    # PACEMAKER delta, which protrudes far beyond the right-hand tray.
    emblem = pair(sides, [(390, 0, 890, 80), (390, 80, 707, 234), (390, 234, 890, 396),
                          (390, 396, 740, 439), (390, 439, 890, 674)],
                  [(707, 80, 890, 234), (740, 396, 890, 439)])
    publish(page, "guest-ornament", 1280, 720, [*emblem, *trim()], [left, right], when=failed)
    # The selected reference pair supplies the Japanese or English tab
    # positions. Both inactive trays are safe on pass and fail.
    publish(page, "guest-trays", 1280, 720, pair(trays), [left, right],
            when={"skin.choice": recent, "score.ruleset": "bms"})

    # Preserve the original Japanese tabs and TARGET shelf. Strip the
    # BMS-only labels with the unprinted part of the same horizontal bar.
    def mania_strip(texture, flip):
        regions = [(28, 0, 390, 259), (28, 259, 35, 329), (170, 259, 390, 329),
                   (35, 259, 170, 329, 180, 259, 270, 329), (28, 329, 390, 434),
                   (28, 434, 35, 614), (35, 434, 178, 614, 183, 434, 268, 614),
                   (178, 434, 278, 614), (28, 614, 278, 674)]
        if flip:
            regions = [tuple(v for i in range(0, len(region), 4)
                             for v in (1280 - region[i + 2], region[i + 1], 1280 - region[i], region[i + 3]))
                       for region in regions]
        return windows(texture, regions)

    publish(page, "spada-mania", 1280, 720, [mania_strip(left, False), mania_strip(right, True)],
            [left, right], when={"skin.choice": choices[21], "score.ruleset": "mania"})

    # The same right tray supplies both read directions on tricoro. No
    # reversal of the lettering, no samples of the active left column.
    tri = {"skin.choice": early}
    def tricoro_trays(sections):
        areas = [(r[0] - off, r[1], r[2] - off, r[3], *(r[4:] or r))
                 for off in (853, 0) for r in [(904, 30, 1231, 214), *sections]]
        if first_stage:
            areas.append((0, 0, 1280, 22))
        piece = windows(right, areas)
        # Preserve the angled ends of the score block without boxing them in.
        for off in (853, 0):
            for outer, inner in ((219, 235), (621, 607)):
                base = len(piece["vertices"])
                for x, y in [(903, outer), (1231, outer), (887, inner), (1247, inner)]:
                    piece["vertices"].append([x - off, y, 0, x / 1280, y / 720])
                piece["triangles"].extend(base + i for i in (0, 1, 2, 2, 1, 3))
        # Extend two unprinted vertical strips across the difficulty and
        # level cells. Neither the guest label nor its number is sampled.
        label = windows(right, [(518, 637, 548, 668), (548, 637, 700, 668, 538, 637, 544, 668),
                                (700, 637, 722, 668), (722, 637, 749, 668, 720, 637, 722, 668),
                                (749, 637, 762, 668)])
        return [piece, label]

    publish(page, "tri-trays", 1280, 720, tricoro_trays([(887, 235, 1247, 607)]), [right],
            when={**tri, "score.ruleset": "bms"})

    # Reconstruct six mania cells from the unprinted part of one cell.
    # The 2-pixel margin carries the gradient beside DJ LEVEL and EX SCORE.
    sections = [(887, 235, 1247, 242), (887, 285, 1247, 318), (887, 346, 1247, 503),
                (887, 503, 910, 549), (1223, 503, 1247, 549), (887, 549, 1247, 607)]
    for top, bottom in ((242, 285), (318, 346)):
        sections.extend([(887, top, 917, bottom), (917, top, 984, bottom, 915.5, top, 916.5, bottom),
                         (984, top, 1247, bottom)])
    for i in range(6):
        x1 = 910 + 313 * i / 6
        x2 = 910 + 313 * (i + 1) / 6
        sections.extend([(x1, 503, x2, 520, 910, 503, 973, 511), (x1, 520, x2, 549, 910, 524, 973, 549)])
    publish(page, "tri-mania", 1280, 720, tricoro_trays(sections), [right], when={**tri, "score.ruleset": "mania"})

    return mode, first_stage


def death_labels(page, spada, pendual, generic):
    # 21 and 22 have independent left and right plates. Reference names
    # identify the empty side, so 1P lettering comes from the right asset.
    # The 22 window uses the thin strip beside the lettering to cover both
    # number columns. Keep the border on the far side of the counters.
    page.box("dead-bg", "2A0708EA", 396, 158, 142, 71, other=742, entrance="figures",
             when={"skin.choice": [*generic, spada, "iidx24"], "score.has-death": True})
    for p2 in (False, True):
        token = "reference-left" if p2 else "reference-right"
        areas = [(393, 121, 540, 164), (393, 164, 466, 223),
                 (466, 164, 536, 223, 465, 164, 466, 223), (536, 164, 540, 223)]
        if p2:
            areas = [tuple(value for i in range(0, len(area), 4)
                           for value in (1280 - area[i + 2], area[i + 1], 1280 - area[i], area[i + 3])) for area in areas]
        publish(page, f"point-22-{int(p2)}", 1280, 720, [windows(token, areas)], [token], entrance="figures",
                when={"skin.choice": pendual, "score.has-death": True, "skin.p2": p2})
        for bank, choice, regions in [(21, spada, [(393, 89, 160, 45), (393, 134, 73, 59)]),
                                      (24, "iidx24", [(393, 156, 147, 28), (393, 184, 77, 46)])]:
            for i, (x, y, w, h) in enumerate(regions):
                if p2:
                    x = 1280 - x - w
                page.image(f"point-{bank}-{int(p2)}-{i}", token, x, y, w, h, entrance="figures",
                           crop=[round(v, 8) for v in (x / 1280, y / 720, w / 1280, h / 720)],
                           when={"skin.choice": choice, "score.has-death": True, "skin.p2": p2})

    label = dict(when={"skin.choice": generic, "score.has-death": True}, entrance="figures")
    page.text("dead", "DEAD", 401, 158, 75, 26, size=22, font="venera", other=805, colour="FF655AFF", **label)
    page.text("note", "NOTE", 401, 183, 65, 20, size=17, font="inter", other=816, **label)
    page.text("measure", "MEASURE", 401, 202, 66, 20, size=14, font="inter", other=816, **label)


def brace():
    """Complete the hidden intersection behind FAILED using OMS geometry."""
    face = Surface(1280, 720)
    for i, rgb in enumerate(("7A2B1D", "862F20", "923424", "9F3927", "AE3F2B", "BA432D", "C64931",
                             "D34C33", "DD5035", "E65337", "ED5539", "F4593D", "F65B40", "F55D43",
                             "F15D44", "EA5D45", "E25B47", "DA5948", "D1584B", "C7594D", "BC584C")):
        face.rect(rgb + "FF", 390, 294 + 6 * i, 500, 6)
    layers = face.meshes()
    for half, colour in [(12, "FF301027"), (6, "FF753884"), (2, "FFECE3FF")]:
        vertices, triangles = [], []
        for sign in (1, -1):
            for (x1, y1), (x2, y2) in [((24, 294), (0, 326)), ((0, 326), (-100, 420))]:
                base = len(vertices)
                for x, y in [(x1, y1), (x2, y2)]:
                    for offset in (-half, half):
                        vertices.append([640 + sign * x + offset, y, 0, 0, 0])
                triangles.extend(base + i for i in (0, 1, 2, 2, 1, 3))
        layers.append(dict(resource=None, vertices=vertices, triangles=triangles,
                           colour=[v / 255 for v in bytes.fromhex(colour)]))
    return layers


def spada_fail(page, choice):
    # A guest sequence shows a vertical stretch, then just L/E/D 524 ms
    # later and the settled grade after another 525 ms. Interpolate in OMS.
    # Coordinates follow the visible F and L/E/D outlines. A and I are
    # still stretched in the sample, so their resting shapes are estimates.
    letters = [
        [[(77, 287), (94, 287), (94, 270), (271, 270), (271, 330), (135, 330),
          (135, 338), (257, 338), (257, 392), (135, 392), (135, 450), (77, 450)]],
        [[(287, 287), (303, 287), (303, 270), (465, 270), (465, 287), (481, 287),
          (481, 450), (427, 450), (427, 399), (341, 399), (341, 450), (287, 450)],
         [(341, 324), (341, 345), (427, 345), (427, 324)]],
        [[(500, 270), (556, 270), (556, 450), (500, 450)]],
        [[(575, 270), (632, 270), (632, 390), (769, 390), (769, 450), (591, 450), (591, 433), (575, 433)]],
        [[(789, 287), (805, 287), (805, 270), (983, 270), (983, 330), (845, 330),
          (845, 338), (969, 338), (969, 391), (845, 391), (845, 398), (983, 398),
          (983, 450), (805, 450), (805, 433), (789, 433)]],
        [[(1003, 270), (1183, 270), (1183, 287), (1198, 287), (1198, 433), (1183, 433),
          (1183, 450), (1003, 450)], [(1059, 330), (1059, 393), (1142, 393), (1142, 330)]],
    ]
    wash = Surface(1280, 720)
    wash.rect("FF4239FF", 0, 0, 1280, 720)
    meshes = wash.meshes()
    for paths in letters:
        wire = Surface(1280, 720)
        for path in paths:
            for colour, inset, radius in (("ED2014DE", 4, 11), ("FFFCF5FF", 0, 3), ("FFAE1AF5", 12, 4)):
                # Opposite winding on a counter moves the gold line outwards.
                corners = []
                for i, (x, y) in enumerate(path):
                    ax, ay = path[i - 1]
                    bx, by = path[(i + 1) % len(path)]
                    corners.append((x + (inset if ay > by else -inset), y + (inset if bx > ax else -inset)))
                for i, (x, y) in enumerate(corners):
                    a, b = corners[i - 1]
                    wire.rect(colour, min(x, a) - radius, min(y, b) - radius, abs(a - x) + 2 * radius, abs(b - y) + 2 * radius)
        meshes.extend(wire.meshes())

    def sweep(clip):
        base = clip["states"][0]
        frames = []
        for n in range(64):
            nodes = []

            def show(first, count, alpha, scale=1):
                if alpha <= 0:
                    return
                matrix = [1, 0, 0, 0, scale, 0, 0, 0, 1, 0, 360 * (1 - scale), 0]
                nodes.extend([index, len(clip["states"])] for index in range(first, first + count))
                clip["states"].append(dict(base, matrix=matrix, multiply=[1, 1, 1, round(alpha, 4)]))

            show(0, 1, 0.46 * min(1, n / 10, (40 - n) / 14))
            for i in range(len(letters)):
                t = n - 4 * i
                show(1 + 3 * i, 3, min(1, (t + 4) / 12, (43 - t) / 7), 1 + 1.3 * min(5, max(0, 22 - t)))
            frames.append(dict(nodes=nodes, camera=None))
        clip["frames"][:-1] = frames
        clip["loopStartFrame"] = len(frames) - 1

    publish(page, "spada-fail", 1280, 720, meshes, [], animate=sweep, when={"skin.choice": choice, "score.cleared": False})


def spada_grade_f(page, choice):
    # Trace only the printed blade and its black keyline, leaving both
    # sides of the neck and the tip open to the live health graph.
    rows = [(22, 46, 61), (25, 46, 87), (26, 46, 98), (26, 46, 147), (44, 57, 147), (46, 58, 146),
            (46, 75, 94), (55, 66, 85), (64, 59, 84), (74, 59, 84), (77, 58, 84),
            (77, 58, 135), (82, 54, 135), (85, 45, 132), (90, 45, 127), (94, 54, 123),
            (98, 58, 119), (101, 59, 116), (101, 59, 84), (137, 59, 84), (153, 60, 68), (156, 60, 64)]
    # The upper lip dips in the middle. The right tip rises back up.
    cap = [(22, 142, 146), (24, 131, 147), (26, 98, 147)]
    vertices, triangles = [], []
    for strip in (rows, cap):
        previous = None
        for y, left, right in strip:
            base = len(vertices)
            for x in (left, right):
                vertices.append([x - 45, y - 22, 0, x / 1280, y / 720])
            if previous is not None and y > previous:
                triangles.extend(base + i for i in (-2, -1, 0, 0, -1, 1))
            previous = y
    token = "reference-right"
    blade = dict(resource=token, vertices=vertices, triangles=triangles)
    publish(page, "spada-f", 102, 134, [blade], [token], 45, 22, other=902, entrance="grade",
            when={"skin.choice": choice, "score.ruleset": "bms", "score.grade": "F"})


def rootage_fail(page):
    # Isolate the word using its original outline. Sampling the entire
    # bounding box would place two opaque patches over the changing scores.
    vertices, triangles = [], []

    def ribbon(*rows):
        for index, (y, left, right) in enumerate(rows):
            base = len(vertices)
            for x in (left, right):
                vertices.append([2 * x, 1.5 * y, 0, x / 640, y / 480])
            if index:
                triangles.extend(base + i for i in (-2, -1, 0, 0, -1, 1))

    # F, A and I
    ribbon((205, 189, 233), (209, 179, 232), (216, 173, 230), (224, 169, 228))
    ribbon((224, 169, 189), (231, 167, 186))
    ribbon((230, 167, 227), (247, 162, 221))
    ribbon((246, 162, 181), (274, 155, 176))
    ribbon((205, 254, 265), (210, 248, 269), (227, 235, 274))
    ribbon((226, 235, 255), (245, 220, 242))
    ribbon((226, 253, 273), (245, 256, 278))
    ribbon((244, 221, 278), (261, 207, 281))
    ribbon((260, 208, 230), (274, 201, 223))
    ribbon((260, 260, 281), (274, 261, 282))
    ribbon((205, 291, 312), (274, 274, 294))

    # L, E and D. The counters remain open to the OMS background.
    ribbon((205, 313, 333), (257, 298, 321))
    ribbon((255, 298, 358), (264, 300, 355), (270, 304, 353), (274, 312, 352))
    ribbon((205, 380, 424), (210, 370, 423), (218, 363, 421), (224, 360, 420))
    ribbon((223, 360, 381), (232, 358, 378))
    ribbon((230, 359, 418), (246, 354, 411))
    ribbon((245, 354, 373), (257, 352, 372))
    ribbon((255, 352, 411), (266, 352, 409), (271, 357, 407), (274, 365, 406))
    ribbon((205, 423, 471), (209, 423, 478), (215, 421, 482), (224, 418, 482))
    ribbon((223, 418, 438), (257, 410, 428))
    ribbon((223, 462, 482), (257, 453, 473))
    ribbon((255, 410, 473), (265, 407, 467), (270, 406, 461), (274, 405, 454))
    key = "reference-root"
    # ROOTAGE was recorded at 640 x 480. Project into the original aspect
    # ratio. Use the left X-brace to avoid the DEAD panel on the right and
    # the bare metal above/below the transition for the resting background.
    metal = windows(key, [
        (390, 0, 890, 116), (390, 116, 640, 294), (640, 116, 890, 294, 640, 116, 390, 294),
        (390, 420, 890, 674), (278, 435, 390, 674), (890, 435, 1002, 674),
        (0, 0, 28, 674), (1252, 0, 1280, 674)])
    word = dict(resource=key, vertices=vertices, triangles=triangles)
    opacity = [round(min(1, t / 7, (84 - t) / 20), 4) for t in range(85)]
    publish(page, "root-fail", 1280, 720, [metal, *brace(), word], [key], opacity_frames=opacity,
            when={"skin.choice": "iidx26", "score.cleared": False})


def frame(page, *, use_tabs=False):
    plate = Surface(1280, 720)
    if use_tabs:
        # The recovered trays already supply their own top trim.
        plate.rect("D5D4D692", 0, 52, 1280, 2)
    # The aperture and plate widths are different. The inactive side retains
    # labels and dividers but never receives the active player's data.
    for right in (False, True):
        card = 890 if right else 28
        graph = 890 if right else 30
        counts = 1002 if right else 31
        plate.rect("050306D8", graph, 41, 360, 187)
        plate.rect("09060AC4", card, 252, 362, 146)
        plate.rect("09060AC4", 890 if right else 179, 230, 211, 26)
        inner = graph + 6
        for x in (inner, inner + 346):
            plate.rect("D6D4D295", x, 47, 2, 175)
        for y in (47, 220):
            plate.rect("D6D4D295", inner + 2, y, 344, 2)
        rows = [(card + 4, 258 + j * 35, 354, 33) for j in range(4)]
        rows.append((894 if right else 31, 403, 355, 31))
        rows.extend((counts, y, 247, 27) for y in (438, 466, 494, 522, 550, 583, 618, 646))
        for x, y, width, height in rows:
            # Keep the top bevel distinct from the darkening face.
            plate.rect("86868B78", x + 1, y, width - 2, 1)
            for j in range(1, height):
                luma = 9 + 2 * round(16 * ((height - j) / height) ** 1.6)
                plate.rect(f"{luma:02x}{luma - 2:02x}{luma + 1:02x}F2", x, y + j, width, 1)
            plate.rect("030305B0", x, y + height - 1, width, 1)
        for j in range(4):
            plate.rect("F9F6F5FF", 998 if right else 278, 263 + j * 35, 3, 21)
    if use_tabs:
        # Identical direction on both sides. Never include the row below the tabs.
        tabs = windows("reference-right", [(x, 235, x + 199, 254, 902, 235, 1101, 254) for x in (179, 902)])
        # Each vacant tray supplies just four common labels. The grade,
        # score and six judgement labels still depend on the ruleset.
        labels = [(32, 258, 175, 291), (32, 363, 175, 396), (31, 618, 167, 645), (31, 646, 167, 673)]
        left = windows("reference-left", labels)
        right = windows("reference-right", [(1280 - b, y, 1280 - a, z) for a, y, b, z in labels])
        publish(page, "plates", 1280, 720, [*plate.meshes(), tabs, left, right],
                ["reference-left", "reference-right"], entrance="plate")
    else:
        plate.publish(page, "plates", entrance="plate")


# 7 x 8 display cells. One mesh per colour, independent of grade length.
FONT = {
    "A": (0x1c, 0x3e, 0x77, 0x63, 0x7f, 0x7f, 0x63, 0x63),
    "B": (0x7e, 0x7f, 0x63, 0x7e, 0x7e, 0x63, 0x7f, 0x7e),
    "C": (0x3e, 0x7f, 0x63, 0x60, 0x60, 0x63, 0x7f, 0x3e),
    "D": (0x7c, 0x7e, 0x67, 0x63, 0x63, 0x67, 0x7e, 0x7c),
    "E": (0x7f, 0x7f, 0x60, 0x7c, 0x7c, 0x60, 0x7f, 0x7f),
    "F": (0x7e, 0x60, 0x60, 0x7c, 0x60, 0x60, 0x60, 0x60),
}


def grade_matrix(page, name):
    matrix = Surface(276, 94)
    for index, letter in enumerate(name):
        # The F in all three banks has six cells across, one row per
        # horizontal stroke and a two-pixel cyan keyline.
        if letter == "F":
            left, width, rim = 9, 10, 6
            colours = ("FFFFFFFF", "FFFFFFFF", "EBFFFFFF", "B5FFFFFF",
                       "75FFFFFF", "3EFFFFFF", "25FFFFFF", "25FFFFFF")
        else:
            left, width, rim = 8, 9, 5
            colours = ("FCFFFFFF", "F3FFFFFE", "D9FFFFFF", "B8FFFFFE",
                       "8CFFFFFE", "53FBFFFE", "29EAFDFF", "00C9EBFF")
        for row, bits in enumerate(FONT[letter]):
            for col in range(7):
                if bits & (64 >> col):
                    x, y = left + 91 * index + (width + 2) * col, 8 + 9 * row
                    matrix.rect("000208FF", x - rim - 2, y - rim - 2, width + 2 * rim + 4, 2 * rim + 11)
                    matrix.rect("04CBEFFF", x - rim, y - rim, width + 2 * rim, 2 * rim + 7)
                    matrix.rect("02080DFF", x - 4, y - 4, width + 8, 15)
                    matrix.rect(colours[row], x, y, width, 7)
    matrix.publish(page, "dj-" + name.lower(), 77, 83, other=937,
                   when={"score.ruleset": "bms", "score.grade": name}, entrance="grade")
