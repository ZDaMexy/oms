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


def publish(page, name, width, height, geometries, textures, x=0, y=0, *, opacity_frames=(), **kwargs):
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
    path = f"results/{name}.json.br"
    page.files[path] = brotli.compress(json.dumps(clip, separators=(",", ":")).encode(), quality=5)
    page.add("animation", name, x, y, width, height, path=path, textures=textures, **kwargs)


def lower_deck(page):
    # The retained backgrounds have different heights. Fade out before
    # PENDUAL's first hard edge, including the old gameplay gauge panel.
    deck = Surface(1280, 720)
    # Repeat the same steps on all three edges so a shade costs one mesh.
    for i in range(24):
        colour = f"05050B{round(255 * (i / 23) ** 1.35):02X}"
        deck.rect(colour, 0, 336 + i * 6, 1280, 6)
        if i < 22:
            deck.rect(colour, 0, (21 - i) * 6, 1280, 6)
    deck.rect("05050BFF", 0, 480, 1280, 240)
    deck.publish(page, "deck", cover=True)


def notes(page):
    # Select only the SP/DP part of the play-style badge, above PLAYSTYLE.
    token = page.resource("style", "24/basic_frame/txt_playstyle_sp",
                          [({"score.double": True}, ["24/basic_frame/txt_playstyle_dp"])])
    geometry = dict(resource=token, vertices=[[0, 0, 0, 46 / 200, 1 / 64], [31, 0, 0, 156 / 200, 1 / 64],
                                              [0, 13, 0, 46 / 200, 44 / 64], [31, 13, 0, 156 / 200, 44 / 64]],
                    triangles=[0, 1, 2, 2, 1, 3])
    publish(page, "style", 31, 13, [geometry], [token], 46, 199, other=980, when={"score.ruleset": "bms"}, entrance="plate")

    # NOTES and TIME are stacked. Only the upper word belongs on this badge.
    token = page.resource("notes-label", "24/0/gameparts/txt_notes_time")
    geometry = dict(resource=token, vertices=[[0, 0, 0, 0, 0], [66, 0, 0, 1, 0], [0, 11, 0, 0, 11 / 21],
                                              [66, 11, 0, 1, 11 / 21]], triangles=[0, 1, 2, 2, 1, 3])
    publish(page, "notes-label", 66, 11, [geometry], [token], 237, 201, other=1171, entrance="plate")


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
    from pathlib import Path
    from PIL import Image

    refs = json.loads(manifest.read_text(encoding="utf-8-sig"))
    textures = []
    for index, side in enumerate(("left", "right")):
        key = "reference-" + side
        layers = []
        for bank, pair in REFERENCES.items():
            if index >= len(pair):
                continue
            ref = refs[f"{bank}-{side}"]
            source = Path(ref["path"]).resolve(strict=True)
            if source.name != pair[index] or source.stat().st_size > 8 * 1024**2:
                raise ValueError(f"Expected an audited guest capture for {bank} {side}")
            data = source.read_bytes()
            if sha256(data).hexdigest() != ref["sha256"]:
                raise ValueError(f"Changed guest reference: {source.name}")
            size = (640, 480) if bank == 26 else (1280, 720)
            with Image.open(source) as image:
                if image.format != "JPEG" or image.size != size or image.getexif():
                    raise ValueError(f"Unexpected guest capture: {source.name}")
            path = f"results/{key}-{bank}.jpg"
            page.files[path] = data
            page.origins[path] = f"reference{bank}/" + source.name
            layers.append(dict(when={"skin.choice": choices[bank]}, paths=[path]))
        # Only the matching programs name these textures. Both slots are
        # budgeted at their largest possible size, regardless of selection.
        page.resources.append(dict(id=key, path=layers[0]["paths"][0], variants=layers[1:]))
        textures.append(key)
    return textures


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


