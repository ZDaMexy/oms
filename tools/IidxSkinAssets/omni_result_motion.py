"""Project verified solo result timelines into closed OMS recordings.

Generate once before packaging any of the optional art selections. The raw source
graphs and receipts stay with the author. The player receives only validated
triangles, tracks, and references to the selected original textures.
"""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import sys

from build_fullcombo_catalog import world_matrix


def encode(value):
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"), allow_nan=False).encode()


# Verify both sides of the grade sequence before reusing its coordinates.
LEVEL_SECTIONS = ("f", "e", "d", "c", "b", "a", "a2", "a3")
LEVEL_SHIFT = 1326

# These six plates share a single replaceable score slot. Verify each source
# recording even when the final programs can be shared.
LAMP_ART = {"clear_assist": "l_asclear", "clear_easy": "l_eclear", "clear_clear": "l_clear",
            "clear_hard": "l_hclear", "clear_ex": "l_exclear", "clear_failed": "l_failed"}


def record_sources(library, custom, output, bemani, image_tools):
    from export_customization_animations import export_clip

    for bank in [1, 0]:
        names = ["bg1_failed", "bg1_clear"]
        if bank == 1:
            names.extend(LAMP_ART)
            names += ["header_failed", "header_clear", "header_fullcombo", "musicinfo_sp", "diff_sp", "clear_fullcombo", "newrecord"]
            names += ["level_p01", "level_p02"]
            names += [f"{name}_{p}p" for name in ("score_info", "graph_pos", "fast_slow", "deadpoint") for p in (1, 2)]
        for movie in names:
            key = f"m{bank}_{movie}"
            archive = f"contents/data/graphic/{bank}/result"
            export_clip(library, archive + ".ifs", movie, output, bemani_root=bemani, image_tools=image_tools, prefix=key,
                        loop=False, trigger="gameplay.attach", playback_loop=not movie.startswith(("score_info", "level_")),
                        sections=LEVEL_SECTIONS if movie.startswith("level_") else (),
                        texture_dependencies=(archive + "_j.ifs",))
            print("Evaluated", key, flush=True)

    # Whole exported child timelines, not a replay of the surrounding lane.
    # These have no deepGotoAndPlay. The repeat is an OMS authoring decision.
    for bank, number, portrait in [(30, 308, "x_resident_ameto"), (31, 306, "x_epo_celica")]:
        key = f"m{bank}_portrait"
        export_clip(custom, f"contents/data/graphic/lane{number}_anim.ifs", portrait, output, bemani_root=bemani,
                    image_tools=image_tools, prefix=key, loop=True, trigger="gameplay.attach")
        print("Evaluated", key, flush=True)


def entrance(clip, name):
    """Sample the actual animated slot, including its ancestors; never sample the dummy number."""
    samples = []
    for frame in clip["frames"][:-1]:
        if frame["camera"]:
            raise ValueError("Expected a flat data slot, got a perspective frame")
        world = {-1: ([[1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]], 1)}
        sample = None
        for node_id, state_id in frame["nodes"]:
            node, state = clip["nodes"][node_id], clip["states"][state_id]
            parent, alpha = world[node["parent"]]
            matrix = world_matrix(state["matrix"], state["origin"], parent)
            alpha *= state["multiply"][3]
            world[node_id] = matrix, alpha
            if node["geometry"] < 0:
                continue
            geometry = clip["geometries"][node["geometry"]]
            if geometry["resource"] != name:
                continue
            vertex = geometry["vertices"][0]
            xy = [sum((vertex[:3] + [1])[t] * matrix[t][d] for t in range(4)) for d in range(2)]
            sample = (*xy, alpha)
            break
        samples.append(sample)
    if not samples or samples[-1] is None or samples[-1][2] != 1:
        raise ValueError(f"Slot does not settle: {name}")
    left, top, _ = samples[-1]
    frames = [[0, 0, 0] if s is None else [round(s[0] - left, 3), round(s[1] - top, 3), round(s[2], 4)] for s in samples]
    while len(frames) > 1 and frames[-1] == frames[-2]:
        frames.pop()
    return {"fps": clip["fps"], "frames": frames}


