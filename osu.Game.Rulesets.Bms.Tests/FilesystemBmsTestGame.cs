// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Collections.Generic;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Online.API;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Bms.Tests
{
    internal sealed partial class FilesystemBmsTestGame(Storage storage, IAPIProvider api) : OsuGameTestScene.TestOsuGame(storage, api)
    {
        protected override IEnumerable<ICustomBeatmapLoader> CreateCustomBeatmapLoaders() => [new BmsBeatmapLoader()];
    }
}
