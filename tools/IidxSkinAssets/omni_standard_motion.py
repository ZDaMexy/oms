"""Recover original decorative motion from retained Standard author libraries.

This tool makes fresh author-side metadata and keeps each supplier's namespace.
It never writes back to a retained archive, its sprite bank or its control files.
"""

import argparse
import json
from pathlib import Path
import re
import sys

import build_customization_catalog as catalog
from omni_result_motion import compact, encode


# Retained source surfaces, selected for their ornament only. This is a
# different timeline from the missing result package of any of these games.
DECOR = (
    ("m20_rings", "20/title", "logo_taiki", r"c_.*|laser_.*|lens_f"),
    ("m21_sparks", "21/title", "x_particle_bg", r"title_bg01|particle_r"),
    ("m22_present", "22/title", "x_bg_00", r"bg_.*"),
    ("m22_future", "22/title", "x_bg_01", r"bg_.*"),
    ("m22_rays", "22/title", "x_ray_center_loop", r"ray_center_loop|particle"),
    ("m23_rail", "24/title", "logo_taiki", r"title_bg0[12]|map_line0[1-4]|title_glow_blue|move_light_effect_1|stop_point|tran_mark|scroll_bg0[12]"),
    ("m24_ink", "24/0/title", "logo_taiki", r"edge_shadow|hdr_light|horizon_light.*|op_fude[1-3]|mesh_bg_boke"),
    ("m25_wind", "26/1/basic_frame", "frame03_full_year", r"air_dot_white|air_race_.*_bg|bg_area_dot"),
    ("m25_engine", "26/1/basic_frame", "frame01", r"main_frame.*|frame_glow_blue"),
    ("m26_delta", "26/0/common", "x_dlbg", r"dl_(?:blur|delta|glow|gra|shield)_.*"),
    ("m26_frame", "26/0/basic_frame", "frame03", r"delta_pattern_.*|frame_glow_oran"),
)


def recover(source, package, target, parser_types):
    from PIL import Image

    library = catalog.read_json(source / "library.json")
    if library["status"] != "complete" or library["sourceMetadataUnchanged"] is not True:
        raise ValueError("Incomplete original Standard library")
    archive, = [item for item in library["packages"] if item["source"].split("graphic/")[-1] == package + ".ifs"]
    name = archive["source"]
    if catalog.sha(catalog.inside(source / "source-copies", name)) != archive["sha256"]:
        raise ValueError(f"Original package changed: {package}")
    target.mkdir(parents=True, exist_ok=False)
    original = catalog.inside(source / "packages", Path(name).with_suffix(""))
    for folder in ("raw", "sprites"):
        catalog.copy_tree(catalog.inside(original, folder), target / folder, original)
    rows = catalog.textures_for(target / "raw", target / "sprites", name, target, Image)
    retained = {row["name"]: row for row in library["textures"] if row["package"] == name}
    if len(rows) != len(retained) or any(row[field] != retained[row["name"]][field]
                                        for row in rows for field in ("sha256", "imageRect", "uvRect")):
        raise ValueError(f"Sprite or UV mismatch: {package}")

    catalog.parse_controls(target / "raw", target / "author", target, parser_types)
    item = dict(source=name, authorData="author/package.json", sha256=archive["sha256"])
    catalog.write_json(target / "library.json", dict(status="complete", sourceMetadataUnchanged=True, packages=[item], textures=rows))


def record(libraries, root, bemani, image_tools):
    from export_customization_animations import export_clip

    parser_types = catalog.load_afp_parser(bemani)
    for bank in dict.fromkeys(bank for _, bank, _, _ in DECOR):
        family, package = bank.split("/", 1)
        recover(libraries[family], package, root / "controls" / bank, parser_types)
    for key, bank, movie, _ in DECOR:
        library = root / "controls" / bank
        data = catalog.read_json(library / "author/package.json")
        selected, = [row for row in data["movies"] if row["name"] == movie]
        if not selected["parsed"] or selected["unknownPlacements"]:
            raise ValueError(f"Unresolved source placement in {key}")
        source = catalog.read_json(library / "library.json")["packages"][0]["source"]
        # Some decorative children have no control at all. The choice to repeat
        # their full local duration belongs to this scorecard.
        native = "loop" in selected["labels"]
        export_clip(library, source, movie, root / "source", bemani_root=bemani, image_tools=image_tools,
                    prefix=key, loop=not native, trigger="gameplay.attach", playback_loop=native)
        print("Recorded", key, flush=True)