def compact(clip, keep):
    """Drop placeholder draws, retain every transform ancestor and frame in source order."""
    visible = {i for i, g in enumerate(clip["geometries"]) if keep(g["resource"])}
    nodes = set()
    for index in reversed(range(len(clip["nodes"]))):
        node = clip["nodes"][index]
        if node["geometry"] in visible or index in nodes:
            nodes.add(index)
            if node["parent"] >= 0:
                nodes.add(node["parent"])
    if not nodes or not visible:
        raise ValueError("Projection has no artwork")

    def remap(keys):
        return {k: i for i, k in enumerate(sorted(keys))}

    node_ids, geometry_ids = remap(nodes), remap(visible)
    state_ids = remap({s for frame in clip["frames"] for n, s in frame["nodes"] if n in nodes})
    projected = {**clip,
                 # Registering the A sequence must not rename shared artwork in AA or AAA.
                 "geometries": [clip["geometries"][i].copy() for i in geometry_ids],
                 "states": [clip["states"][i] for i in state_ids],
                 "nodes": [], "frames": []}
    for i in node_ids:
        node = clip["nodes"][i]
        projected["nodes"].append({**node, "parent": node_ids.get(node["parent"], -1),
                                   "geometry": geometry_ids.get(node["geometry"], -1)})
    for frame in clip["frames"]:
        projected["frames"].append({**frame, "nodes": [[node_ids[n], state_ids[s]] for n, s in frame["nodes"] if n in nodes]})
    return projected


SCORE_ART = {"score_bn_green", "best_score", "score_bn_blue", "this_score", "waku_score_1p", "waku_score_2p",
             "waku_target_1p", "waku_target_2p", "score_panel_ct", "score_panel_s",
             "score_panel_mc", "waku_graph_bg", "graph_bg2", "txt_player01", "txt_player02"}
JUDGE_ART = {"circle_graph_bg", "circle_graph_dot", "circle_graph_ref", "judge", "judge_line", "judge_under_line",
             "score_panel_gre", "score_panel_gre01", "score_panel_gre02", "score_panel_gre03",
             "score_panel_gd", "score_panel_bad", "score_panel_por"}
# The bars in the frame are empty tracks. Generate fill from actual timing counts.
TIMING_ART = {"waku_fast_slow", "tx_glow_fast", "tx_glow_slow"}
SLOTS = {"score_info_1p": {"slide": "score_bn_green", "labels": "score_panel_dl", "graph": "graph_normal", "breaks": "result_judge_num5"},
         "graph_pos_1p": {"circle": "usr_circle_graph", "counts": "result_judge_num5"},
         "fast_slow_1p": {"timing": "fs_num_0"}, "deadpoint_1p": {"dead": "dead_0", "measure": "dead_txt_point"},
         "diff_sp": {"title": "usr_l_music", "difficulty": "diff_l12"}, "musicinfo_sp": {"notes": "notes_n00", "play": "diff_sp"}}


STAGE = {"stage_2nd_c", "stage_under_line"}


def keep_art(movie, name):
    if movie.startswith("bg1_"):
        return name is None or (not name.startswith("pf_") and name not in STAGE)
    if movie.startswith("score_info_"):
        return name in SCORE_ART
    if movie.startswith("graph_pos_"):
        return name in JUDGE_ART
    if movie.startswith("fast_slow_"):
        return name in TIMING_ART
    if movie.startswith("deadpoint_"):
        return name not in {None, "dead_0"}
    if movie == "diff_sp":
        return name == "waku_style_diff"
    if movie == "musicinfo_sp":
        return name in {"waku_style_diff", "notes_bg"}
    return name is not None  # headers, the full combo lamp and new record


def pair_backgrounds(clips, textures, by_name):
    """Mutually exclusive backgrounds share texture slots, never their artwork.

    Only pair slots used by *one* frame's backgrounds. Do not change common
    controls or the always-visible vignette. Matching large textures first
    keeps the per-slot worst-case pixel count within the page budget.
    """
    def exclusive(prefix):
        active, others = set(), set()
        for key, clip in clips.items():
            target = active if key.startswith(prefix) else others
            target.update(g["resource"] for g in clip["geometries"] if g["resource"] is not None)

        def order(token):
            row = by_name[textures[token]["source"]]
            return (-row["width"] * row["height"], token)

        return sorted((t for t in active - others if not textures[t]["source"].endswith("/33re_bg_shadow_outer")), key=order)

    paired = dict(zip(exclusive("m0_bg1_"), exclusive("m1_bg1_")))
    for old, current in paired.items():
        textures[current]["frame32"] = textures.pop(old)
    for key, clip in clips.items():
        if key.startswith("m0_bg1_"):
            for g in clip["geometries"]:
                g["resource"] = paired.get(g["resource"], g["resource"])


