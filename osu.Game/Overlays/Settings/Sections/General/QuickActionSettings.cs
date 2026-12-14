// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Framework.Statistics;
using osu.Game.Graphics;
using osu.Game.IO;
using osu.Game.Localisation;
using osu.Game.Online.Chat;
using osu.Game.Overlays.Notifications;

namespace osu.Game.Overlays.Settings.Sections.General
{
    public partial class QuickActionSettings : SettingsSubsection
    {
        private const string oms_repository_url = @"https://github.com/ZDaMexy/oms";
        private const string report_issue_url = @"https://github.com/ZDaMexy/oms/issues";

        [Resolved(CanBeNull = true)]
        private FirstRunSetupOverlay? firstRunSetupOverlay { get; set; }

        [Resolved(CanBeNull = true)]
        private OsuGame? game { get; set; }

        protected override LocalisableString Header => GeneralSettingsStrings.QuickActionsHeader;

        [BackgroundDependencyLoader]
        private void load(OsuColour colours, Storage storage)
        {
            AddRange(new Drawable[]
            {
                new SettingsButtonV2
                {
                    Text = GeneralSettingsStrings.RunSetupWizard,
                    Keywords = new[] { @"first run", @"initial", @"getting started", @"import", @"tutorial", @"recommended beatmaps" },
                    TooltipText = GeneralSettingsOmsStrings.RunSetupWizardTooltip,
                    Action = () => firstRunSetupOverlay?.Show(),
                },
                new SettingsButtonV2
                {
                    Text = GeneralSettingsOmsStrings.LearnMoreAboutOms,
                    TooltipText = GeneralSettingsOmsStrings.LearnMoreAboutOmsTooltip,
                    BackgroundColour = colours.YellowDark,
                    Action = () => game?.OpenUrlExternally(oms_repository_url, LinkWarnMode.NeverWarn)
                },
                new SettingsButtonV2
                {
                    Text = GeneralSettingsStrings.ReportIssue,
                    TooltipText = GeneralSettingsStrings.ReportIssueTooltip,
                    BackgroundColour = colours.YellowDarker,
                    Action = () => game?.OpenUrlExternally(report_issue_url, LinkWarnMode.NeverWarn)
                },
            });

            bool supportsExport = RuntimeInfo.OS != RuntimeInfo.Platform.Android;

            if (supportsExport)
            {
                Add(new SettingsButtonV2
                {
                    Text = GeneralSettingsStrings.ExportLogs,
                    BackgroundColour = colours.YellowDarker.Darken(0.5f),
                    Keywords = new[] { @"bug", "report", "logs", "files" },
                    Action = () => Task.Run(exportLogs),
                });

                exportStorage = (storage as OsuStorage)?.GetExportStorage() ?? storage.GetStorageForDirectory(@"exports");
            }
        }

        [Resolved]
        private INotificationOverlay? notifications { get; set; }

        private Storage exportStorage = null!;

        private async Task exportLogs()
        {
            var notification = new ProgressNotification
            {
                State = ProgressNotificationState.Active,
                Text = NotificationsStrings.LogsExportOngoing,
            };
            notifications?.Post(notification);

            try
            {
                GlobalStatistics.OutputToLog();
                Logger.Flush();
                await WriteLogArchive(Logger.Storage, exportStorage, notification).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (notification.CancellationToken.IsCancellationRequested)
            {
                // The player closed the progress notification.
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                notification.State = ProgressNotificationState.Cancelled;
                Logger.Log($"Could not export logs. {ex}", LoggingTarget.Runtime, LogLevel.Important);
                notifications?.Post(new SimpleErrorNotification { Text = GeneralSettingsOmsStrings.LogExportFailed });
            }
        }

        internal static async Task WriteLogArchive(Storage logs, Storage exports, ProgressNotification notification)
        {
            const string filename = "compressed-logs.zip";
            string target = exports.GetFullPath(filename);
            string temporary = $"{target}.{Guid.NewGuid():N}.tmp";

            try
            {
                using (var zip = ZipFile.Open(temporary, ZipArchiveMode.Create))
                {
                    foreach (string file in logs.GetFiles(string.Empty, "*.log"))
                    {
                        // The logger can still append or rotate the file while the game is running.
                        using var input = File.Open(logs.GetFullPath(file), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                        using var output = zip.CreateEntry(file).Open();
                        await input.CopyToAsync(output, notification.CancellationToken).ConfigureAwait(false);
                    }
                }

                if (notification.State == ProgressNotificationState.Cancelled)
                    return;

                // Replacing an existing export is safe only once the new archive has been closed.
                File.Move(temporary, target, overwrite: true);
            }
            finally
            {
                File.Delete(temporary);
            }

            notification.CompletionText = NotificationsStrings.LogsExportFinished;
            notification.CompletionClickAction = () => exports.PresentFileExternally(filename);
            notification.State = ProgressNotificationState.Completed;
        }
    }
}
