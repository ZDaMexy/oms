// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class SkinEditorStrings
    {
        /// <summary>
        /// "先在选曲中选择当前模式的谱面，再打开游戏预览。"
        /// </summary>
        public static LocalisableString GameplayPreviewRequiresChart => new TranslatableString(getKey(@"gameplay_preview_requires_chart"), @"先在选曲中选择当前模式的谱面，再打开游戏预览。");

        private const string prefix = @"osu.Game.Resources.Localisation.SkinEditor";

        /// <summary>
        /// "Skin editor"
        /// </summary>
        public static LocalisableString SkinEditor => new TranslatableString(getKey(@"skin_editor"), @"Skin editor");

        /// <summary>
        /// "Components"
        /// </summary>
        public static LocalisableString Components => new TranslatableString(getKey(@"components"), @"Components");

        /// <summary>
        /// "Scene library"
        /// </summary>
        public static LocalisableString SceneLibrary => new TranslatableString(getKey(@"scene_library"), @"Scene library");

        /// <summary>
        /// "Song Select"
        /// </summary>
        public static LocalisableString SongSelect => new TranslatableString(getKey(@"song_select"), @"Song Select");

        /// <summary>
        /// "Gameplay"
        /// </summary>
        public static LocalisableString Gameplay => new TranslatableString(getKey(@"gameplay"), @"Gameplay");

        /// <summary>
        /// "HUD"
        /// </summary>
        public static LocalisableString MainHUDComponents => new TranslatableString(getKey(@"main_hud_components"), @"HUD");

        /// <summary>
        /// "Playfield"
        /// </summary>
        public static LocalisableString Playfield => new TranslatableString(getKey(@"playfield"), @"Playfield");

        /// <summary>
        /// "Results"
        /// </summary>
        public static LocalisableString Results => new TranslatableString(getKey(@"results"), @"Results");

        /// <summary>
        /// "No score available for results preview"
        /// </summary>
        public static LocalisableString ResultsPreviewUnavailable => new TranslatableString(getKey(@"results_preview_unavailable"), @"No score available for results preview");

        /// <summary>
        /// "Edit externally (unavailable)"
        /// </summary>
        public static LocalisableString EditExternallyUnavailable => new TranslatableString(getKey(@"edit_externally_unavailable"), @"Edit externally (unavailable)");

        /// <summary>
        /// "External skin editing is unavailable"
        /// </summary>
        public static LocalisableString ExternalEditingUnavailable => new TranslatableString(getKey(@"external_editing_unavailable"), @"External skin editing is unavailable");

        /// <summary>
        /// "External skin editing is disabled until edited skins can be activated safely."
        /// </summary>
        public static LocalisableString ExternalEditingUnavailableDescription => new TranslatableString(getKey(@"external_editing_unavailable_description"),
            @"External skin editing is disabled until edited skins can be activated safely.");

        /// <summary>
        /// "External changes were not activated"
        /// </summary>
        public static LocalisableString ExternalChangesNotActivated => new TranslatableString(getKey(@"external_changes_not_activated"), @"External changes were not activated");

        /// <summary>
        /// "The active skin was kept unchanged because external skin editing is unavailable."
        /// </summary>
        public static LocalisableString ExternalChangesNotActivatedDescription => new TranslatableString(getKey(@"external_changes_not_activated_description"),
            @"The active skin was kept unchanged because external skin editing is unavailable.");

        /// <summary>
        /// "{0} ("{1}" only)"
        /// </summary>
        public static LocalisableString WorkingLayerOfRuleset(LocalisableString layerName, string rulesetName) => new TranslatableString(getKey(@"working_layer_of_ruleset"), @"{0} (""{1}"" only)", layerName, rulesetName);

        /// <summary>
        /// "Settings ({0})"
        /// </summary>
        public static LocalisableString Settings(string arg0) => new TranslatableString(getKey(@"settings"), @"Settings ({0})", arg0);

        /// <summary>
        /// "Currently editing"
        /// </summary>
        public static LocalisableString CurrentlyEditing => new TranslatableString(getKey(@"currently_editing"), @"Currently editing");

        /// <summary>
        /// "All layout elements for layers in the current screen will be reset to defaults."
        /// </summary>
        public static LocalisableString RevertToDefaultDescription => new TranslatableString(getKey(@"revert_to_default_description"), @"All layout elements for layers in the current screen will be reset to defaults.");

        /// <summary>
        /// "Closest"
        /// </summary>
        public static LocalisableString Closest => new TranslatableString(getKey(@"closest"), @"Closest");

        /// <summary>
        /// "Anchor"
        /// </summary>
        public static LocalisableString Anchor => new TranslatableString(getKey(@"anchor"), @"Anchor");

        /// <summary>
        /// "Origin"
        /// </summary>
        public static LocalisableString Origin => new TranslatableString(getKey(@"origin"), @"Origin");

        /// <summary>
        /// "Reset position"
        /// </summary>
        public static LocalisableString ResetPosition => new TranslatableString(getKey(@"reset_position"), @"Reset position");

        /// <summary>
        /// "Reset rotation"
        /// </summary>
        public static LocalisableString ResetRotation => new TranslatableString(getKey(@"reset_rotation"), @"Reset rotation");

        /// <summary>
        /// "Reset scale"
        /// </summary>
        public static LocalisableString ResetScale => new TranslatableString(getKey(@"reset_scale"), @"Reset scale");

        /// <summary>
        /// "Bring to front"
        /// </summary>
        public static LocalisableString BringToFront => new TranslatableString(getKey(@"bring_to_front"), @"Bring to front");

        /// <summary>
        /// "Send to back"
        /// </summary>
        public static LocalisableString SendToBack => new TranslatableString(getKey(@"send_to_back"), @"Send to back");

        /// <summary>
        /// "Current working layer"
        /// </summary>
        public static LocalisableString CurrentWorkingLayer => new TranslatableString(getKey(@"current_working_layer"), @"Current working layer");

        /// <summary>
        /// "Please navigate to a skinnable screen using the scene library"
        /// </summary>
        public static LocalisableString NavigateToSkinnableScreen => new TranslatableString(getKey(@"navigate_to_skinnable_screen"), @"Please navigate to a skinnable screen using the scene library");

        /// <summary>
        /// "Return to game"
        /// </summary>
        public static LocalisableString ReturnToGame => new TranslatableString(getKey(@"return_to_game"), @"Return to game");

        /// <summary>
        /// "Skin is mounted externally"
        /// </summary>
        public static LocalisableString SkinMountedExternally => new TranslatableString(getKey(@"skin_mounted_externally"), @"Skin is mounted externally");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
