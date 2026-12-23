// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Game.Database;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class ImportHandlerTest
    {
        [Test]
        public async Task TestUnregisterDuringImport()
        {
            using var game = new OsuGameBase();
            var first = new Handler();
            var active = new Handler();
            game.RegisterImportHandler(first);
            game.RegisterImportHandler(active);

            var import = game.Import("one.test");
            game.UnregisterImportHandler(active);
            active.Finish.SetResult();
            first.Finish.SetResult();
            await import;

            Assert.That(first.Count, Is.EqualTo(1));
            await game.Import("two.test");
            Assert.That(active.Count, Is.EqualTo(1));
            Assert.That(first.Count, Is.EqualTo(2));
        }

        private class Handler : ICanAcceptFiles
        {
            public readonly TaskCompletionSource Finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            public int Count { get; private set; }

            public IEnumerable<string> HandledExtensions => [".test"];

            public Task Import(params string[] paths)
            {
                Count++;
                return Finish.Task;
            }

            public Task Import(ImportTask[] tasks, ImportParameters parameters = default) => throw new System.NotSupportedException();
        }
    }
}
