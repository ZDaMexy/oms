// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Game.Beatmaps;
using osu.Game.Localisation;
using osu.Game.Overlays.Notifications;

namespace osu.Game.Overlays.Settings.Sections.Maintenance
{
    internal partial class LibraryScanNotification : ProgressNotification, IProgress<ExternalLibraryScanner.ScanProgress>
    {
        public LibraryScanNotification(LocalisableString initialText)
        {
            Text = initialText;
            State = ProgressNotificationState.Active;
        }

        public async Task Run(Func<IProgress<ExternalLibraryScanner.ScanProgress>, CancellationToken, Task<ExternalLibraryScanner.ScanResult>> scan)
        {
            try
            {
                var result = await Task.Run(() => scan(this, CancellationToken)).ConfigureAwait(false);
                CompletionText = ExternalLibrarySettingsStrings.ScanComplete(result.Imported, result.Skipped, result.Errors);
                if (result.FirstErrorPath != null)
                {
                    CompletionText = LocalisableString.Interpolate($"{CompletionText}\n{ExternalLibrarySettingsStrings.LocateScanLog(displayName(result.FirstErrorPath))}");
                    string filename = Logger.GetLogger(LoggingTarget.Database).Filename;
                    CompletionClickAction = () => Logger.Storage.PresentFileExternally(filename);
                }

                State = ProgressNotificationState.Completed;
            }
            catch (OperationCanceledException)
            {
                State = ProgressNotificationState.Cancelled;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Library scan failed.", LoggingTarget.Database);
                State = ProgressNotificationState.Cancelled;
            }
        }

        // The scanner reports in order on its worker. Format only the latest directory for each frame.
        void IProgress<ExternalLibraryScanner.ScanProgress>.Report(ExternalLibraryScanner.ScanProgress value)
            => Scheduler.AddOnce(displayProgress, value);

        private void displayProgress(ExternalLibraryScanner.ScanProgress progress)
        {
            if (!Ongoing || string.IsNullOrEmpty(progress.CurrentRoot))
                return;

            string rootName = displayName(progress.CurrentRoot);
            Text = progress.CurrentDirectory == null
                ? ExternalLibrarySettingsStrings.ScanningRootProgress(rootName, progress.RootIndex + 1, progress.TotalRoots, progress.TotalDirectories,
                    progress.ImportedSoFar, progress.SkippedSoFar, progress.ErrorsSoFar)
                : ExternalLibrarySettingsStrings.ScanningDirectoryProgress(rootName, progress.RootIndex + 1, progress.TotalRoots,
                    displayName(progress.CurrentDirectory), progress.CurrentDirectoryIndex, progress.TotalDirectories,
                    progress.ImportedSoFar, progress.SkippedSoFar, progress.ErrorsSoFar);

            Progress = progress.OverallProgress;
        }

        private static string displayName(string path)
        {
            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
            return name.Length == 0 ? path : name;
        }
    }
}
