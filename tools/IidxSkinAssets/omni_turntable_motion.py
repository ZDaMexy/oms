"""Upgrade the selected turntable contributions of an existing Standard or Lightning OMS skin."""

import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import re
import tempfile
from zipfile import ZipFile


CATALOG = "gameplay/content.json"
CONTENT_PATH = re.compile(r"config/s([0-9a-f]{64})\.json")


def encode(document):
    return json.dumps(document, separators=(",", ":"), ensure_ascii=False, allow_nan=False).encode("utf-8")


def nodes(node):
    yield node
    for child in node["children"]:
        yield from nodes(child)


def upgrade_scene(scene):
    """Keep the original sprite, pivot, quad, handedness and logical player group."""
    all_nodes = [node for root in [scene["root"], *(t["root"] for t in scene["templates"])] for node in nodes(root)]
    by_id = {node["id"]: node for node in all_nodes}
    parent = {child["id"]: node["id"] for node in all_nodes for child in node["children"]}
    tracks = scene["tracks"]
    rotations = {track["target"]: track for track in tracks if track["property"] == "rotation"}
    if len(rotations) != sum(track["property"] == "rotation" for track in tracks):
        raise ValueError("Multiple rotation owners on a turntable component")

    replaced, removed, signs = {}, set(), Counter()
    for target, track in rotations.items():
        match = re.fullmatch(r"input\.motion-revolutions-([12])", track.get("clock", ""))
        if not match:
            continue
        group = match[1]
        sprite = by_id[target]
        keys = [(key["time"], key["value"]) for key in track["keyframes"]]
        if (sprite["type"] not in ("sprite", "projective-sprite") or not sprite.get("resource")
                or sprite["properties"].get("origin") != "centre" or track["type"] != "tween"
                or track["easing"] != "linear" or not track["loop"]
                or keys not in ([(0, 0), (1, 360)], [(0, 0), (1, -360)])):
            raise ValueError(f"Unsupported pivot or rotation on {target}")
        replaced[target] = "input.turntable-revolutions-" + group
        signs[(group, keys[1][1])] += 1

        # Lightning's original container pair contributes counts and idle spin.
        # Leave both transforms in place, since the outer container owns the centre in scene space.
        counts = parent.get(target)
        if counts in rotations:
            idle = parent.get(counts)
            if rotations[counts].get("clock") != "input.motion-counts-" + group or idle not in rotations or rotations[idle].get("clock") != "timing.time":
                raise ValueError(f"Unexpected legacy motor hierarchy on {target}")
            removed.update((counts, idle))

    if not replaced or set(rotations) != set(replaced) | removed:
        raise ValueError("The turntable scene contains an unrecognised rotation")
    for target, clock in replaced.items():
        rotations[target]["clock"] = clock
    scene["tracks"] = [track for track in tracks if not (track["property"] == "rotation" and track["target"] in removed)]
    return {"rotors": len(replaced), "removedMotorTracks": len(removed),
            "groupEndAngles": {f"{group}:{angle}": count for (group, angle), count in sorted(signs.items())}}


def write_package(source, output):
    """Build from the existing OSK. The original package and any earlier delivery stay intact."""
    catalog_paths = {}
    changes = {}
    scenes = []
    with ZipFile(source) as original:
        names = original.namelist()
        if len(set(names)) != len(names):
            raise ValueError("Duplicate paths in source package")
        catalog = json.loads(original.read(CATALOG))
        turntable, = (module for module in catalog["modules"] if module["id"] == "turntable")
        for choice in turntable["choices"]:
            for branch in [choice, *choice.get("variants", [])]:
                old = branch["scene"]
                if old not in catalog_paths:
                    raw = original.read(old)
                    document = json.loads(raw)
                    evidence = upgrade_scene(document)
                    updated = encode(document)
                    hashed = CONTENT_PATH.fullmatch(old)
                    new = old
                    if hashed:
                        if hashed[1] != hashlib.sha256(raw).hexdigest():
                            raise ValueError(f"Invalid content-addressed source scene {old}")
                        new = f"config/s{hashlib.sha256(updated).hexdigest()}.json"
                        if new in names or new in catalog_paths.values():
                            raise ValueError(f"Content path collision: {new}")
                    catalog_paths[old] = new
                    changes[old] = updated
                    scenes.append({"source": old, "output": new, **evidence})
                branch["scene"] = catalog_paths[old]
        if any(old != new for old, new in catalog_paths.items()):
            changes[CATALOG] = encode(catalog)

        # Publish a complete archive or leave the destination free for a retry.
        with tempfile.TemporaryDirectory(dir=output.parent) as temporary:
            archive = Path(temporary, "skin.osk")
            with ZipFile(archive, "x") as result:
                for entry in original.infolist():
                    old = entry.filename
                    data = changes[old] if old in changes else original.read(entry)
                    entry.filename = catalog_paths.get(old, old)
                    result.writestr(entry, data)
            output.hardlink_to(archive)

    with source.open("rb") as before, output.open("rb") as after:
        return {"source": source.name, "sourceSha256": hashlib.file_digest(before, "sha256").hexdigest(),
                "package": output.name, "sha256": hashlib.file_digest(after, "sha256").hexdigest(),
                "bytes": output.stat().st_size, "archiveMembers": len(names),
                "turntableChoices": len(turntable["choices"]), "scenes": scenes}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    print(json.dumps(write_package(args.source, args.output), indent=2))
