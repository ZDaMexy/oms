// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Overlays.Notifications;
using osu.Game.Overlays.Settings.Sections.General;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class LogExportTest
    {
        private const string filename = "compressed-logs.zip";

        [TestCase(true)]
        [TestCase(false)]
        public async Task TestLockedFilePreservesTheLastArchiveAndRetryRevealsNewLogs(bool lockInput)
        {
            using var storage = new TemporaryNativeStorage($"log-export-{Guid.NewGuid():N}");
            var logs = storage.GetStorageForDirectory("logs");
            var exports = new ExportStorage(storage.GetStorageForDirectory("exports").GetFullPath("."));
            string target = exports.GetFullPath(filename);
            string runtime = logs.GetFullPath("runtime.log");
            File.WriteAllText(runtime, "before");
            using var first = new ProgressNotification();
            await QuickActionSettings.WriteLogArchive(logs, exports, first).ConfigureAwait(false);
            byte[] original = File.ReadAllBytes(target);

            File.WriteAllText(runtime, "after");
            File.WriteAllText(logs.GetFullPath("network.log"), "network");
            File.WriteAllText(logs.GetFullPath("ignored.txt"), "other");
            using var failed = new ProgressNotification();
            using (File.Open(lockInput ? runtime : target, FileMode.Open, FileAccess.Read, FileShare.None))
                await Assert.ThatAsync(() => QuickActionSettings.WriteLogArchive(logs, exports, failed),
                    Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>()).ConfigureAwait(false);
            Assert.That<Func<bool>?>(failed.CompletionClickAction, Is.Null);
            Assert.That(File.ReadAllBytes(target), Is.EqualTo(original));
            Assert.That(exports.GetFiles("."), Is.EquivalentTo(new[] { filename }));

            using var retry = new ProgressNotification();
            using (File.Open(logs.GetFullPath("network.log"), FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
                await QuickActionSettings.WriteLogArchive(logs, exports, retry).ConfigureAwait(false);
            Assert.That(retry.State, Is.EqualTo(ProgressNotificationState.Completed));
            Assert.That(retry.CompletionClickAction!(), Is.True);
            Assert.That(exports.Revealed, Is.EqualTo(target));
            using var archive = ZipFile.OpenRead(target);
            Assert.That(archive.Entries.Select(e => e.Name), Is.EquivalentTo(new[] { "runtime.log", "network.log" }));
            using var runtimeReader = new StreamReader(archive.GetEntry("runtime.log")!.Open());
            using var networkReader = new StreamReader(archive.GetEntry("network.log")!.Open());
            Assert.That(runtimeReader.ReadToEnd(), Is.EqualTo("after"));
            Assert.That(networkReader.ReadToEnd(), Is.EqualTo("network"));
        }

        [Test]
        public async Task TestCancelledExportDoesNotPublish()
        {
            using var storage = new TemporaryNativeStorage($"log-export-{Guid.NewGuid():N}");
            var logs = storage.GetStorageForDirectory("logs");
            var exports = storage.GetStorageForDirectory("exports");
            File.WriteAllText(logs.GetFullPath("runtime.log"), "new log");
            string target = exports.GetFullPath(filename);
            using (var previous = ZipFile.Open(target, ZipArchiveMode.Create))
                previous.CreateEntry("old.log");
            byte[] original = File.ReadAllBytes(target);
            using var cancelled = new ProgressNotification { State = ProgressNotificationState.Active };
            cancelled.Close(false);
            await QuickActionSettings.WriteLogArchive(logs, exports, cancelled).ConfigureAwait(false);
            Assert.That(cancelled.State, Is.EqualTo(ProgressNotificationState.Cancelled));
            Assert.That<Func<bool>?>(cancelled.CompletionClickAction, Is.Null);
            Assert.That(File.ReadAllBytes(target), Is.EqualTo(original));
            Assert.That(exports.GetFiles("."), Is.EquivalentTo(new[] { filename }));
        }

        private sealed class ExportStorage : NativeStorage
        {
            public string? Revealed { get; private set; }

            public ExportStorage(string path)
                : base(path)
            {
            }

            public override bool PresentFileExternally(string file)
            {
                Revealed = GetFullPath(file);
                return File.Exists(Revealed);
            }
        }
    }
}