def level_sections(left, right):
    """The 2P grade differs only by a horizontal translation. Check every branch, then split."""
    clip, sections = left
    other, other_sections = right
    if (clip["width"], clip["height"], clip["fps"]) != (1920, 1080, 60) or (
            any(clip[key] != other[key] for key in clip if key != "states") or len(clip["states"]) != len(other["states"])):
        raise ValueError("DJ LEVEL layout changed")
    shifted = set()
    for i, (a, b) in enumerate(zip(clip["states"], other["states"])):
        if a == b:
            continue
        matrix = a["matrix"].copy()
        matrix[9] += LEVEL_SHIFT
        if {**a, "matrix": matrix} != b:
            raise ValueError("DJ LEVEL sides differ in more than placement")
        shifted.add(i)

    def ranges(rows):
        return [(r["section"], r["startFrame"], r["loopStartFrame"], r["sourceFrame"] + 1) for r in rows]

    if ranges(sections) != ranges(other_sections) or tuple(s["section"] for s in sections) != LEVEL_SECTIONS:
        raise ValueError("DJ LEVEL sections disagree")
    for name, start, loop, end in ranges(sections):
        frames = clip["frames"][start:end]
        if not 0 <= start <= loop < end < len(clip["frames"]) or not frames:
            raise ValueError("Bad DJ LEVEL section")
        nodes = set()
        art = set()
        for frame in frames:
            depth = {-1: 0}
            for n, s in frame["nodes"]:
                node = clip["nodes"][n]
                depth[n] = depth[node["parent"]] + (s in shifted)
                nodes.add(n)
                if node["geometry"] < 0:
                    continue
                texture = clip["geometries"][node["geometry"]]["resource"]
                if texture is None:
                    continue
                if depth[n] != 1 or not texture.startswith("level_b_" + name[0]):
                    raise ValueError("Unverified DJ LEVEL draw")
                art.add(texture)
        # A letter, its outline and any glow keep their own transforms. Exclude
        # the invisible placeholder and the other sections of the root timeline.
        selected = [node if i in nodes else {**node, "geometry": -1} for i, node in enumerate(clip["nodes"])]
        final = compact({**clip, "frames": frames + [{"nodes": [], "camera": None}], "nodes": selected,
                         "width": clip["width"] - LEVEL_SHIFT, "loop": True, "loopStartFrame": loop - start}, art.__contains__)
        yield name, final


