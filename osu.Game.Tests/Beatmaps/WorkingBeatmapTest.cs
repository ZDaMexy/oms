// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Tests.Beatmaps
{
    [TestFixture]
    public class WorkingBeatmapTest
    {
        private readonly RulesetInfo mania = new ManiaRuleset().RulesetInfo;

        [Test]
        public void TestGetPlayableSuccess()
        {
            var working = new TestWorkingBeatmap(new ManiaBeatmap(new StageDefinition(4)));
            Assert.That(working.GetPlayableBeatmap(mania), Is.TypeOf<ManiaBeatmap>());
        }

        [Test]
        public void TestCancellationReleasesOnlyTheWaitingRequest()
        {
            using var resume = new ManualResetEventSlim();
            using var cancellation = new CancellationTokenSource();
            var source = new BmsDecodedBeatmap(new BmsDecodedChart());
            var cached = new ManiaBeatmap(new StageDefinition(4));
            source.CacheModlessPlayableBeatmap(mania, cached);
            var working = new ReadingBeatmap(source, () =>
            {
                cancellation.Cancel();
                if (!resume.Wait(TimeSpan.FromSeconds(10)))
                    throw new TimeoutException("The test did not resume the shared load.");
            });

            var request = Task.Run(() => working.GetPlayableBeatmap(mania, Array.Empty<Mod>(), cancellation.Token));
            try
            {
                var cancelled = Assert.Catch<OperationCanceledException>(() => request.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult());
                Assert.That(cancelled!.CancellationToken, Is.EqualTo(cancellation.Token));
            }
            finally
            {
                resume.Set();
            }

            Assert.That(working.GetPlayableBeatmap(mania), Is.SameAs(cached));
            Assert.That(working.Reads, Is.EqualTo(1));
        }

        [Test]
        public void TestGetPlayableCancellationToken()
        {
            using var cancellation = new CancellationTokenSource();
            var working = new ConvertingBeatmap(token =>
            {
                Assert.That(token, Is.EqualTo(cancellation.Token));
                cancellation.Cancel();
                return new ManiaBeatmap(new StageDefinition(4));
            });

            var cancelled = Assert.Throws<OperationCanceledException>(() => working.GetPlayableBeatmap(mania, Array.Empty<Mod>(), cancellation.Token));
            Assert.That(cancelled!.CancellationToken, Is.EqualTo(cancellation.Token));
            Assert.That(working.Source.TryGetCachedModlessPlayableBeatmap(mania, out _), Is.False);
        }

        [Test]
        public void TestConverterCancellationIsNotALoadTimeout()
        {
            var token = new CancellationToken(true);
            var working = new ConvertingBeatmap(_ => throw new OperationCanceledException(token));

            var cancelled = Assert.Throws<OperationCanceledException>(() => working.GetPlayableBeatmap(mania));
            Assert.That(cancelled!.CancellationToken, Is.EqualTo(token));
        }

        [Test]
        public void TestGetPlayableDefaultTimeout()
        {
            using var gate = new ManualResetEventSlim();
            var working = new ConvertingBeatmap(token =>
            {
                gate.Wait(TimeSpan.FromSeconds(15), token);
                return new ManiaBeatmap(new StageDefinition(4));
            });

            Assert.Throws(Is.InstanceOf<TimeoutException>(), () => working.GetPlayableBeatmap(mania));
        }

        [Test]
        public void TestUnavailableRulesetCannotUseACachedConversion()
        {
            var source = new BmsDecodedBeatmap(new BmsDecodedChart());
            source.CacheModlessPlayableBeatmap(mania, new ManiaBeatmap(new StageDefinition(4)));
            var unavailable = mania.Clone();
            unavailable.Available = false;
            Assert.Throws<RulesetLoadException>(() => new TestWorkingBeatmap(source).GetPlayableBeatmap(unavailable));
        }

        private sealed class ReadingBeatmap : TestWorkingBeatmap
        {
            private readonly Action read;
            public int Reads { get; private set; }

            public ReadingBeatmap(IBeatmap beatmap, Action read)
                : base(beatmap)
            {
                this.read = read;
            }

            protected override IBeatmap GetBeatmap()
            {
                Reads++;
                read();
                return base.GetBeatmap();
            }
        }

        private sealed class ConvertingBeatmap : TestWorkingBeatmap
        {
            private readonly Func<CancellationToken, IBeatmap> convert;

            public BmsDecodedBeatmap Source => (BmsDecodedBeatmap)Beatmap;

            public ConvertingBeatmap(Func<CancellationToken, IBeatmap> convert)
                : base(new BmsDecodedBeatmap(new BmsDecodedChart()))
            {
                this.convert = convert;
            }

            protected override IBeatmapConverter CreateBeatmapConverter(IBeatmap beatmap, Ruleset ruleset)
            {
                var converter = new Mock<IBeatmapConverter>();
                converter.Setup(c => c.Convert(It.IsAny<CancellationToken>())).Returns(convert);
                return converter.Object;
            }
        }
    }
}
