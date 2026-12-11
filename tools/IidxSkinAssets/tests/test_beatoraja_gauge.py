import unittest
from pathlib import Path
import sys
from types import SimpleNamespace
from unittest.mock import patch
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from beatoraja_export import Composer
from beatoraja_gauge import compose_gauge_shade, _pulse_palette


class GaugeTests(unittest.TestCase):
    def test_export_keeps_original_fill_with_or_without_an_authored_threshold(self):
        owner = {"id": "owner", "type": "container"}
        clip = {"id": "clip", "type": "clip"}
        fill = {"id": "fill", "type": "sprite", "resource": "bar"}
        marker = {"id": "marker", "type": "sprite", "resource": "line", "properties": {"width": .01}}
        states = {kind: "bar" for kind in ("normal", "easy", "assist-easy", "hard", "ex-hard", "hazard")}
        layout = {"stages": [{"rect": (0, 0, .5, .5)}], "keyAreaHeight": .05, "gaugeHeight": .02}
        author = SimpleNamespace(family="standard", name="Standard")
        for has_marker in (True, False):
            with self.subTest(has_marker=has_marker):
                root = {**owner, "children": [clip, *([marker] if has_marker else [])]}
                binding = {"target": "marker", "property": "x", "source": "gauge.clear-threshold"}
                scene = {"root": root, "bindings": [binding] if has_marker else []}
                frame = SimpleNamespace(scene=scene, templates={})
                recipe = {
                    "family": "standard", "context": {}, "bindings": scene["bindings"], "variants": [],
                    "images": [{"id": key, "src": key, "x": 0, "y": 0, "w": 16, "h": 1} for key in ("bar", "line")],
                    "resource_images": {"bar": "bar", "line": "line"},
                    "bars": [{"ancestors": [root, clip], "sprite_node": fill, "states": states,
                              "hosts": [{"slot": "hud.gauge", "target": {"kind": "stage", "group-logical": 0}}]}],
                    "destinations": [{"node": marker, "ancestors": [root, marker]}] if has_marker else [],
                }
                composer = Composer(author, SimpleNamespace(add_source=None), {}, "p1", {})
                with patch("beatoraja_export.layout_for", return_value=layout), \
                     patch("beatoraja_materials.collect_gauge_materials", return_value=recipe), \
                     patch("beatoraja_feedback.feedback_plan", return_value={"draws": []}):
                    composer.widgets(frame, include_judge=False)
                fills = {g["id"] for g in composer.skin["graph"] if g["src"] == "bar"}
                self.assertEqual(len(fills), 9)
                self.assertEqual([d["id"] for d in composer.skin["destination"]], [g["id"] for g in composer.skin["graph"]])
                self.assertEqual(composer.skin["image"], [])

    def test_boundary_clip_preserves_fixed_art_and_original_tint(self):
        leaf = {"id": "shade", "type": "sprite", "resource": "bar", "properties": {"x": .1, "colour": "#40404080"}}
        inner = {"id": "inner", "type": "clip", "properties": {"x": -.1, "reveal-x": .1}, "children": [leaf]}
        moving = {"id": "moving", "type": "container", "children": [inner]}
        outer = {"id": "outer", "type": "clip", "children": [moving]}
        root = {"id": "root", "type": "container", "children": [outer]}
        scene = {"root": root, "bindings": [
            {"target": "outer", "property": "reveal-x", "source": "gauge.value"},
            {"target": "moving", "property": "x", "source": "gauge.value"}],
            "tracks": [{"target": "shade", "property": "x", "clock": "gauge.value", "keyframes": [
                {"time": 0, "value": .1}, {"time": 1, "value": -.9}]}]}
        recipe = {"family": "lightning", "context": {}, "images": [{"id": "art", "src": "source", "x": 0, "y": 0, "w": 100, "h": 20}],
                  "resource_images": {"bar": "art"}, "bars": [{"ancestors": [root, outer],
                      "hosts": [{"slot": "hud.gauge", "target": {"kind": "stage", "group-logical": 0}}]}]}
        result = compose_gauge_shade(recipe, SimpleNamespace(scene=scene), [(10, 20, 100, 20)], 720)
        points = result["destination"][0]["dst"]
        self.assertEqual([(p['x'], p['y'], p['w'], p['h']) for p in points], [(10, 680, 100, 20)] * 3)
        self.assertEqual([(p['clip_x'], p['clip_w']) for p in points], [(10, 0), (10, 10), (100, 10)])
        self.assertEqual([(p['r'], p['a']) for p in points], [(64, 128)] * 3)
        self.assertIn('main_state.gauge()/100', str(result['destination'][0]['timer']))

    def test_pulse_palette_preserves_rgb_and_reuses_identical_pixels(self):
        original = Image.new('RGBA', (2, 1))
        original.putdata([(20, 30, 40, 128), (50, 60, 70, 255)])
        saved = []
        def save(image):
            saved.append(image.copy())
            return 'atlas'
        sink = SimpleNamespace(_gauge_pulse_palettes={}, add_raster=save)
        image = {'src': 'original', 'x': 0, 'y': 0, 'w': 2, 'h': 1}
        track = {'clock': 'timing.time', 'property': 'opacity', 'loop': True, 'keyframes': [
            {'time': 0, 'value': .2}, {'time': 200, 'value': 1}, {'time': 400, 'value': .2}]}
        with patch('beatoraja_gauge._pixels', return_value=original) as pixels:
            a, first = _pulse_palette(image, track, sink, 'a')
            b, second = _pulse_palette(image, track, sink, 'b')
        self.assertEqual(pixels.call_count, 1)
        self.assertEqual(len(saved), 1)
        self.assertEqual(saved[0].getpixel((0, 0)), (20, 30, 40, 26))
        self.assertEqual(saved[0].getpixel((0, 204)), (20, 30, 40, 128))
        self.assertEqual(saved[0].getpixel((1, 0)), (50, 60, 70, 51))
        self.assertEqual(len(a), 205)
        self.assertEqual([i['src'] for i in a], [i['src'] for i in b])
        self.assertNotEqual(first['images'], second['images'])


if __name__ == "__main__":
    unittest.main()