def project(library, custom, root):
    import brotli
    textures = {}
    results = {"clips": {}, "textures": textures, "entrances": {}}
    by_name = {}

    def texture(row):
        source = row["package"].split("data/graphic/")[-1].removesuffix(".ifs")
        key = "ldj/" + source + "/" + Path(row["name"]).stem
        by_name[key] = row
        return key

    from export_customization_animations import library_index, inside
    indexed = {}
    for folder in (library, custom):
        _, atlas = library_index(folder)
        for rows in atlas.values():
            for r in rows:
                if folder == library or r["package"].endswith(("/lane306_anim.ifs", "/lane308_anim.ifs")):
                    indexed[inside(folder, r["sprite"])] = texture(r)

    aliases, clips, levels = {}, {}, {}

    def register(key, final, source_names):
        lamp = LAMP_ART.get(key.removeprefix("m1_"))
        for g in final["geometries"]:
            if g["resource"] is None:
                continue
            source = next(s for s in source_names.values() if s.endswith("/" + g["resource"]))
            if g["resource"] == "stage_2nd_c":
                # A single OMS chart uses the first-stage tile, on the same source mesh.
                stage = source.replace("stage_2nd_c", "stage_1st_c")
                if any(by_name[source][k] != by_name[stage][k] for k in ("width", "height", "sampler")):
                    raise ValueError("Incompatible stage tile")
                source = stage
            digest = by_name[source]["sha256"]
            if lamp:
                if source != "ldj/1/result/" + lamp:
                    raise ValueError(f"Unexpected art in {key}")
                identifier = "score-lamp"
                results.setdefault("lampVariants", {})[key] = {"source": source, "sha256": digest}
            else:
                identifier = aliases.setdefault(digest, f"t{len(aliases)}")
                textures.setdefault(identifier, {"source": source, "sha256": digest})
            g["resource"] = identifier
        clips[key] = final

    for path in sorted((root / "source").glob("*/export.json")):
        info = json.loads(path.read_text(encoding="utf-8-sig"))
        movie = info["source"]["movie"]
        encoded = (path.parent / "clip.json.br").read_bytes()
        if sha256(encoded).hexdigest() != info["receipt"]["clipSHA256"]:
            raise ValueError("Recorded data changed")
        clip = json.loads(brotli.decompress(encoded))
        sources = {f["path"]: f for f in info["files"]}
        source_names = {}
        for row in info["resources"]:
            entry = sources[row["path"]]
            source = indexed[Path(entry["source"]).resolve(strict=True)]
            if by_name[source]["sha256"] != entry["sha256"] or row["filter"] != "nearest":
                raise ValueError("Unverified sprite or sampler")
            source_names[row["id"]] = source
        for g in clip["geometries"]:
            if g["resource"] is not None:
                g["resource"] = source_names[g["resource"]].split("/")[-1]
        for key, original in SLOTS.get(movie, {}).items():
            results["entrances"][key] = entrance(clip, original)

        if movie.startswith("level_p0"):
            levels[movie] = (clip, info["source"]["translatedRootControl"], source_names)
            continue

        final = compact(clip, lambda name: keep_art(movie, name))
        if movie.startswith("score_info_"):
            # The source has no branch here. Hold its final populated frame.
            final.update(loop=True, loopStartFrame=len(final["frames"]) - 2)
        if movie == "newrecord":
            # The parent score slot first exists at frame 20.
            final["frames"] = [{"nodes": [], "camera": None}] * 20 + final["frames"]
            final["loopStartFrame"] += 20
        key = path.parent.name
        register(key, final, source_names)
        if key == "m1_bg1_clear":
            # Main decorative output may cover the wide host. Keep the shared
            # caption on the fitted canvas so it cannot be cropped by the toolbar.
            register("m1_stage", compact(clip, lambda name: name in STAGE), source_names)

    left, right = levels["level_p01"], levels["level_p02"]
    if sorted(left[2].values()) != sorted(right[2].values()):
        raise ValueError("DJ LEVEL textures disagree")
    for name, section in level_sections(left[:2], right[:2]):
        register("m1_level_" + name, section, left[2])

    pair_backgrounds(clips, textures, by_name)
    for key, final in clips.items():
        used = {g["resource"] for g in final["geometries"] if g["resource"] is not None}
        data = brotli.compress(encode(final), quality=5)
        (root / (key + ".json.br")).write_bytes(data)
        results["clips"][key] = {"textures": sorted(used), "sha256": sha256(data).hexdigest(),
                                 "size": [final["width"], final["height"]], "fps": final["fps"],
                                 "frames": len(final["frames"]) - 1, "loopStart": final.get("loopStartFrame")}
    (root / "timeline.json").write_bytes(encode(results))
    sprites = len(textures) + sum("frame32" in item for item in textures.values())
    print(f"Projected {len(results['clips'])} clips, {sprites} sprites in {len(textures)} texture slots, "
          f"{len(results['entrances'])} entrances.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--library", type=Path, required=True)
    parser.add_argument("--custom", type=Path, required=True, help="Verified Lightning customization library")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--bemani-root", type=Path, required=True)
    parser.add_argument("--image-tools", type=Path, required=True)
    args = parser.parse_args()
    sys.path.insert(0, str(args.image_tools.resolve(strict=True)))
    root = args.output.resolve()
    library = args.library.resolve(strict=True)
    custom = args.custom.resolve(strict=True)
    if root.drive.casefold() in ("c:", "d:") or any(root.is_relative_to(folder) for folder in (library, custom)):
        parser.error("Choose a fresh author directory outside the source libraries")
    root.mkdir(parents=True, exist_ok=False)
    record_sources(library, custom, root / "source", args.bemani_root, args.image_tools)
    project(library, custom, root)


if __name__ == "__main__":
    main()
