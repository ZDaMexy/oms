// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Overlays.Dialog;
using osu.Game.Overlays.Notifications;
using osu.Game.Rulesets.Bms.Difficulty;

namespace osu.Game.Rulesets.Bms.Beatmaps
{
    public sealed partial class BmsKeymodeImportReports : IDisposable
    {
        private readonly Action<Action> schedule;
        private readonly Action<Notification> post;
        private readonly Action<PopupDialog> show;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly object sync = new object();
        private readonly List<(BmsKeymodeReportEntry Entry, IDisposable? Source)> pending = new();
        private readonly HashSet<IDisposable> sources = new();
        private SimpleNotification? notification;
        private Task running = Task.CompletedTask;
        private bool disposed;

        public BmsKeymodeImportReports(Action<Action> schedule, Action<Notification> post, Action<PopupDialog> show)
        {
            this.schedule = schedule;
            this.post = post;
            this.show = show;
        }

        public void Add(IReadOnlyList<BmsKeymodeReportEntry> entries, IDisposable? extractedStream)
        {
            lock (sync)
            {
                if (disposed)
                {
                    extractedStream?.Dispose();
                    return;
                }

                int initialCount = pending.Count;
                foreach (var entry in entries)
                {
                    if (!pending.Any(row => row.Entry.Issue.Hash == entry.Issue.Hash
                                         && string.Equals(row.Entry.Folder, entry.Folder, StringComparison.OrdinalIgnoreCase)
                                         && string.Equals(row.Entry.Issue.Filename, entry.Issue.Filename, StringComparison.OrdinalIgnoreCase)))
                        pending.Add((entry, extractedStream));
                }

                if (extractedStream != null && !sources.Contains(extractedStream))
                {
                    if (pending.Count > initialCount)
                        sources.Add(extractedStream);
                    else
                        extractedStream.Dispose();
                }
            }
            schedule(updateNotification);
        }

        private void updateNotification()
        {
            int count;
            lock (sync)
            {
                if (disposed)
                    return;
                count = pending.Count;
            }

            if (count == 0)
            {
                var complete = notification;
                notification = null;
                complete?.Close(false);
                return;
            }

            if (notification == null || notification.WasClosed)
            {
                notification = new SimpleNotification
                {
                    Icon = FontAwesome.Solid.Music,
                    Activated = () =>
                    {
                        openPage(0);
                        return false;
                    },
                };
                var current = notification;
                notification.Closed += () =>
                {
                    if (current != notification)
                        return;
                    lock (sync)
                    {
                        pending.Clear();
                        if (running.IsCompleted)
                            releaseUnusedSources();
                    }
                };
                notification.Text = ExternalLibrarySettingsStrings.PendingKeymodes(count);
                post(notification);
            }
            else
                notification.Text = ExternalLibrarySettingsStrings.PendingKeymodes(count);
        }

        private void openPage(int page)
        {
            const int page_size = 4;
            BmsKeymodeReportEntry[] entries;
            lock (sync)
                entries = pending.Select(row => row.Entry).ToArray();

            if (entries.Length == 0)
                return;

            int lastPage = (entries.Length - 1) / page_size;
            page = Math.Clamp(page, 0, lastPage);
            var buttons = entries.Skip(page * page_size).Take(page_size).Select(entry => new PopupDialogButton
            {
                Text = $"{Path.GetFileName(entry.Folder)} / {entry.Issue.Filename}",
                Action = () => show(new BmsKeymodeCorrectionDialog(entry.Folder, entry.Issue.Filename, entry.Issue.Compatible, mode =>
                {
                    if (mode.HasValue)
                        startRetry(entry, mode.Value);
                })),
            }).ToList();

            if (page > 0)
                buttons.Add(new PopupDialogButton { Text = ExternalLibrarySettingsStrings.PreviousPage, Action = () => openPage(page - 1) });
            if (page < lastPage)
                buttons.Add(new PopupDialogButton { Text = ExternalLibrarySettingsStrings.NextPage, Action = () => openPage(page + 1) });
            buttons.Add(new PopupDialogOkButton { Text = ExternalLibrarySettingsStrings.CloseReport });
            show(new ReportPage { HeaderText = ExternalLibrarySettingsStrings.KeymodeReportPage(page + 1, lastPage + 1), BodyText = ExternalLibrarySettingsStrings.KeymodeReportHelp, Buttons = buttons });
        }

        private void startRetry(BmsKeymodeReportEntry entry, BmsKeymode mode)
        {
            lock (sync)
            {
                if (disposed || !pending.Any(row => ReferenceEquals(row.Entry, entry)))
                    return;
                if (!running.IsCompleted)
                {
                    post(new SimpleNotification { Text = ExternalLibrarySettingsStrings.RetryInProgress });
                    return;
                }

                running = Task.Run(async () =>
                {
                    try
                    {
                        await entry.Retry(mode, lifetime.Token).ConfigureAwait(false);
                        lock (sync)
                            pending.RemoveAll(row => ReferenceEquals(row.Entry, entry));
                        schedule(() => post(new SimpleNotification { Text = ExternalLibrarySettingsStrings.ImportedChart(entry.Issue.Filename) }));
                    }
                    catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
                    {
                    }
                    catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException)
                    {
                        schedule(() => post(new SimpleErrorNotification { Text = ExternalLibrarySettingsStrings.ChartImportFailed(entry.Issue.Filename, error.Message) }));
                    }
                    finally
                    {
                        lock (sync)
                            releaseUnusedSources();
                        schedule(updateNotification);
                    }
                });
            }
        }

        private void releaseUnusedSources()
        {
            foreach (var source in sources.Where(source => pending.All(row => !ReferenceEquals(row.Source, source))).ToArray())
            {
                source.Dispose();
                sources.Remove(source);
            }
        }

        public void Dispose()
        {
            Task active;
            lock (sync)
            {
                disposed = true;
                active = running;
            }
            lifetime.Cancel();
            active.GetAwaiter().GetResult();
            lock (sync)
            {
                pending.Clear();
                releaseUnusedSources();
            }
            lifetime.Dispose();
        }

        private partial class ReportPage : PopupDialog
        {
        }
    }
}
