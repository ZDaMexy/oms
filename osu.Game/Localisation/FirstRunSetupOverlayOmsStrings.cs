// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class FirstRunSetupOverlayOmsStrings
    {
        private const string prefix = @"osu.Game.Localisation.FirstRunSetupOverlay";

        /// <summary>
        /// "Set up OMS"
        /// </summary>
        public static LocalisableString FirstRunSetupDescription => new TranslatableString(getKey("first_run_setup_description"), "Set up OMS");

        /// <summary>
        /// "OMS is based on osu!lazer. You can play osu!mania, BMS and PMS.
        /// Choose a language and adjust the interface size. Then find a chart in OMS or add a folder you already use.
        ///
        /// Questions or feedback? Join QQ group 650530995 or visit ZDaMexy/oms on GitHub."
        /// </summary>
        public static LocalisableString WelcomeDescription => new TranslatableString(getKey("welcome_description"), "OMS is based on osu!lazer. You can play osu!mania, BMS and PMS.\r\nChoose a language and adjust the interface size. Then find a chart in OMS or add a folder you already use.\r\n\r\nQuestions or feedback? Join QQ group 650530995 or visit ZDaMexy/oms on GitHub.");

        /// <summary>
        /// "Drag the slider to adjust the size of text and controls."
        /// </summary>
        public static LocalisableString UIScaleDescription => new TranslatableString(getKey("ui_scale_description"), "Drag the slider to adjust the size of text and controls.");

        /// <summary>
        /// "Difficulty tables"
        /// </summary>
        public static LocalisableString DifficultyTableSetupTitle => new TranslatableString(getKey("difficulty_table_setup_title"), "Difficulty tables");

        /// <summary>
        /// "Key bindings"
        /// </summary>
        public static LocalisableString KeyBindingSetupTitle => new TranslatableString(getKey("key_binding_setup_title"), "Key bindings");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
