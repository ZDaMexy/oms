"""Separate full-combo eligibility from completion time in the local Lightning author package."""

import argparse
from copy import copy
from hashlib import sha256
import json
from pathlib import Path
from zipfile import ZipFile

from lighting_package_compaction import json_bytes


def full_combo_root(identifier):
    # Visible and opacity both drive Alpha. An unconditional gameplay.complete
    # track on the gate itself can re-light a miss on the very next update.
    clip = {"id": identifier + ".clip", "type": "recorded-animation", "animation": identifier,
            "target": {"kind": "global"}, "blend": "inherit", "properties": {}, "effects": [], "children": []}
    return {"id": identifier, "type": "container", "slot": "decoration", "target": {"kind": "global"},
            "blend": "inherit", "properties": {"visible": False, "z": -100}, "effects": [], "children": [clip]}


def correct_full_combo_scene(scene):
    """Accept only the three verified marker consumers, including shortened local IDs."""
    templates = {item["id"]: item for item in scene["templates"]}
    instances = {item["template"]: item["material"] for item in scene["instances"]}
    bindings = {item["target"]: item for item in scene["bindings"]}
    tracks = {item["target"]: item for item in scene["tracks"]}
    if (any(len(scene[field]) != 3 for field in ("templates", "instances", "bindings", "tracks"))
            or len(templates) != 3 or instances.keys() != templates.keys() or scene["variants"] or scene["stateMachines"]):
        raise ValueError("Expected three distinct full-combo layout templates and their selectors")
    slots, gates = [], []
    for key, template in templates.items():
        original = template["root"]
        identifier = original["id"]
        layout = identifier.removeprefix("omni.fc.")
        if (layout not in ("p1", "p2", "dp") or identifier != "omni.fc." + layout
                or (scene["root"]["id"] == "omni.fc.root" and key != identifier + ".template")
                or instances[key] != {"slot": "decoration", "resource": f"markers/frame-{layout}-information"}):
            raise ValueError("Expected a full-combo layout with its own frame marker")
        gate = full_combo_root(identifier)
        clip = gate["children"][0]
        legacy = dict(gate, type="recorded-animation", animation=identifier, children=[])
        if "slot" not in original:
            del legacy["slot"]
            slots.append(identifier)
        if original == gate:
            target = clip["id"]
        elif original == legacy:
            gates.append(identifier)
            target = identifier
        else:
            raise ValueError("Unexpected full-combo node, slot or animation")
        binding = bindings.pop(identifier, {})
        track = tracks.pop(target, {})
        frames = track.get("keyframes", [])
        if (binding.get("source") != "gameplay.full-combo" or binding.get("property") != "visible"
                or track.get("type") != "tween" or track.get("property") != "opacity" or track.get("easing") != "step"
                or track.get("loop") is not False or track.get("trigger") != "gameplay.complete"
                or [(f["time"], f["value"]) for f in frames] != [(0, 1), (scene["completionOutro"], 0)]):
            raise ValueError("Full-combo visibility or terminal-empty lifecycle is not the original contract")
        if target == identifier:
            template["root"] = gate
            track["target"] = clip["id"]
    return {"fullComboSlotRoots": slots, "fullComboGateRoots": gates}


def correct_archive(source, output):
    """Upgrade the compact gameplay parent before appending a scorecard. Never modify it in place."""
    with ZipFile(source) as parent:
        files = parent.infolist()
        paths = {entry.filename.casefold() for entry in files}
        if len(paths) != len(files) or "skin-pages.json" in paths or "resultsv2.json" in paths:
            raise ValueError("Expected the original gameplay parent with unique paths and no scorecard")
        header = json.loads(parent.read("gameplay-skin.json"))
        catalog_path = header["contentCatalog"]
        catalog = json.loads(parent.read(catalog_path))
        module, = (item for item in catalog["modules"] if item["id"] == "full-combo")
        choices = module["choices"]
        if sorted(c["value"] for c in choices) != [f"fc{i:02}" for i in range(25)] or any(c.get("variants") for c in choices):
            raise ValueError("Expected all 25 original Lightning full-combo choices")
        changes = {}
        for path in sorted({c["scene"] for c in choices}):
            before = parent.read(path)
            if path != "config/s" + sha256(before).hexdigest() + ".json":
                raise ValueError("The compact scene path must match its content")
            scene = json.loads(before)
            if correct_full_combo_scene(scene)["fullComboGateRoots"]:
                data = json_bytes(scene)
                changes[path] = ("config/s" + sha256(data).hexdigest() + ".json", data)
        if not changes:
            raise ValueError("The parent already has independent full-combo gates")
        for item in choices:
            if item["scene"] in changes:
                item["scene"] = changes[item["scene"]][0]
        if any(item.get("scene") in changes for m in catalog["modules"] for c in m["choices"] for item in (c, *c.get("variants", []))):
            raise ValueError("A scene is also referenced outside the full-combo choices")
        changes[catalog_path] = (catalog_path, json_bytes(catalog))
        destinations = [changes[p][0] if p in changes else p for p in parent.namelist()]
        if len(set(p.casefold() for p in destinations)) != len(files):
            raise ValueError("A replacement would collide with another archive member")
        with ZipFile(output, "x") as out:
            for entry, dest in zip(files, destinations):
                info = copy(entry)
                info.filename = info.orig_filename = dest
                out.writestr(info, changes[entry.filename][1] if entry.filename in changes else parent.read(entry))
        with ZipFile(output) as result:
            if result.namelist() != destinations:
                raise ValueError("The upgraded archive member order changed")
            for original, dest in zip(parent.namelist(), destinations):
                expected = changes[original][1] if original in changes else parent.read(original)
                if result.read(dest) != expected:
                    raise ValueError("Readback differs: " + dest)
    return {"preservedMembers": len(files) - len(changes), "changed": {old: new for old, (new, _) in changes.items()}}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    print(json.dumps(correct_archive(args.input, args.output), indent=2))
