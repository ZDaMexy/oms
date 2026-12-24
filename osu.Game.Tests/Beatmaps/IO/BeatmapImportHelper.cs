// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using NUnit.Framework;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework.Legacy;
using osu.Framework.Allocation;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Tests.Resources;
using Realms;

namespace osu.Game.Tests.Beatmaps.IO
{
    public static class BeatmapImportHelper
    {
        public static Task<BeatmapSetInfo> LoadQuickOszIntoOsu(OsuGameBase osu)
            => LoadOszIntoOsu(osu, TestResources.GetQuickTestBeatmapForImport());

        public static async Task<BeatmapSetInfo> LoadOszIntoOsu(OsuGameBase osu, string path = null, bool virtualTrack = false)
        {
            string temp = path ?? TestResources.GetTestBeatmapForImport(virtualTrack);
            var manager = osu.Dependencies.Get<BeatmapManager>();
            var importedSet = await manager.Import(new ImportTask(temp)).ConfigureAwait(false);

            Assert.That(importedSet, Is.Not.Null);
            Assert.That(File.Exists(temp), Is.False, "Temporary file still exists after standard import");
            osu.Dependencies.Get<RealmAccess>().Run(AssertRenatusImported);
            return manager.GetAllUsableBeatmapSets().Single(set => set.ID == importedSet.ID);
        }

        internal static void AssertRenatusImported(Realm realm)
        {
            // The awaited import has committed. Refresh this thread's Realm before checking both sides of the link.
            realm.Refresh();
            var sets = realm.All<BeatmapSetInfo>().Where(s => !s.DeletePending && s.OnlineID == 241526);
            Assert.That(sets.Count(), Is.EqualTo(1), "Expected one live Renatus set");

            var set = sets.Single();
            var charts = realm.All<BeatmapInfo>().Where(b => b.BeatmapSet == set).ToList();
            Assert.That(charts, Has.Count.EqualTo(TestResources.RENATUS_MANIA_BEATMAP_COUNT));
            Assert.That(charts.Select(b => b.Ruleset.ShortName), Is.All.EqualTo("mania"));
            Assert.That(charts.Select(b => b.DifficultyName), Is.EquivalentTo(new[] { "Another", "Hyper", "Normal" }));
            Assert.That(set.Beatmaps.Select(b => b.ID), Is.EquivalentTo(charts.Select(b => b.ID)));
        }
    }
}
