// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class FirstRunOverlayImportFromStableOmsStrings
    {
        private const string prefix = @"osu.Game.Localisation.FirstRunOverlayImportFromStableScreen";

        /// <summary>
        /// "导入"
        /// </summary>
        public static LocalisableString Header => new TranslatableString(getKey(@"header"), @"导入");

        /// <summary>
        /// "Add your BMS folder or your osu!mania Songs folder, then choose “Scan this library” beside it. When the scan finishes, open song select to play. OMS reads the charts from their original folder."
        /// </summary>
        public static LocalisableString Description => new TranslatableString(getKey(@"description"), @"Add your BMS folder or your osu!mania Songs folder, then choose “Scan this library” beside it. When the scan finishes, open song select to play. OMS reads the charts from their original folder.");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
