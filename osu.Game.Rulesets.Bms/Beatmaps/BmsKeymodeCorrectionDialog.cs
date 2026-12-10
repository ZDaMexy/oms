// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Overlays.Dialog;
using osu.Game.Rulesets.Bms.Difficulty;

namespace osu.Game.Rulesets.Bms.Beatmaps
{
    public partial class BmsKeymodeCorrectionDialog : PopupDialog
    {
        public BmsKeymodeCorrectionDialog(string folder, string filename, IReadOnlyList<BmsKeymode> compatible, Action<BmsKeymode?> choose)
        {
            HeaderText = filename;
            BodyText = LocalisableString.Interpolate($"{ExternalLibrarySettingsStrings.KeymodeHelp}\n{folder}");
            Icon = FontAwesome.Solid.Music;
            Buttons = compatible.Select(mode => new PopupDialogButton
            {
                Text = mode switch
                {
                    BmsKeymode.Key5K => "BMS 5K",
                    BmsKeymode.Key7K => "BMS 7K",
                    BmsKeymode.Key9K_Bms => "BMS 9K",
                    BmsKeymode.Key9K_Pms => "PMS 9K",
                    BmsKeymode.Key14K => "BMS 14K",
                    _ => throw new ArgumentOutOfRangeException(nameof(compatible)),
                },
                Action = () => choose(mode),
            }).Append(new PopupDialogOkButton { Text = ExternalLibrarySettingsStrings.ReturnToNotifications, Action = () => choose(null) }).ToArray();
        }
    }
}
