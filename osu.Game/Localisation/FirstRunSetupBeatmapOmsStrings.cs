// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class FirstRunSetupBeatmapOmsStrings
    {
        private const string prefix = @"osu.Game.Localisation.FirstRunSetupBeatmapScreen";

        /// <summary>
        /// "Get beatmaps"
        /// </summary>
        public static LocalisableString Header => new TranslatableString(getKey("header"), "Get beatmaps");

        /// <summary>
        /// "You can also download beatmaps from these websites."
        /// </summary>
        public static LocalisableString Description => new TranslatableString(getKey("description"), "You can also download beatmaps from these websites.");

        /// <summary>
        /// "osu!mania"
        /// </summary>
        public static LocalisableString ManiaHeader => new TranslatableString(getKey("mania_header"), "osu!mania");

        /// <summary>
        /// "Open the osu! beatmap listing"
        /// </summary>
        public static LocalisableString ManiaOfficialButton => new TranslatableString(getKey("mania_official_button"), "Open the osu! beatmap listing");

        /// <summary>
        /// "Open the Sayobot mirror"
        /// </summary>
        public static LocalisableString ManiaSayobotButton => new TranslatableString(getKey("mania_sayobot_button"), "Open the Sayobot mirror");

        /// <summary>
        /// "BMS / PMS"
        /// </summary>
        public static LocalisableString BmsHeader => new TranslatableString(getKey("bms_header"), "BMS / PMS");

        /// <summary>
        /// "Open Hakula BMS"
        /// </summary>
        public static LocalisableString BmsDownloadButton => new TranslatableString(getKey("bms_download_button"), "Open Hakula BMS");

        /// <summary>
        /// "For manual downloads, extract osu!mania beatmaps to chartmania and BMS or PMS charts to chartbms in your OMS data folder. Under Settings → Maintenance → Internal Library, choose “Scan Internal Libraries (Incremental)”."
        /// </summary>
        public static LocalisableString ImportInstructions => new TranslatableString(getKey("import_instructions"), "For manual downloads, extract osu!mania beatmaps to chartmania and BMS or PMS charts to chartbms in your OMS data folder. Under Settings → Maintenance → Internal Library, choose “Scan Internal Libraries (Incremental)”.");

        /// <summary>
        /// "These sites are independent of OMS. Site owners can contact the developers to remove a link."
        /// </summary>
        public static LocalisableString ExternalLinkDisclaimer => new TranslatableString(getKey("external_link_disclaimer"), "These sites are independent of OMS. Site owners can contact the developers to remove a link.");

        /// <summary>
        /// "Playable beatmap sets: {0}"
        /// </summary>
        public static LocalisableString CurrentlyLoadedBeatmaps(int beatmaps) => new TranslatableString(getKey(@"currently_loaded_beatmaps"), @"Playable beatmap sets: {0}", beatmaps);

        /// <summary>
        /// "Find a chart in OMS"
        /// </summary>
        public static LocalisableString BrowseInOms => new TranslatableString(getKey("browse_in_oms"), "Find a chart in OMS");

        /// <summary>
        /// "Use an existing library"
        /// </summary>
        public static LocalisableString UseLibrary => new TranslatableString(getKey("use_library"), "Use an existing library");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
