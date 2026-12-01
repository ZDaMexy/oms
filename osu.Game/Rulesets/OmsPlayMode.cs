// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using osu.Game.Beatmaps;

namespace osu.Game.Rulesets
{
    /// <summary>OMS play entry points. Stored beatmaps and scores continue to use their engine ruleset.</summary>
    public enum OmsPlayMode
    {
        Mania,
        Bms5K,
        Bms7K,
        Bms14K,
        Pms9K,
    }

    public static class OmsPlayModeExtensions
    {
        public static string DisplayName(this OmsPlayMode mode) => mode switch
        {
            OmsPlayMode.Mania => "osu!mania",
            OmsPlayMode.Bms5K => "BMS (5K)",
            OmsPlayMode.Bms7K => "BMS (7K)",
            OmsPlayMode.Bms14K => "BMS (14K)",
            OmsPlayMode.Pms9K => "PMS (9K)",
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };

        public static string RulesetShortName(this OmsPlayMode mode) => mode == OmsPlayMode.Mania ? "mania" : "bms";

        public static int? GetKeyCount(this OmsPlayMode mode) => mode switch
        {
            OmsPlayMode.Bms5K => 5,
            OmsPlayMode.Bms7K => 7,
            OmsPlayMode.Bms14K => 14,
            OmsPlayMode.Pms9K => 9,
            _ => null,
        };

        public static OmsPlayMode? FromBmsKeyCount(int keyCount) => keyCount switch
        {
            5 => OmsPlayMode.Bms5K,
            7 => OmsPlayMode.Bms7K,
            14 => OmsPlayMode.Bms14K,
            9 => OmsPlayMode.Pms9K,
            _ => null,
        };

        public static OmsPlayMode? GetNativeMode(this IBeatmapInfo beatmap) => beatmap.Ruleset.ShortName switch
        {
            "mania" => OmsPlayMode.Mania,
            // The BMS decoder persists the base (non-scratch) key count as CircleSize for both 9K variants.
            "bms" => FromBmsKeyCount((int)Math.Round(beatmap.Difficulty.CircleSize)),
            _ => null,
        };
    }
}
