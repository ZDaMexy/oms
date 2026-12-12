// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Threading.Tasks;
using osu.Framework.Platform;
using osu.Game.Database;

namespace osu.Game.Beatmaps
{
    public interface IBmsDifficultyTableImporter
    {
        Task ImportDifficultyTableAsync(Storage storage, RealmAccess realm, string path);
    }
}
