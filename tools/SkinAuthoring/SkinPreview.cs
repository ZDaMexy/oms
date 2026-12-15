// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Text.Json;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace SkinAuthoring
{
    /// <summary>Offline author artwork contact sheet, explicitly labelled rather than represented as a gameplay capture.</summary>
    internal static class SkinPreview
    {
        private static readonly JsonSerializerOptions json_options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        public static void Create(string root, string output)
        {
            var profile = JsonSerializer.Deserialize<AuthorProfile>(File.ReadAllText(Path.Combine(root, "author.json")), json_options)!;
            bool catalogNotes = profile.UsesNoteCatalog(root);
            using var image = new Image<Rgba32>(1600, 1000, new Rgba32(7, 11, 19));
            text(image, profile.Complex ? "OMS COMPLEX / ASTRAL" : profile.Name.ToUpperInvariant(), 55, 45, 5, new Rgba32(233, 242, 251));
            text(image, "BMS", 65, 124, 3, new Rgba32(82, 223, 223));
            text(image, "MANIA", 850, 124, 3, new Rgba32(191, 154, 255));
            rect(image, 54, 106, 1492, 2, new Rgba32(67, 90, 110));
            foreach ((string ruleset, int panel, int count) in new[] { ("bms", 65, 8), ("mania", 850, 7) })
            {
                bool compactBms = profile.CompactLayout && ruleset == "bms";
                int top = 235, stageWidth = ruleset == "bms" ? 650 : 580;
                int fieldHeight = compactBms ? 550 : 590;
                int keyHeight = compactBms ? 90 : 54;
                if (profile.Complex)
                {
                    blit(image, Path.Combine(root, "scene", "console.png"), panel, 159, stageWidth, 62);
                    text(image, "ASTRAL", panel + 12, 170, 2, new Rgba32(255, 211, 138));
                    text(image, "READY", panel + 12, 201, 1, new Rgba32(166, 181, 201));
                    text(image, "SCORE", panel + 145, 167, 1, new Rgba32(145, 161, 185));
                    text(image, "0874200", panel + 145, 191, 2, new Rgba32(233, 243, 255));
                    text(image, "ACCURACY", panel + 255, 167, 1, new Rgba32(145, 161, 185));
                    text(image, "99.50%", panel + 255, 192, 2, new Rgba32(233, 243, 255));
                    text(image, "COMBO", panel + 355, 167, 1, new Rgba32(145, 161, 185));
                    text(image, "128", panel + 355, 191, 2, new Rgba32(255, 211, 138));
                    text(image, "BPM 150", panel + 445, 192, 2, new Rgba32(192, 206, 224));
                    rect(image, panel, 224, stageWidth * 2 / 5, 2, new Rgba32(255, 211, 138));
                    rect(image, panel, 229, stageWidth * 3 / 4, 2, new Rgba32(82, 223, 223));
                }
                string notes = Path.Combine(root, catalogNotes ? "notes" : ruleset);
                if (catalogNotes)
                    blit(image, Path.Combine(root, ruleset, "plate.png"), panel - 6, top, stageWidth + 12, 660);
                else
                    blit(image, Path.Combine(root, ruleset, compactBms ? "stage.png" : "plate.png"), panel, top, stageWidth, 660);
                if (compactBms)
                    rect(image, panel, top + fieldHeight, stageWidth, keyHeight, new Rgba32(11, 16, 25));
                for (int lane = 0; lane < count; lane++)
                {
                    string role = ruleset == "bms"
                        ? lane == 0 ? "scratch" : lane % 2 == 0 ? "accent" : "white"
                        : lane == 3 ? "special" : Math.Min(lane, count - 1 - lane) % 2 == 0 ? "white" : "accent";
                    int x = panel + (int)Math.Round(stageWidth * laneEdge(lane, count, compactBms));
                    int laneWidth = panel + (int)Math.Round(stageWidth * laneEdge(lane + 1, count, compactBms)) - x;
                    string laneImage = compactBms ? $"lane-{role}.png" : "lane.png";
                    string dividerImage = compactBms && role != "white" ? $"divider-{role}.png" : "divider.png";
                    blit(image, Path.Combine(root, ruleset, laneImage), x, top, laneWidth, fieldHeight);
                    blit(image, Path.Combine(root, ruleset, dividerImage), x, top, laneWidth, fieldHeight);
                    // Keep the longer samples above the unframed judgement label.
                    bool hold = lane % 3 == 1;
                    int noteY = top + 50 + lane * 61 % (hold ? 150 : 420);
                    if (hold)
                    {
                        blit(image, Path.Combine(notes, $"body-{role}.png"), x, noteY, laneWidth - 1, 210);
                        blit(image, Path.Combine(notes, $"head-{role}.png"), x, noteY + 200, laneWidth - 1, 19);
                        blit(image, Path.Combine(notes, $"tail-{role}.png"), x, noteY - 2, laneWidth - 1, 19);
                    }
                    else
                    {
                        string note = Path.Combine(notes, $"note-{role}.png");
                        blit(image, note, x, noteY, laneWidth - 1, 19);
                        int repeatedNoteY = compactBms ? Math.Min(noteY + 170, top + fieldHeight - 30) : noteY + 170;
                        blit(image, note, x, repeatedNoteY, laneWidth - 1, 19);
                    }
                    if (compactBms && lane == 0)
                    {
                        int diameter = Math.Min(laneWidth, keyHeight) - 8;
                        blit(image, Path.Combine(root, ruleset, "scratch-platter.png"),
                            x + (laneWidth - diameter) / 2, top + fieldHeight + (keyHeight - diameter) / 2, diameter, diameter);
                    }
                    else
                        blit(image, Path.Combine(root, ruleset, $"key-{role}.png"), x, top + fieldHeight, laneWidth - 1, keyHeight);
                }
                for (int bar = 0; bar < 4; bar++)
                    blit(image, Path.Combine(root, ruleset, "bar.png"), panel, compactBms ? top + 70 + bar * (fieldHeight - 90) / 4 : top + 100 + bar * 140, stageWidth, 16);
                if (!catalogNotes)
                    blit(image, Path.Combine(root, ruleset, "frame.png"), panel - 6, top, stageWidth + 12, 660);
                if (compactBms)
                {
                    blit(image, Path.Combine(root, ruleset, "judgement-line.png"), panel, top + fieldHeight - 2, stageWidth, 2);
                    const int gaugeTop = 896;
                    const int gaugeHeight = 34;
                    rect(image, panel, gaugeTop, stageWidth, gaugeHeight, new Rgba32(8, 11, 15));
                    blit(image, Path.Combine(root, "scene", "gauge-frame.png"), panel, gaugeTop, stageWidth, gaugeHeight);
                    blit(image, Path.Combine(root, "scene", "gauge-cells.png"), panel + 10, gaugeTop + 17, stageWidth - 20, 13);
                }
                else
                {
                    blit(image, Path.Combine(root, ruleset, "target.png"), panel, top + fieldHeight - 9, stageWidth, 26);
                    blit(image, Path.Combine(root, ruleset, "gauge.png"), panel, 922, stageWidth * 3 / 4, 12);
                }
                text(image, "PERFECT", panel + stageWidth / 2 - 70, 675, 3, new Rgba32(243, 247, 255));
                text(image, "128", panel + stageWidth / 2 - 27, 720, 3, new Rgba32(243, 247, 255));
                if (!profile.Complex)
                {
                    int informationTop = compactBms ? 937 : 159;
                    rect(image, panel, informationTop, stageWidth, 35, new Rgba32(12, 18, 27));
                    text(image, "SCORE", panel + 12, informationTop + 2, 1, new Rgba32(145, 161, 185));
                    text(image, "0874200", panel + 12, informationTop + 14, 2, new Rgba32(233, 243, 255));
                    text(image, "ACCURACY", panel + 205, informationTop + 2, 1, new Rgba32(145, 161, 185));
                    text(image, "99.50%", panel + 205, informationTop + 14, 2, new Rgba32(233, 243, 255));
                    if (!profile.CompactLayout)
                    {
                        text(image, "COMBO", panel + 370, informationTop + 2, 1, new Rgba32(145, 161, 185));
                        text(image, "128", panel + 370, informationTop + 14, 2, new Rgba32(233, 243, 255));
                    }
                    text(image, "BPM 150", panel + 455, informationTop + 14, 2, new Rgba32(192, 206, 224));
                    rect(image, panel, informationTop + 34, stageWidth * 2 / 5, 2, new Rgba32(163, 183, 203));
                }
                if (profile.Complex)
                {
                    blit(image, Path.Combine(root, "scene", "orbit.png"), panel + stageWidth + 14, 370, 60, 60);
                    blit(image, Path.Combine(root, "scene", "prism.png"), panel + stageWidth + 29, 385, 30, 30);
                    for (int bar = 0; bar < 4; bar++)
                        rect(image, panel + stageWidth + 20 + 11 * bar, 545 + 12 * bar, 5, 78 - 12 * bar, new Rgba32(82, 223, 223, 150));
                }
            }
            text(image, "AUTHOR ARTWORK SHEET / NOT A GAMEPLAY CAPTURE", 55, 980, 2, new Rgba32(146, 159, 178));
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            image.SaveAsPng(output);
            Console.WriteLine($"作者设计预览（并非游戏截图）：{output}");
        }

        private static double laneEdge(int lane, int count, bool compactBms)
        {
            if (!compactBms)
                return lane / (double)count;

            const double scratch = 1.7037037;
            const double dark = 0.7777778;
            const double total = scratch + 4 + 3 * dark;
            if (lane == 0)
                return 0;

            int ordinary = lane - 1;
            return (scratch + (ordinary + 1) / 2 + ordinary / 2 * dark) / total;
        }

        private static void rect(Image<Rgba32> target, int left, int top, int width, int height, Rgba32 colour)
        {
            for (int y = Math.Max(0, top); y < Math.Min(target.Height, top + height); y++)
                for (int x = Math.Max(0, left); x < Math.Min(target.Width, left + width); x++)
                    target[x, y] = colour;
        }

        private static void blit(Image<Rgba32> target, string path, int left, int top, int width, int height)
        {
            using var source = Image.Load<Rgba32>(path);
            for (int y = Math.Max(0, top); y < Math.Min(target.Height, top + height); y++)
                for (int x = Math.Max(0, left); x < Math.Min(target.Width, left + width); x++)
                {
                    Rgba32 pixel = source[(x - left) * source.Width / width, (y - top) * source.Height / height];
                    Rgba32 under = target[x, y];
                    float alpha = pixel.A / 255f;
                    target[x, y] = new Rgba32((byte)(under.R * (1 - alpha) + pixel.R * alpha), (byte)(under.G * (1 - alpha) + pixel.G * alpha), (byte)(under.B * (1 - alpha) + pixel.B * alpha));
                }
        }

        private static void text(Image<Rgba32> target, string content, int left, int top, int size, Rgba32 colour)
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789/";
            string[] glyphs = {
                "0111010001111111000110001", "1111010001111101000111110", "0111110000100001000001111", "1111010001100011000111110", "1111110000111101000011111", "1111110000111101000010000", "0111110000101111000101111", "1000110001111111000110001", "1111100100001000010011111", "0011100010000101001001100", "1000110010111001001010001", "1000010000100001000011111", "1000111011101011000110001", "1000111001101011001110001", "0111010001100011000101110", "1111010001111101000010000", "0111010001101011001001101", "1111010001111101001010001", "0111110000011100000111110", "1111100100001000010000100", "1000110001100011000101110", "1000110001100010101000100", "1000110001101011101110001", "1000101010001000101010001", "1000101010001000010000100", "1111100010001000100011111", "0111010011101011100101110", "0010001100001000010001110", "0111010001000100010011111", "1111000001001100000111110", "1001010010111110001000010", "1111110000111100000111110", "0111010000111101000101110", "1111100010001000100001000", "0111010001011101000101110", "0111010001011110000101110", "0000100010001000100010000"
            };
            foreach (char character in content)
            {
                int index = alphabet.IndexOf(character);
                string? punctuation = character switch { '.' => "0000000000000000011000110", '%' => "1100111010001000101110011", _ => null };
                if (punctuation != null)
                    for (int i = 0; i < 25; i++)
                        if (punctuation[i] == '1')
                            rect(target, left + i % 5 * size, top + i / 5 * size, size, size, colour);
                if (index >= 0)
                    for (int i = 0; i < 25; i++)
                        if (glyphs[index][i] == '1')
                            rect(target, left + i % 5 * size, top + i / 5 * size, size, size, colour);
                left += 6 * size;
            }
        }
    }
}
