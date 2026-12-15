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
        /// "osu!mania chart sources"
        /// </summary>
        public static LocalisableString ManiaChartSources => new TranslatableString(getKey(@"mania_chart_sources"), @"osu!mania chart sources");

        /// <summary>
        /// "Play BMS charts in osu!mania with the same key count. 14K uses two 7K sides. Scratches play sounds without judgement. PMS plays as 9K."
        /// </summary>
        public static LocalisableString ManiaChartSourcesHint => new TranslatableString(getKey(@"mania_chart_sources_hint"), @"Play BMS charts in osu!mania with the same key count. 14K uses two 7K sides. Scratches play sounds without judgement. PMS plays as 9K.");

        /// <summary>
        /// "Native only"
        /// </summary>
        public static LocalisableString ConvertedBeatmapsHidden => new TranslatableString(getKey(@"converted_beatmaps_hidden"), @"Native only");

        /// <summary>
        /// "Native + BMS"
        /// </summary>
        public static LocalisableString ConvertedBeatmapsShown => new TranslatableString(getKey(@"converted_beatmaps_shown"), @"Native + BMS");

        /// <summary>
        /// "BMS converts only"
        /// </summary>
        public static LocalisableString ConvertedBeatmapsConvertedOnly => new TranslatableString(getKey(@"converted_beatmaps_converted_only"), @"BMS converts only");

        /// <summary>
        /// "Show native charts and BMS converts"
        /// </summary>
        public static LocalisableString ShowBothChartSources => new TranslatableString(getKey(@"show_both_chart_sources"), @"Show native charts and BMS converts");

        /// <summary>
        /// "The difficulty table grouping only shows BMS converts."
        /// </summary>
        public static LocalisableString DifficultyTableManiaOnlyConverts => new TranslatableString(getKey(@"difficulty_table_mania_only_converts"), @"The difficulty table grouping only shows BMS converts.");

        /// <summary>
        /// "Show BMS converts"
        /// </summary>
        public static LocalisableString DifficultyTableEnableConverts => new TranslatableString(getKey(@"difficulty_table_enable_converts"), @"Show BMS converts");

        /// <summary>
        /// "Import BMS charts to browse them by difficulty table here."
        /// </summary>
        public static LocalisableString DifficultyTableNoConvertsHint => new TranslatableString(getKey(@"difficulty_table_no_converts_hint"), @"Import BMS charts to browse them by difficulty table here.");

        /// <summary>
        /// "Difficulty not found. Import the pack or check your library."
        /// </summary>
        public static LocalisableString LinkedChartNotFound => new TranslatableString(getKey(@"linked_chart_not_found"), @"Difficulty not found. Import the pack or check your library.");

        /// <summary>
        /// "Chart already installed"
        /// </summary>
        public static LocalisableString ChartInstalled => new TranslatableString(getKey(@"chart_installed"), @"Chart already installed");

        /// <summary>
        /// "The current filters hide this chart."
        /// </summary>
        public static LocalisableString ChartOutsideFilters => new TranslatableString(getKey(@"chart_outside_filters"), @"The current filters hide this chart.");

        /// <summary>
        /// "Turn off difficulty table grouping"
        /// </summary>
        public static LocalisableString LeaveDifficultyTable => new TranslatableString(getKey(@"leave_difficulty_table"), @"Turn off difficulty table grouping");

        /// <summary>
        /// "Switch to {0}"
        /// </summary>
        public static LocalisableString SwitchToMode(string mode) => new TranslatableString(getKey(@"switch_to_mode"), @"Switch to {0}", mode);

        /// <summary>
        /// "Clear the link"
        /// </summary>
        public static LocalisableString ClearChartLink => new TranslatableString(getKey(@"clear_chart_link"), @"Clear the link");

        /// <summary>
        /// "No songs are available. Restore the original folders or add the external library again, then run a full scan."
        /// </summary>
        public static LocalisableString LibraryUnavailable => new TranslatableString(getKey(@"library_unavailable"), @"No songs are available. Restore the original folders or add the external library again, then run a full scan.");

        /// <summary>
        /// "{0:#,0} found"
        /// </summary>
        public static LocalisableString MatchCount(int count) => new TranslatableString(getKey("match_count"), "{0:#,0} found", count);

        /// <summary>
        /// "Clear search"
        /// </summary>
        public static LocalisableString ClearSearch => new TranslatableString(getKey("clear_search"), "Clear search");

        /// <summary>
        /// "Disable note composition filters"
        /// </summary>
        public static LocalisableString DisableComposition => new TranslatableString(getKey("disable_composition"), "Disable note composition filters");

        /// <summary>
        /// "Remove the {0:N1}–{1} star filter"
        /// </summary>
        public static LocalisableString ResetStars(double min, string max) => new TranslatableString(getKey("reset_stars"), "Remove the {0:N1}–{1} star filter", min, max);

        /// <summary>
        /// "Browse charts online"
        /// </summary>
        public static LocalisableString BrowseOnline => new TranslatableString(getKey("browse_online"), "Browse charts online");

        /// <summary>
        /// "Search online with these keywords"
        /// </summary>
        public static LocalisableString SearchOnline => new TranslatableString(getKey("search_online"), "Search online with these keywords");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