def project(root):
    import brotli

    textures, aliases, clips = {}, {}, {}
    for key, bank, movie, keep in DECOR:
        path = root / "source" / key
        info = catalog.read_json(path / "export.json")
        clip_path = path / "clip.json.br"
        library = root / "controls" / bank
        data = catalog.read_json(library / "library.json")
        if (catalog.sha(clip_path) != info["receipt"]["clipSHA256"] or info["source"]["movie"] != movie
                or info["receipt"]["sourceArchiveSHA256"] != data["packages"][0]["sha256"] or info["receipt"]["warnings"]
                or info["source"]["stage"] != [0, 0, 1280, 720]):
            raise ValueError(f"Unexpected decorative source: {key}")

        # Distinct names (including glow and orb) can have identical pixels.
        # Resolve the original path before collapsing identical texture bytes.
        source = {catalog.inside(library, row["sprite"]): row for row in data["textures"]}
        files = {item["path"]: item for item in info["files"]}
        names = {}
        for resource in info["resources"]:
            receipt = files[resource["path"]]
            art = source[Path(receipt["source"]).resolve(strict=True)]
            if art["sha256"] != receipt["sha256"]:
                raise ValueError(f"Unverified texture association: {key}")
            names[resource["id"]] = (Path(art["name"]).stem, art["sha256"], resource["filter"])

        raw = json.loads(brotli.decompress(clip_path.read_bytes()))
        final = compact(raw, lambda token: token is not None and re.fullmatch(keep, names[token][0]))
        used = set()
        for geometry in final["geometries"]:
            sprite, digest, filtering = names[geometry["resource"]]
            token = aliases.setdefault((bank, digest, filtering), f"s{len(aliases)}")
            textures.setdefault(token, {"source": bank + "/" + sprite, "sha256": digest, "filter": filtering})
            geometry["resource"] = token
            used.add(token)

        destination = root / (key + ".json.br")
        destination.write_bytes(brotli.compress(encode(final), quality=5))
        clips[key] = dict(textures=sorted(used), sha256=catalog.sha(destination), size=[final["width"], final["height"]],
                          fps=final["fps"], frames=len(final["frames"]) - 1, loopStart=final.get("loopStartFrame"))
    (root / "timeline.json").write_bytes(encode(dict(clips=clips, textures=textures, entrances={})))
    print(f"Projected {len(clips)} Standard decorations and {len(textures)} original textures.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--library", action="append", required=True, metavar="BANK=DIR")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--bemani-root", type=Path, required=True)
    parser.add_argument("--image-tools", type=Path, required=True)
    args = parser.parse_args()
    libraries = {key: Path(folder).resolve(strict=True) for key, folder in (item.split("=", 1) for item in args.library)}
    if set(libraries) != {"20", "21", "22", "24", "26"} or len(args.library) != len(libraries):
        parser.error("Supply each of the five retained Standard banks once")
    sys.path.insert(0, str(args.image_tools.resolve(strict=True)))
    root = args.output.resolve()
    if root.drive.casefold() in ("c:", "d:") or any(root.is_relative_to(lib) for lib in libraries.values()):
        parser.error("Choose a fresh author directory outside the source libraries")
    root.mkdir(parents=True, exist_ok=False)
    record(libraries, root, args.bemani_root.resolve(strict=True), args.image_tools.resolve(strict=True))
    project(root)


if __name__ == "__main__":
    main()
