// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Graphics.Textures;
using osu.Framework.IO.Stores;
using osu.Framework.Platform;
using osu.Game.Online;

namespace osu.Game.Graphics
{
    /// <summary>
    /// Loads online artwork only when the client has enabled official services.
    /// </summary>
    public class OnlineAssetCachingStore : IDisposable
    {
        private readonly OnlineStore onlineStore;
        private readonly LargeTextureStore largeTextureStore;

        private readonly bool enabled;

        public OnlineAssetCachingStore(GameHost host, bool enabled)
        {
            this.enabled = enabled;
            onlineStore = new TrustedDomainOnlineStore();
            largeTextureStore = new LargeTextureStore(host.Renderer, host.CreateTextureLoaderStore(onlineStore));
        }

        public Texture? Get(string url)
        {
            if (!enabled)
                return null;

            if (string.IsNullOrWhiteSpace(url))
                return null;

            return largeTextureStore.Get(url);
        }

        public void Dispose()
        {
            onlineStore.Dispose();
            largeTextureStore.Dispose();
        }
    }
}
