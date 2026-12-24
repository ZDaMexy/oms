// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class MaintenanceSettingsStrings
    {
        private const string prefix = @"osu.Game.Localisation.MaintenanceSettings";

        /// <summary>
        /// "Maintenance"
        /// </summary>
        public static LocalisableString MaintenanceSectionHeader => new TranslatableString(getKey(@"maintenance_section_header"), @"Maintenance");

        /// <summary>
        /// "Select directory"
        /// </summary>
        public static LocalisableString SelectDirectory => new TranslatableString(getKey(@"select_directory"), @"Select directory");

        /// <summary>
        /// "Use this folder"
        /// </summary>
        public static LocalisableString UseSelectedLocation => new TranslatableString(getKey(@"use_selected_location"), @"Use this folder");

        /// <summary>
        /// "Migration in progress"
        /// </summary>
        public static LocalisableString MigrationInProgress => new TranslatableString(getKey(@"migration_in_progress"), @"Migration in progress");

        /// <summary>
        /// "This could take a few minutes depending on the speed of your disk(s)."
        /// </summary>
        public static LocalisableString MigrationDescription => new TranslatableString(getKey(@"migration_description"), @"This could take a few minutes depending on the speed of your disk(s).");

        /// <summary>
        /// "Please avoid interacting with the game!"
        /// </summary>
        public static LocalisableString ProhibitedInteractDuringMigration => new TranslatableString(getKey(@"prohibited_interact_during_migration"), @"Please avoid interacting with the game!");

        /// <summary>
        /// "Choose a new data folder"
        /// </summary>
        public static LocalisableString SelectNewLocation => new TranslatableString(getKey(@"select_new_location"), @"Choose a new data folder");

        /// <summary>
        /// "Choose a folder for the new data location.
        /// Program files will stay where they are.
        /// Empty folder: the contents of the current data folder will be moved here directly.
        /// Folder with other files that cannot be used as a data folder yet: an oms subfolder will be created here, and the data will be moved into that subfolder.
        /// Folder that can already be used as a data folder: no files will be copied; the game will switch to this folder after restart."
        /// </summary>
        public static LocalisableString DataDirectoryLocationHelp => new TranslatableString(getKey(@"data_directory_location_help"), "Choose a folder for the new data location.\r\nProgram files will stay where they are.\r\nEmpty folder: the contents of the current data folder will be moved here directly.\r\nFolder with other files that cannot be used as a data folder yet: an oms subfolder will be created here, and the data will be moved into that subfolder.\r\nFolder that can already be used as a data folder: no files will be copied; the game will switch to this folder after restart.");

        /// <summary>
        /// "This folder can already be used as a data folder. Switch to it directly? No files will be copied."
        /// </summary>
        public static LocalisableString TargetDirectoryAlreadyInstalledOsu => new TranslatableString(getKey(@"target_directory_already_installed_osu"), @"This folder can already be used as a data folder. Switch to it directly? No files will be copied.");

        /// <summary>
        /// "The game will now close to finish switching the data folder. Reopen it afterwards to use this folder."
        /// </summary>
        public static LocalisableString RestartAndReOpenRequiredForCompletion => new TranslatableString(getKey(@"restart_and_re_open_required_for_completion"), @"The game will now close to finish switching the data folder. Reopen it afterwards to use this folder.");

        /// <summary>
        /// "Delete ALL internal beatmaps (delete files)"
        /// </summary>
        public static LocalisableString DeleteAllInternalBeatmaps => new TranslatableString(getKey(@"delete_all_internal_beatmaps"), @"Delete ALL internal beatmaps (delete files)");

        /// <summary>
        /// "Delete ALL internal beatmaps (delete files) [{0}]"
        /// </summary>
        public static LocalisableString DeleteAllInternalBeatmapsWithCount(int count) => new TranslatableString(getKey(@"delete_all_internal_beatmaps_with_count"), @"Delete ALL internal beatmaps (delete files) [{0}]", count);

        /// <summary>
        /// "Delete ALL external beatmaps (remove references only)"
        /// </summary>
        public static LocalisableString DeleteAllExternalBeatmaps => new TranslatableString(getKey(@"delete_all_external_beatmaps"), @"Delete ALL external beatmaps (remove references only)");

        /// <summary>
        /// "Delete ALL external beatmaps (remove references only) [{0}]"
        /// </summary>
        public static LocalisableString DeleteAllExternalBeatmapsWithCount(int count) => new TranslatableString(getKey(@"delete_all_external_beatmaps_with_count"), @"Delete ALL external beatmaps (remove references only) [{0}]", count);

        /// <summary>
        /// "Delete ALL beatmap videos"
        /// </summary>
        public static LocalisableString DeleteAllBeatmapVideos => new TranslatableString(getKey(@"delete_all_beatmap_videos"), @"Delete ALL beatmap videos");

        /// <summary>
        /// "Reset ALL beatmap offsets"
        /// </summary>
        public static LocalisableString ResetAllOffsets => new TranslatableString(getKey(@"reset_all_offsets"), @"Reset ALL beatmap offsets");

        /// <summary>
        /// "Delete ALL scores"
        /// </summary>
        public static LocalisableString DeleteAllScores => new TranslatableString(getKey(@"delete_all_scores"), @"Delete ALL scores");

        /// <summary>
        /// "Delete ALL skins"
        /// </summary>
        public static LocalisableString DeleteAllSkins => new TranslatableString(getKey(@"delete_all_skins"), @"Delete ALL skins");

        /// <summary>
        /// "Delete ALL collections"
        /// </summary>
        public static LocalisableString DeleteAllCollections => new TranslatableString(getKey(@"delete_all_collections"), @"Delete ALL collections");

        /// <summary>
        /// "Restore all hidden difficulties"
        /// </summary>
        public static LocalisableString RestoreAllHiddenDifficulties => new TranslatableString(getKey(@"restore_all_hidden_difficulties"), @"Restore all hidden difficulties");

        /// <summary>
        /// "Restore all recently deleted beatmaps"
        /// </summary>
        public static LocalisableString RestoreAllRecentlyDeletedBeatmaps => new TranslatableString(getKey(@"restore_all_recently_deleted_beatmaps"), @"Restore all recently deleted beatmaps");

        /// <summary>
        /// "Delete ALL mod presets"
        /// </summary>
        public static LocalisableString DeleteAllModPresets => new TranslatableString(getKey(@"delete_all_mod_presets"), @"Delete ALL mod presets");

        /// <summary>
        /// "Restore all recently deleted mod presets"
        /// </summary>
        public static LocalisableString RestoreAllRecentlyDeletedModPresets => new TranslatableString(getKey(@"restore_all_recently_deleted_mod_presets"), @"Restore all recently deleted mod presets");

        /// <summary>
        /// "Deleted all collections!"
        /// </summary>
        public static LocalisableString DeletedAllCollections => new TranslatableString(getKey(@"deleted_all_collections"), @"Deleted all collections!");

        /// <summary>
        /// "No collections found to delete!"
        /// </summary>
        public static LocalisableString NoCollectionsFoundToDelete => new TranslatableString(getKey(@"no_collections_found_to_delete"), @"No collections found to delete!");

        /// <summary>
        /// "Deleted all mod presets!"
        /// </summary>
        public static LocalisableString DeletedAllModPresets => new TranslatableString(getKey(@"deleted_all_mod_presets"), @"Deleted all mod presets!");

        /// <summary>
        /// "No mod presets found to delete!"
        /// </summary>
        public static LocalisableString NoModPresetsFoundToDelete => new TranslatableString(getKey(@"no_mod_presets_found_to_delete"), @"No mod presets found to delete!");

        /// <summary>
        /// "Restored all deleted mod presets!"
        /// </summary>
        public static LocalisableString RestoredAllDeletedModPresets => new TranslatableString(getKey(@"restored_all_deleted_mod_presets"), @"Restored all deleted mod presets!");

        /// <summary>
        /// "No mod presets found to restore!"
        /// </summary>
        public static LocalisableString NoModPresetsFoundToRestore => new TranslatableString(getKey(@"no_mod_presets_found_to_restore"), @"No mod presets found to restore!");

        /// <summary>
        /// "Please select your osu!stable install location"
        /// </summary>
        public static LocalisableString StableDirectorySelectHeader => new TranslatableString(getKey(@"stable_directory_select_header"), @"Please select your osu!stable install location");

        /// <summary>
        /// "All offsets have been reset!"
        /// </summary>
        public static LocalisableString AllOffsetsReset => new TranslatableString(getKey(@"all_offsets_reset"), @"All offsets have been reset!");

        /// <summary>
        /// "No videos found to delete!"
        /// </summary>
        public static LocalisableString NoVideosFoundToDelete => new TranslatableString(getKey(@"no_videos_found_to_delete"), @"No videos found to delete!");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
