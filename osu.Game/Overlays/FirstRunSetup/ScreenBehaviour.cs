// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Overlays.Notifications;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets;
using osu.Game.Utils;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Overlays.FirstRunSetup
{
    [LocalisableDescription(typeof(FirstRunSetupOverlayOmsStrings), nameof(FirstRunSetupOverlayOmsStrings.DifficultyTableSetupTitle))]
    public partial class ScreenBehaviour : WizardScreen
    {
        private bool importing;
        private readonly List<PresetSelectionRow> presetRows = new List<PresetSelectionRow>();

        private SettingsButtonV2 importButton = null!;
        private OsuTextFlowContainer statusText = null!;
        private IBmsDifficultyTableImporter? importer;

        [Resolved]
        private Storage storage { get; set; } = null!;

        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Resolved(canBeNull: true)]
        private INotificationOverlay? notificationOverlay { get; set; }

        [BackgroundDependencyLoader]
        private void load(RulesetStore rulesets)
        {
            importer = rulesets.GetRuleset("bms")?.CreateInstance() as IBmsDifficultyTableImporter;
            Content.Children = new Drawable[]
            {
                new OsuTextFlowContainer(cp => cp.Font = OsuFont.Default.With(size: CONTENT_FONT_SIZE))
                {
                    Text = "勾选要用的难度表，再点击「导入所选难度表」。导入后可以按表内等级选歌。",
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y
                },
                new OsuTextFlowContainer(cp => cp.Font = OsuFont.Default.With(size: 12))
                {
                    Text = "难度表由 zris.work 提供。点击导入时才会联网。",
                    Colour = OverlayColourProvider.Content2,
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y
                },
                importButton = new SettingsButtonV2
                {
                    RelativeSizeAxes = Axes.None,
                    AutoSizeAxes = Axes.None,
                    Width = 260,
                    Height = 50,
                    Text = "导入所选难度表",
                    Action = importSelectedPresets,
                },
                statusText = new OsuTextFlowContainer(cp => cp.Font = OsuFont.GetFont(size: 14, weight: FontWeight.SemiBold))
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Colour = OverlayColourProvider.Content2,
                    Text = importer == null ? "无法加载 BMS，暂时不能导入难度表。" : string.Empty,
                },
                createPresetGroup("SP 7K", sp7kPresets),
                createPresetGroup("DP 14K", dp14kPresets),
                createPresetGroup("特殊/杂项", specialPresets),
                createPresetGroup("PMS 9K", pms9kPresets),
            };

            foreach (var row in presetRows)
                row.Current.BindValueChanged(_ => updateActionState());

            updateActionState();
        }

        private Drawable createPresetGroup(string title, IEnumerable<DifficultyTablePreset> presets)
        {
            var flow = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 6),
            };

            foreach (var preset in presets)
            {
                var row = new PresetSelectionRow(preset);
                presetRows.Add(row);
                flow.Add(row);
            }

            return new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 10),
                Children = new Drawable[]
                {
                    new OsuSpriteText
                    {
                        Text = title,
                        Font = OsuFont.GetFont(size: 18, weight: FontWeight.Bold),
                        Colour = OverlayColourProvider.Content2,
                    },
                    flow,
                },
            };
        }

        private void updateActionState()
            => importButton.Enabled.Value = importer != null && !importing && presetRows.Any(row => row.Current.Value);

        private async void importSelectedPresets()
        {
            if (!importButton.Enabled.Value)
                return;

            var selected = presetRows.Where(row => row.Current.Value).ToArray();
            importing = true;
            updateActionState();

            var failures = new List<string>();
            foreach (var row in selected)
                row.Current.Disabled = true;

            for (int i = 0; i < selected.Length; i++)
            {
                var row = selected[i];
                var preset = row.Preset;
                string progress = $"正在导入 {preset.Name}（{i + 1}/{selected.Length}）";
                Schedule(() => statusText.Text = progress);

                try
                {
                    await importer!.ImportDifficultyTableAsync(storage, realm, preset.Url).ConfigureAwait(false);
                    Schedule(() =>
                    {
                        row.Current.Disabled = false;
                        row.Current.Value = false;
                    });
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or HttpRequestException
                                               or TaskCanceledException or InvalidOperationException or JsonException or DbException or FormatException)
                {
                    Logger.Log($"Could not import difficulty table '{preset.Name}'.\n{ex}", LoggingTarget.Network);
                    failures.Add($"{preset.Name}：{DifficultyTableImportErrorFormatter.Format(ex)}");
                    Schedule(() => row.Current.Disabled = false);
                }
            }

            Schedule(() =>
            {
                importing = false;
                updateActionState();
                string summary = failures.Count == 0
                    ? $"已导入 {selected.Length} 个难度表。"
                    : $"已导入 {selected.Length - failures.Count} 个难度表，{failures.Count} 个失败。可直接重试已勾选的表。\n"
                      + string.Join("\n", failures.Take(2));
                statusText.Text = summary;
                notificationOverlay?.Post(failures.Count == 0
                    ? new ProgressCompletionNotification { Text = summary }
                    : new SimpleErrorNotification { Text = summary });
            });
        }

        private sealed record DifficultyTablePreset(string Name, string Url);

        private partial class PresetSelectionRow : CompositeDrawable
        {
            public DifficultyTablePreset Preset { get; }

            public BindableBool Current { get; } = new BindableBool();

            public PresetSelectionRow(DifficultyTablePreset preset)
            {
                Preset = preset;
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                InternalChild = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 2),
                    Children = new Drawable[]
                    {
                        new SettingsCheckbox
                        {
                            LabelText = Preset.Name,
                            Current = Current,
                        },
                        new OsuSpriteText
                        {
                            Text = Preset.Url,
                            Font = OsuFont.GetFont(size: 12),
                            Colour = Colour4.LightGray,
                            Padding = new MarginPadding { Left = 8 },
                        },
                    },
                };
            }
        }

        private static readonly DifficultyTablePreset[] sp7kPresets =
        {
            new("通常難易度表", "http://zris.work/bmstable/normal/normal_header.json"),
            new("発狂BMS難易度表", "http://zris.work/bmstable/insane/insane_header.json"),
            new("第三期Overjoy", "http://zris.work/bmstable/overjoy/header.json"),
            new("NEW GENERATION通常", "http://zris.work/bmstable/normal2/header.json"),
            new("NEW GENERATION発狂", "http://zris.work/bmstable/insane2/insane_header.json"),
            new("発狂推定EASY", "http://zris.work/bmstable/insane_easy/header_json.json"),
            new("発狂推定NORMAL", "http://zris.work/bmstable/insane_normal/header_json.json"),
            new("発狂推定HARD", "http://zris.work/bmstable/insane_hard/header_json.json"),
            new("発狂推定FC", "http://zris.work/bmstable/insane_fc/header_json.json"),
            new("Satellite", "http://zris.work/bmstable/satellite/header.json"),
            new("Stella", "http://zris.work/bmstable/stella/header.json"),
            new("Stellalite", "http://zris.work/bmstable/stellalite/Stellalite-header.json"),
            new("Satellite推定Easy", "http://zris.work/bmstable/satellite_easy/Satellite-EASY-header.json"),
            new("Satellite推定Normal", "http://zris.work/bmstable/satellite_normal/Satellite-NORMAL-header.json"),
            new("Satellite推定Hard", "http://zris.work/bmstable/satellite_hard/Satellite-HARD-header.json"),
            new("Satellite推定FC", "http://zris.work/bmstable/satellite_fullcombo/Satellite-FULLCOMBO-header.json"),
            new("Stella推定Easy", "http://zris.work/bmstable/stella_easy/Stella-EASY-header.json"),
            new("Stella推定Normal", "http://zris.work/bmstable/stella_normal/Stella-NORMAL-header.json"),
            new("Stella推定Hard", "http://zris.work/bmstable/stella_hard/Stella-HARD-header.json"),
            new("Stella推定FC", "http://zris.work/bmstable/stella_fullcombo/Stella-FULLCOMBO-header.json"),
        };

        private static readonly DifficultyTablePreset[] dp14kPresets =
        {
            new("DP Satellite", "http://zris.work/bmstable/dp_satellite/header.json"),
            new("DP Stella", "http://zris.work/bmstable/dp_stella/header.json"),
            new("δ難易度表", "http://zris.work/bmstable/dp_normal/dpn_header.json"),
            new("発狂DP難易度表", "http://zris.work/bmstable/dp_insane/dpi_header.json"),
            new("DP Overjoy", "http://zris.work/bmstable/dp_overjoy/header.json"),
            new("DPBMS白(通常)", "http://zris.work/bmstable/dp_white/header.json"),
            new("DPBMS黒(発狂)", "http://zris.work/bmstable/dp_black/header.json"),
            new("発狂DPごった煮", "http://zris.work/bmstable/dp_zhu/header.json"),
            new("発狂14key闇鍋", "http://zris.work/bmstable/dp_anguo/head14.json"),
            new("DPBMSと諸感", "http://zris.work/bmstable/dp_zhugan/header.json"),
            new("ereter.net DP EasyClear", "http://zris.work/bmstable/dp_insane_easy/ereter_ec_head.json"),
            new("ereter.net DP HardClear", "http://zris.work/bmstable/dp_insane_hard/ereter_hc_head.json"),
            new("DP Satellite推定Easy", "http://zris.work/bmstable/dp_satellite_easy/DP-Satellite-EASY-header.json"),
            new("DP Satellite推定Normal", "http://zris.work/bmstable/dp_satellite_normal/DP-Satellite-NORMAL-header.json"),
            new("DP Satellite推定Hard", "http://zris.work/bmstable/dp_satellite_hard/DP-Satellite-HARD-header.json"),
            new("DP Satellite推定FC", "http://zris.work/bmstable/dp_satellite_fullcombo/DP-Satellite-FULLCOMBO-header.json"),
        };

        private static readonly DifficultyTablePreset[] specialPresets =
        {
            new("LN難易度", "http://zris.work/bmstable/ln/ln_header.json"),
            new("Luminous", "http://zris.work/bmstable/luminous/header.json"),
            new("Scramble", "http://zris.work/bmstable/scramble/header.json"),
            new("皿難易度表(3rd)", "http://zris.work/bmstable/scratch/header.json"),
            new("縦連打コレクション", "http://zris.work/bmstable/zonglian/header.json"),
            new("連打難易度表(第二期)", "http://zris.work/bmstable/renda/header.json"),
            new("池田的難易度表", "http://zris.work/bmstable/chitian/header.json"),
            new("BMS図書館", "http://zris.work/bmstable/turbow/header.json"),
            new("発狂難易度DB", "http://zris.work/bmstable/hex/db.json"),
            new("BMS同梱譜面", "http://zris.work/bmstable/tongkun/header.json"),
            new("東方BMSまとめ表", "http://zris.work/bmstable/touhou/header.json"),
            new("オマージュBMS", "http://zris.work/bmstable/homage/header.json"),
        };

        private static readonly DifficultyTablePreset[] pms9kPresets =
        {
            new("PMSデータベース(Lv1~45)", "http://zris.work/bmstable/pms_normal/pmsdatabase_header.json"),
            new("発狂PMSデータベース(lv46~)", "http://zris.work/bmstable/pms_insane/insane_pmsdatabase_header.json"),
            new("発狂PMS難易度表", "http://zris.work/bmstable/pms_upper/header.json"),
            new("PMS Courseデータ", "http://zris.work/bmstable/pms_course/course_header.json"),
        };
    }
}