def guest_panels(page, manifest, choices):
    left, right = guest_textures(page, manifest, choices)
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
    publish(page, "guest-ornament", 1280, 720, emblem, [left, right], when=failed)
    publish(page, "guest-trays", 1280, 720, pair(trays), [left, right],
            when={"skin.choice": choices[22] + choices[24], "score.cleared": False, "score.ruleset": "bms"})
    # SPADA's Japanese tabs, target shelf and graph aperture are 33 px
    # above the later positions. Keep them on clears as well.
    publish(page, "spada-trays", 1280, 720, pair(trays), [left, right],
            when={"skin.choice": choices[21], "score.ruleset": "bms"})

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
    # Keep the red scan lines outside the metal frame only on failures.
    edge = windows(right, [(886 - off, y, 1248 - off, bottom, 886, y, 1248, bottom)
                           for off in (853, 0) for y, bottom in ((23, 235), (607, 624))])
    centre = windows(left, [(395, 23, 886, 624), (0, 23, 33, 624), (1248, 23, 1280, 624),
                            (0, 624, 1280, 637), (0, 637, 518, 674), (762, 637, 1280, 674)])
    publish(page, "tri-ornament", 1280, 720, [centre, edge], [left, right], when={**tri, "score.cleared": False})

    def tricoro_trays(sections):
        areas = [(r[0] - off, r[1], r[2] - off, r[3], *(r[4:] or r))
                 for off in (853, 0) for r in [(904, 30, 1231, 214), *sections]]
        piece = windows(right, areas)
        # Preserve the angled ends of the score block without boxing them in.
        for off in (853, 0):
            for outer, inner in ((219, 235), (621, 607)):
                base = len(piece["vertices"])
                for x, y in [(903, outer), (1231, outer), (887, inner), (1247, inner)]:
                    piece["vertices"].append([x - off, y, 0, x / 1280, y / 720])
                piece["triangles"].extend(base + i for i in (0, 1, 2, 2, 1, 3))
        return [piece]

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

    # Fade the trim into the wider OMS window. Never stretch guest captures
    # into the overscan area or include operator, song or credit fields.
    falloff = Surface(1280, 720)
    for j in range(14):
        colour = "10080A" + f"{round(255 * (1 - j / 14) ** 1.4):02X}"
        falloff.rect(colour, 2 * j, 0, 2, 674)
        falloff.rect(colour, 1278 - 2 * j, 0, 2, 674)
        falloff.rect(colour, 280, 672 - 2 * j, 720, 2)
    falloff.publish(page, "guest-edges", when={"skin.choice": early + recent + choices[26], "score.cleared": False})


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
    key = "reference-left"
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


def frame(page):
    plate = Surface(1280, 720)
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
                luma = round(9 + 33 * ((height - j) / height) ** 1.6)
                plate.rect(f"{luma:02x}{luma - 2:02x}{luma + 1:02x}F2", x, y + j, width, 1)
            plate.rect("030305B0", x, y + height - 1, width, 1)
        for j in range(4):
            plate.rect("F9F6F5FF", 998 if right else 278, 263 + j * 35, 3, 21)
    plate.publish(page, "plates", entrance="plate")


# 7 x 8 display cells. One mesh per colour, independent of grade length.
FONT = {
    "A": (0x1c, 0x3e, 0x77, 0x63, 0x7f, 0x7f, 0x63, 0x63),
    "B": (0x7e, 0x7f, 0x63, 0x7e, 0x7e, 0x63, 0x7f, 0x7e),
    "C": (0x3e, 0x7f, 0x63, 0x60, 0x60, 0x63, 0x7f, 0x3e),
    "D": (0x7c, 0x7e, 0x67, 0x63, 0x63, 0x67, 0x7e, 0x7c),
    "E": (0x7f, 0x7f, 0x60, 0x7c, 0x7c, 0x60, 0x7f, 0x7f),
    "F": (0x7f, 0x7f, 0x60, 0x7c, 0x7c, 0x60, 0x60, 0x60),
}


def grade_matrix(page, name):
    matrix = Surface(276, 94)
    for index, letter in enumerate(name):
        for row, bits in enumerate(FONT[letter]):
            for col in range(7):
                if bits & (64 >> col):
                    x, y = 8 + 91 * index + 11 * col, 8 + 9 * row
                    matrix.rect("000208FF", x - 7, y - 7, 23, 21)
                    matrix.rect("04CBEFFF", x - 5, y - 5, 19, 17)
                    matrix.rect("02080DFF", x - 4, y - 4, 17, 15)
                    matrix.rect(["FCFFFFFF", "F3FFFFFE", "D9FFFFFF", "B8FFFFFE", "8CFFFFFE",
                                 "53FBFFFE", "29EAFDFF", "00C9EBFF"][row], x, y, 9, 7)
    matrix.publish(page, "matrix-" + name.lower(), 77, 83, other=937,
                   when={"score.ruleset": "bms", "score.grade": name}, entrance="grade")
