// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class OmsSongSelectStrings
    {
        private const string prefix = @"osu.Game.Localisation.OmsSongSelect";

        /// <summary>
        /// "Difficulty Table"
        /// </summary>
        public static LocalisableString DifficultyTable => new TranslatableString(getKey(@"difficulty_table"), @"Difficulty Table");

        /// <summary>
        /// "External Library"
        /// </summary>
        public static LocalisableString ExternalLibrary => new TranslatableString(getKey(@"external_library"), @"External Library");

        /// <summary>
        /// "Internal Library"
        /// </summary>
        public static LocalisableString InternalLibrary => new TranslatableString(getKey(@"internal_library"), @"Internal Library");

        /// <summary>
        /// "Keys"
        /// </summary>
        public static LocalisableString Keys => new TranslatableString(getKey(@"keys"), @"Keys");

        /// <summary>
        /// "Unmapped External Library"
        /// </summary>
        public static LocalisableString UnmappedExternalLibrary => new TranslatableString(getKey(@"unmapped_external_library"), @"Unmapped External Library");

        /// <summary>
        /// "Lamp Status"
        /// </summary>
        public static LocalisableString LampStatus => new TranslatableString(getKey(@"lamp_status"), @"Lamp Status");

        /// <summary>
        /// "Achievement Rate"
        /// </summary>
        public static LocalisableString AchievementRate => new TranslatableString(getKey(@"achievement_rate"), @"Achievement Rate");

        /// <summary>
        /// "Display Level"
        /// </summary>
        public static LocalisableString DisplayLevel => new TranslatableString(getKey(@"display_level"), @"Display Level");

        /// <summary>
        /// "Songs → Difficulties"
        /// </summary>
        public static LocalisableString DisplayLevelSongs => new TranslatableString(getKey(@"display_level_songs"), @"Songs → Difficulties");

        /// <summary>
        /// "Difficulties"
        /// </summary>
        public static LocalisableString DisplayLevelDifficulties => new TranslatableString(getKey(@"display_level_difficulties"), @"Difficulties");

        /// <summary>
        /// "Hidden"
        /// </summary>
        public static LocalisableString ConvertedBeatmapsHidden => new TranslatableString(getKey(@"converted_beatmaps_hidden"), @"Hidden");

        /// <summary>
        /// "Shown"
        /// </summary>
        public static LocalisableString ConvertedBeatmapsShown => new TranslatableString(getKey(@"converted_beatmaps_shown"), @"Shown");

        /// <summary>
        /// "Converts only"
        /// </summary>
        public static LocalisableString ConvertedBeatmapsConvertedOnly => new TranslatableString(getKey(@"converted_beatmaps_converted_only"), @"Converts only");

        /// <summary>
        /// "The difficulty table grouping only shows BMS converts."
        /// </summary>
        public static LocalisableString DifficultyTableManiaOnlyConverts => new TranslatableString(getKey(@"difficulty_table_mania_only_converts"), @"The difficulty table grouping only shows BMS converts.");

        /// <summary>
        /// "Enable showing converts"
        /// </summary>
        public static LocalisableString DifficultyTableEnableConverts => new TranslatableString(getKey(@"difficulty_table_enable_converts"), @"Enable showing converts");

        /// <summary>
        /// "Import BMS charts to browse them by difficulty table here."
        /// </summary>
        public static LocalisableString DifficultyTableNoConvertsHint => new TranslatableString(getKey(@"difficulty_table_no_converts_hint"), @"Import BMS charts to browse them by difficulty table here.");

        /// <summary>
        /// "No local match for this link. Check the play mode and filters, or import the chart first."
        /// </summary>
        public static LocalisableString LinkedChartNotFound => new TranslatableString(getKey(@"linked_chart_not_found"), @"No local match for this link. Check the play mode and filters, or import the chart first.");

        /// <summary>
        /// "Clear the link"
        /// </summary>
        public static LocalisableString ClearChartLink => new TranslatableString(getKey(@"clear_chart_link"), @"Clear the link");

        /// <summary>
        /// "No songs are available. Restore the original folders or add the external library again, then run a full scan."
        /// </summary>
        public static LocalisableString LibraryUnavailable => new TranslatableString(getKey(@"library_unavailable"), @"No songs are available. Restore the original folders or add the external library again, then run a full scan.");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
