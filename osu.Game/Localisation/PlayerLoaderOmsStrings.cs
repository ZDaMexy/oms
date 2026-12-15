// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class PlayerLoaderOmsStrings
    {
        private const string prefix = @"osu.Game.Localisation.PlayerLoader";

        /// <summary>
        /// "The gameplay screen could not be prepared. Please try again."
        /// </summary>
        public static LocalisableString GameplaySkinLayoutPreparationFailed => new TranslatableString(
            getKey(@"gameplay_skin_layout_preparation_failed"), @"The gameplay screen could not be prepared. Please try again.");

        /// <summary>
        /// "Could not read the beatmap. Restore its files or reimport the beatmap, then try again."
        /// </summary>
        public static LocalisableString BeatmapReadFailed => new TranslatableString(
            getKey(@"beatmap_read_failed"), @"Could not read the beatmap. Restore its files or reimport the beatmap, then try again.");

        /// <summary>
        /// "Could not read the beatmap. Restore the file and try again. If you edited it, right-click the song and choose {0}."
        /// </summary>
        public static LocalisableString SongFolderReadFailed => new TranslatableString(
            getKey(@"song_folder_read_failed"), @"Could not read the beatmap. Restore the file and try again. If you edited it, right-click the song and choose {0}.",
            ExternalLibrarySettingsStrings.RefreshDirectory);

        /// <summary>
        /// "Could not play this replay. Check the replay file and restore the original beatmap, then try again."
        /// </summary>
        public static LocalisableString ReplayReadFailed => new TranslatableString(
            getKey(@"replay_read_failed"), @"Could not play this replay. Check the replay file and restore the original beatmap, then try again.");

        /// <summary>
        /// "The original beatmap is unavailable. Restore it to see detailed statistics."
        /// </summary>
        public static LocalisableString StatisticsUnavailable => new TranslatableString(
            getKey(@"statistics_unavailable"), @"The original beatmap is unavailable. Restore it to see detailed statistics.");

        /// <summary>
        /// "This replay needs its original beatmap. Import the beatmap first, then open the replay again."
        /// </summary>
        public static LocalisableString ReplayBeatmapRequired => new TranslatableString(
            getKey(@"replay_beatmap_required"), @"This replay needs its original beatmap. Import the beatmap first, then open the replay again.");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
