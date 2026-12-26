// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Extensions.TypeExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Textures;
using osu.Framework.IO.Stores;
using osu.Framework.Logging;
using osu.Game.Audio;
using osu.Game.Beatmaps.Formats;
using osu.Game.Database;
using osu.Game.IO;
using osu.Game.Rulesets;
using osu.Game.Screens.Play.HUD;
using osu.Game.Skinning.Gameplay;
using osu.Game.Skinning.Pages;
using osuTK.Graphics;

namespace osu.Game.Skinning
{
    public abstract class Skin : IDisposable, ISkin, IGameplaySkinDocumentSource, IHasComboColours, IHasCustomColours
    {
        private readonly IStorageResourceProvider? resources;

        /// <summary>
        /// A texture store which can be used to perform user file lookups for this skin.
        /// </summary>
        protected TextureStore? Textures { get; }

        /// <summary>
        /// A sample store which can be used to perform user file lookups for this skin.
        /// </summary>
        protected internal ISampleStore? Samples { get; private set; }

        private ISampleStore? hitsounds;
        private readonly Lazy<ISampleStore?> resourceHitsounds;

        public IEnumerable<string> AllAvailableSamples => hitsounds?.GetAvailableResources() ?? [];

        protected ISample? GetSampleFromSkinFiles(string name, ISampleInfo sample)
            => GetSampleFromSkinFiles(name, sample.IsHitsound);

        protected internal ISample? GetSampleFromSkinFiles(string name, bool isHitsound)
            => (isHitsound ? hitsounds : Samples)?.Get(name);

        protected ISample? GetSampleFromResourceFiles(string name, ISampleInfo sample)
            => (sample.IsHitsound ? resourceHitsounds.Value : resources?.AudioManager?.Samples)?.Get(name);

        public readonly Live<SkinInfo> SkinInfo;

        public SkinConfiguration Configuration { get; set; }

        public IDictionary<GlobalSkinnableContainers, SkinLayoutInfo> LayoutInfos => layoutInfos;

        private readonly Dictionary<GlobalSkinnableContainers, SkinLayoutInfo> layoutInfos =
            [];

        public abstract ISample? GetSample(ISampleInfo sampleInfo);

        public Texture? GetTexture(string componentName) => GetTexture(componentName, default, default);

        public abstract Texture? GetTexture(string componentName, WrapMode wrapModeS, WrapMode wrapModeT);

        public abstract IBindable<TValue>? GetConfig<TLookup, TValue>(TLookup lookup)
            where TLookup : notnull
            where TValue : notnull;

        private readonly ResourceStore<byte[]> store = new();

        public string Name { get; }

        protected IResourceStore<byte[]>? FallbackStore { get; }

        /// <summary>
        /// The immutable content identity advertised by an exact package store, when this instance owns one.
        /// </summary>
        internal string? PackageContentRevision { get; }

        /// <summary>
        /// Copies the files owned by this exact skin into an editable archive, without consulting another revision.
        /// </summary>
        internal void WriteEditorArchive(Stream destination, SkinInfo draftInfo, CancellationToken cancellationToken = default)
        {
            IEnumerable<string> names = FallbackStore is ISkinPackageRevisionResourceStore exactStore
                ? exactStore.Files.Select(file => file.ResourceName)
                : SkinInfo.PerformRead(info => info.Files.Select(file => file.Filename).ToArray());

            using var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);
            foreach (string name in names)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // The new metadata gives the editable copy its own import identity, even before any layout is changed.
                if (string.Equals(name, "skininfo.json", StringComparison.OrdinalIgnoreCase))
                    continue;

                using Stream source = store.GetStream(name)
                                      ?? throw new InvalidDataException("An editor draft source file is missing from its revision.");
                using Stream target = archive.CreateEntry(name, CompressionLevel.NoCompression).Open();
                source.CopyToAsync(target, cancellationToken).GetAwaiter().GetResult();
            }

            using Stream metadata = archive.CreateEntry("skininfo.json", CompressionLevel.NoCompression).Open();
            cancellationToken.ThrowIfCancellationRequested();
            byte[] json = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(draftInfo));
            metadata.Write(json);
        }

        private readonly object gameplayPackagePrepareGate = new();

        internal GameplaySkinPreparedPackage? PreparedGameplaySkinPackage { get; private set; }

        public GameplaySkinSceneManifest? PreparedGameplaySkinManifest => PreparedGameplaySkinPackage?.Manifest;

        public IReadOnlyList<GameplaySkinOptionDefinition> GameplayOptions => PreparedGameplaySkinManifest?.Options ?? Array.Empty<GameplaySkinOptionDefinition>();

        public IReadOnlyList<GameplaySkinAuthorLayout> GameplayLayouts => PreparedGameplaySkinManifest?.AuthorLayouts ?? Array.Empty<GameplaySkinAuthorLayout>();

        /// <summary>Optional non-gameplay pages captured together with this owner's exact package revision.</summary>
        public SkinPageDocument? Pages => PreparedGameplaySkinPackage?.Pages?.Document;

        internal SkinPagePreparedPackage? PreparedPages => PreparedGameplaySkinPackage?.Pages;

        // The editor mutates the draft's layout, never the source page or its artwork. Keep the
        // exact revision copied into the draft available through save, undo and target changes.
        private SkinCurrentRevisionLease? editorPageSource;
        internal Skin ResultsPageOwner => editorPageSource?.Revision.Owner ?? this;

        internal void RetainEditorPageSource(SkinCurrentRevision source)
        {
            if (source.Owner.Pages?.ResultsV2 != null)
                editorPageSource = source.AcquireOperationLease();
        }

        /// <summary>Freezes one selected combination for a new gameplay root, without changing this skin or an active root.</summary>
        public GameplaySkinContentSelection PrepareGameplaySkinContent(GameplaySkinOptionValues options, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            GameplaySkinPreparedPackage package = PrepareGameplaySkinPackage(cancellationToken);
            GameplaySkinPreparedPackage selected = package.Select(options, cancellationToken);
            return new GameplaySkinContentSelection(this, options, selected, selected.MaterialDocument ?? GameplaySkinDocument);
        }

        public GameplaySkinDocument GetGameplaySkinDocument(GameplaySkinLayoutContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (context.ContentSelection == null)
                return GameplaySkinDocument;
            context.ContentSelection.ValidateOwner(this);
            return context.ContentSelection.MaterialDocument;
        }

        internal GameplaySkinPreparedPackage PrepareGameplaySkinPackage(CancellationToken cancellationToken)
        {
            lock (gameplayPackagePrepareGate)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return PreparedGameplaySkinPackage ??= GameplaySkinPreparedPackage.Prepare(
                    (name, limit) => TryCaptureGameplaySkinResource(name, limit, out byte[] bytes) ? bytes : null,
                    GetCurrentRevisionContentIdentity(), SkinInfo.ID,
                    (resources as SkinManager)?.ScriptAuthorizations, cancellationToken,
                    FallbackStore is SkinPackageRevisionResourceStore exactStore ? exactStore.CaptureResourceReference : null);
            }
        }

        internal void InstallPreparedGameplaySkinPackage(GameplaySkinPreparedPackage package)
        {
            if (!string.Equals(package.ContentRevision, GetCurrentRevisionContentIdentity(), StringComparison.Ordinal))
                throw new InvalidOperationException("A prepared author package must retain the exact skin content revision.");
            lock (gameplayPackagePrepareGate)
            {
                if (PreparedGameplaySkinPackage != null)
                    throw new InvalidOperationException("The immutable author package has already been prepared.");
                PreparedGameplaySkinPackage = package;
            }
        }

        internal Texture PrepareGameplaySkinTexture(GameplaySkinCapturedSceneResource captured)
        {
            if (resources == null)
                throw new InvalidOperationException("Preparing an author texture requires the owning renderer.");
            var upload = new TextureUpload(captured.CreateImage());
            Texture? texture = null;
            try
            {
                bool nearest = captured.Source.Filtering == GameplaySkinSceneTextureFiltering.Nearest;
                texture = resources.Renderer.CreateTexture(upload.Width, upload.Height,
                    // Author nearest sampling uses the original pixels at every size, including Veldrid backends.
                    manualMipmaps: nearest, filteringMode: nearest ? TextureFilteringMode.Nearest : TextureFilteringMode.Linear);
                // Texture.SetData transfers this upload to the draw-thread queue. Its pixel buffer must remain
                // alive until the native texture completes the upload and disposes it.
                texture.SetData(upload);
                return texture;
            }
            catch
            {
                upload.Dispose();
                texture?.Dispose();
                throw;
            }
        }

        /// <summary>
        /// The sole C2 whole-package identity projection used when publishing or preparing this exact skin owner.
        /// </summary>
        internal string GetCurrentRevisionContentIdentity()
        {
            if (!string.IsNullOrEmpty(PackageContentRevision))
                return PackageContentRevision;

            return SkinInfo.PerformRead(info =>
                !string.IsNullOrEmpty(info.Hash)
                    ? info.Hash
                    : $"record:{info.ID:D}");
        }

        /// <summary>
        /// The one immutable shared-codec result produced from this instance's exact configuration bytes.
        /// Ruleset adapters may rebind only its revision identity; they must never reopen or retokenize skin.ini.
        /// </summary>
        public GameplaySkinDocument GameplaySkinDocument { get; private set; } = null!;

        /// <summary>
        /// Whether this source may contribute C4 package-author declarations. Legacy beatmap skins deliberately opt out:
        /// their existing colours, samples and direct resource compatibility remain, but C4 defines no beatmap-local
        /// sidecar, capture or reload authority.
        /// </summary>
        public virtual bool AllowsGameplaySkinDocumentAuthoring => true;

        /// <summary>
        /// Captures one validated package resource for the C5 background scene preparer.
        /// </summary>
        /// <remarks>
        /// This is deliberately internal and returns a defensive copy. The scene renderer never receives this store
        /// and therefore cannot perform a post-publication filesystem or package lookup. Exact managed/external skins
        /// are backed by their immutable revision store; ordinary imported skins remain protected by the C2
        /// participant/work-lease and current-revision revalidation surrounding preparation.
        /// </remarks>
        internal bool TryCaptureGameplaySkinResource(string resourceName, int maximumBytes, out byte[] bytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);

            if (!SkinPackageResourceNameValidator.TryNormalise(resourceName, out string normalisedName, out _)
                || !string.Equals(resourceName, normalisedName, StringComparison.Ordinal))
            {
                throw new ArgumentException("A gameplay scene resource name must be one canonical package-relative path.", nameof(resourceName));
            }

            // Exact capsule metadata is trusted and lets the boundary reject an oversized source before the
            // resource view allocates its defensive copy.
            if (FallbackStore is ISkinPackageRevisionResourceStore exactStore)
            {
                SkinPackageFileRevision? file = exactStore.Files.FirstOrDefault(file =>
                    string.Equals(file.ResourceName, normalisedName, StringComparison.OrdinalIgnoreCase));
                if (file != null && file.Length > maximumBytes)
                    throw new InvalidDataException("A gameplay scene resource exceeds its prepared byte budget.");
            }

            byte[]? captured = store.Get(normalisedName);

            if (captured == null)
            {
                bytes = [];
                return false;
            }

            if (captured.Length > maximumBytes)
                throw new InvalidDataException("A gameplay scene resource exceeds its prepared byte budget.");

            bytes = [.. captured];
            return true;
        }

        /// <summary>
        /// Construct a new skin.
        /// </summary>
        /// <param name="skin">The skin's metadata. Usually a live realm object.</param>
        /// <param name="resources">Access to game-wide resources.</param>
        /// <param name="fallbackStore">An optional fallback store which will be used for file lookups that are not serviced by realm user storage.</param>
        /// <param name="configurationFilename">An optional filename to read the skin configuration from. If not provided, the configuration will be retrieved from the storage using "skin.ini".</param>
        protected Skin(SkinInfo skin, IStorageResourceProvider? resources, IResourceStore<byte[]>? fallbackStore = null, string configurationFilename = @"skin.ini")
            : this(skin, resources, fallbackStore, configurationFilename, useExactPackageStore: false)
        {
        }

        /// <summary>
        /// Construct a skin whose package bytes come exclusively from one immutable captured revision.
        /// </summary>
        /// <remarks>
        /// Renderer, audio and texture-loader services still come from <paramref name="resources"/>, but the global
        /// Realm file store is deliberately absent. This overload is restricted to the managed-folder factory path.
        /// </remarks>
        protected Skin(
            SkinInfo skin,
            IStorageResourceProvider? resources,
            IResourceStore<byte[]>? fallbackStore,
            string configurationFilename,
            bool useExactPackageStore)
        {
            this.resources = resources;
            resourceHitsounds = new Lazy<ISampleStore?>(() => resources?.AudioManager?.GetSampleStore(applyGlobalAdjustments: false));

            GameplaySkinDocument = decodeGameplaySkinDocument(ReadOnlyMemory<byte>.Empty);

            Name = skin.Name;

            if (useExactPackageStore && fallbackStore is not ISkinPackageRevisionResourceStore)
                throw new InvalidOperationException("An exact package skin requires an immutable revision resource store.");

            PackageContentRevision = (fallbackStore as ISkinPackageRevisionResourceStore)?.ContentRevision;

            if (resources != null)
            {
                SkinInfo = useExactPackageStore
                    ? createDetachedInfoSnapshot(skin).ToLiveUnmanaged()
                    : skin.ToLive(resources.RealmAccess);

                if (!useExactPackageStore)
                    store.AddStore(new RealmBackedResourceStore<SkinInfo>(SkinInfo, resources.Files, resources.RealmAccess));

                RecycleSamples();
                Textures = new TextureStore(resources.Renderer, CreateTextureLoaderStore(resources, store));
            }
            else
            {
                // Generally only used for tests.
                SkinInfo = skin.ToLiveUnmanaged();
            }

            FallbackStore = fallbackStore;
            if (fallbackStore != null)
                store.AddStore(fallbackStore);

            using var configurationStream = store.GetStream(configurationFilename);

            if (configurationStream != null)
            {
                Configuration = new LegacySkinDecoder().CreateTemplateObject();
                SetDefaultConfiguration();

                // The exact bytes are captured once; all semantic decoders consume the retained shared-codec tokens.
                ParseConfigurationStream(configurationStream);
                Debug.Assert(Configuration != null);
            }
            else
            {
                Configuration = new SkinConfiguration
                {
                    // generally won't be hit as we always write a `skin.ini` on import, but best be safe than sorry.
                    // see https://github.com/peppy/osu-stable-reference/blob/1531237b63392e82c003c712faa028406073aa8f/osu!/Graphics/Skinning/SkinManager.cs#L297-L298
                    LegacyVersion = SkinConfiguration.LATEST_VERSION,
                    IsLatestVersion = true,
                };
                SetDefaultConfiguration();
            }

            // skininfo files may be null for default skin.
            foreach (GlobalSkinnableContainers skinnableTarget in Enum.GetValues<GlobalSkinnableContainers>())
            {
                string filename = $"{skinnableTarget}.json";

                byte[]? bytes = store?.Get(filename);

                if (bytes == null)
                    continue;

                try
                {
                    string jsonContent = Encoding.UTF8.GetString(bytes);

                    var layoutInfo = parseLayoutInfo(jsonContent, skinnableTarget);
                    if (layoutInfo == null)
                        continue;

                    // Older OMS skins use Results.json for an overlay on the original results screen.
                    // A 1223 layout containing dedicated results components can only load on the new screen.
                    // ResultsV2.json, when present, is the separately saved OMS customisation and takes priority.
                    if (skinnableTarget == GlobalSkinnableContainers.Results && layoutInfo.AllDrawables.Any(requiresResultsScreen))
                        layoutInfos.TryAdd(GlobalSkinnableContainers.ResultsV2, layoutInfo);
                    else
                        layoutInfos[skinnableTarget] = layoutInfo;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to load skin configuration.");
                }
            }
        }

        private static SkinInfo createDetachedInfoSnapshot(SkinInfo source)
            => new()
            {
                ID = source.ID,
                Name = source.Name,
                Creator = source.Creator,
                InstantiationInfo = source.InstantiationInfo,
                Hash = source.Hash,
                Protected = source.Protected,
                FilesystemStoragePath = source.FilesystemStoragePath,
                IsExternalFilesystemStorage = source.IsExternalFilesystemStorage,
                FilesystemStorageAuthorityOwner = source.FilesystemStorageAuthorityOwner,
                DeletePending = source.DeletePending,
            };

        /// <summary>
        /// Recreates <see cref="Samples"/>.
        /// All users of samples from the skin are expected to manually re-retrieve their samples from this skin after this is called.
        /// Exposed as public for the purpose of e.g. editing flows where the skin's set of available samples changes.
        /// In such a scenario a full recycle of the store is required to avoid accidentally retrieving stale samples that don't exist in the skin anymore.
        /// </summary>
        public void RecycleSamples()
        {
            Samples?.Dispose();
            hitsounds?.Dispose();

            Samples = createSampleStore(applyGlobalAdjustments: true);
            hitsounds = createSampleStore(applyGlobalAdjustments: false);
        }

        private ISampleStore? createSampleStore(bool applyGlobalAdjustments)
        {
            var samples = resources?.AudioManager?.GetSampleStore(store, applyGlobalAdjustments: applyGlobalAdjustments);

            if (samples != null)
            {
                samples.PlaybackConcurrency = OsuGameBase.SAMPLE_CONCURRENCY;

                // osu-stable performs audio lookups in order of wav -> mp3 -> ogg.
                // The GetSampleStore() call above internally adds wav and mp3, so ogg is added at the end to ensure expected ordering.
                samples.AddExtension(@"ogg");
            }

            return samples;
        }

        protected virtual IResourceStore<TextureUpload> CreateTextureLoaderStore(IStorageResourceProvider resources, IResourceStore<byte[]> storage)
            => new MaxDimensionLimitedTextureLoaderStore(resources.CreateTextureLoaderStore(storage));

        protected virtual void SetDefaultConfiguration()
        {
        }

        protected virtual void ParseConfigurationStream(Stream stream)
        {
            ArgumentNullException.ThrowIfNull(stream);

            if (stream.CanSeek)
                stream.Seek(0, SeekOrigin.Begin);

            using var snapshot = new MemoryStream();
            stream.CopyTo(snapshot);
            byte[] exactBytes = snapshot.ToArray();
            GameplaySkinDocument = decodeGameplaySkinDocument(exactBytes);

            Configuration = new LegacySkinDecoder().Decode(GameplaySkinDocument, Configuration);

            // Legacy subclass adapters still consume the same captured configuration during construction. Leaving the
            // caller stream at the beginning preserves that compatibility without reopening the package resource.
            if (stream.CanSeek)
                stream.Seek(0, SeekOrigin.Begin);
        }

        private static GameplaySkinDocument decodeGameplaySkinDocument(ReadOnlyMemory<byte> exactBytes)
        {
            string contentRevision = Convert.ToHexString(SHA256.HashData(exactBytes.Span)).ToLowerInvariant();
            return GameplaySkinDocumentCodec.Decode(
                exactBytes,
                GameplaySkinDocumentIdentity.CreateUnboundPackageParse(contentRevision));
        }

        /// <summary>
        /// Remove all stored customisations for the provided target.
        /// </summary>
        /// <param name="targetContainer">The target container to reset.</param>
        public void ResetDrawableTarget(SkinnableContainer targetContainer)
        {
            LayoutInfos.Remove(targetContainer.Lookup.Lookup);
        }

        /// <summary>
        /// Update serialised information for the provided target.
        /// </summary>
        /// <param name="targetContainer">The target container to serialise to this skin.</param>
        public void UpdateDrawableTarget(SkinnableContainer targetContainer)
        {
            if (!LayoutInfos.TryGetValue(targetContainer.Lookup.Lookup, out var layoutInfo))
                layoutInfos[targetContainer.Lookup.Lookup] = layoutInfo = new SkinLayoutInfo();

            layoutInfo.Update(targetContainer.Lookup.Ruleset, [.. ((ISerialisableDrawableContainer)targetContainer).CreateSerialisedInfo()]);
        }

        public virtual Drawable? GetDrawableComponent(ISkinComponentLookup lookup)
        {
            switch (lookup)
            {
                // This fallback is important for user skins which use SkinnableSprites.
                case SkinnableSprite.SpriteComponentLookup sprite:
                    return this.GetAnimation(sprite.LookupName, false, false, maxSize: sprite.MaxSize);

                case UserSkinComponentLookup userLookup:
                    switch (userLookup.Component)
                    {
                        case GlobalSkinnableContainerLookup containerLookup:
                            // It is important to return null if the user has not configured this yet.
                            // This allows skin transformers the opportunity to provide default components.
                            if (!LayoutInfos.TryGetValue(containerLookup.Lookup, out var layoutInfo)) return null;
                            if (!layoutInfo.TryGetDrawableInfo(containerLookup.Ruleset, out var drawableInfos)) return null;

                            if (containerLookup.Lookup == GlobalSkinnableContainers.ResultsV2)
                            {
                                // A layout with an authored panel and no matching page cannot supply a score.
                                if (ResultsPageOwner.Pages?.ResultsV2 == null && drawableInfos.Any(d => d.Type == typeof(AuthoredResultsPanel)))
                                    return null;
                                return new AuthoredResultsLayout(ResultsPageOwner) { ChildrenEnumerable = drawableInfos.Select(i => i.CreateInstance()) };
                            }

                            return new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                ChildrenEnumerable = drawableInfos.Select(i => i.CreateInstance())
                            };
                    }

                    break;
            }

            return null;
        }

        #region Deserialisation & Migration

        private SkinLayoutInfo? parseLayoutInfo(string jsonContent, GlobalSkinnableContainers target)
        {
            SkinLayoutInfo? layout = null;

            // handle namespace changes...
            jsonContent = jsonContent.Replace(@"osu.Game.Screens.Play.SongProgress", @"osu.Game.Screens.Play.HUD.DefaultSongProgress");
            jsonContent = jsonContent.Replace(@"osu.Game.Screens.Play.HUD.LegacyComboCounter", @"osu.Game.Skinning.LegacyComboCounter");
            jsonContent = jsonContent.Replace(@"osu.Game.Skinning.LegacyComboCounter", @"osu.Game.Skinning.LegacyDefaultComboCounter");
            jsonContent = jsonContent.Replace(@"osu.Game.Screens.Play.HUD.PerformancePointsCounter", @"osu.Game.Skinning.Triangles.TrianglesPerformancePointsCounter");
            jsonContent = jsonContent.Replace(@"osu.Game.Screens.Play.HUD.UnstableRateCounter", @"osu.Game.Skinning.Triangles.TrianglesUnstableRateCounter");

            try
            {
                // First attempt to deserialise using the new SkinLayoutInfo format
                layout = JsonConvert.DeserializeObject<SkinLayoutInfo>(jsonContent);
            }
            catch (Exception ex)
            {
                Logger.Log($"Deserialising skin layout to {nameof(SkinLayoutInfo)} failed. Falling back to {nameof(SerialisedDrawableInfo)}[].\nDetails: {ex}");
            }

            // If deserialisation using SkinLayoutInfo fails, attempt to deserialise using the old naked list.
            if (layout == null)
            {
                var deserializedContent = JsonConvert.DeserializeObject<IEnumerable<SerialisedDrawableInfo>>(jsonContent);
                if (deserializedContent == null)
                    return null;

                layout = new SkinLayoutInfo { Version = 0 };
                layout.Update(null, [.. deserializedContent]);

                Logger.Log($"Ferrying {deserializedContent.Count()} components in {target} to global section of new {nameof(SkinLayoutInfo)} format");
            }

            for (int i = layout.Version + 1; i <= SkinLayoutInfo.LATEST_VERSION; i++)
                applyMigration(layout, target, i);

            layout.Version = SkinLayoutInfo.LATEST_VERSION;

            // Imported layouts bypass the editor placement checks. A results component outside
            // a results screen would try to resolve its score before the layer could reject it.
            bool allowResults = target is GlobalSkinnableContainers.Results or GlobalSkinnableContainers.ResultsV2;
            foreach (var (key, drawables) in layout.DrawableInfo.ToArray())
            {
                // Each panel owns a whole page of textures. Reject duplicates before any children are loaded.
                var valid = drawables.Where(d => isValidDrawable(d, allowResults)).ToArray();
                if (valid.Count(d => d.Type == typeof(AuthoredResultsPanel)) > 1)
                    throw new InvalidDataException("OMS-SKIN-PAGE-duplicate-panel");
                layout.DrawableInfo[key] = valid;
            }

            return layout;
        }

        private static bool requiresResultsScreen(SerialisedDrawableInfo drawable)
            => typeof(IResultsSkinComponent).IsAssignableFrom(drawable.Type)
               || drawable.Children.Any(requiresResultsScreen);

        private static bool isValidDrawable(SerialisedDrawableInfo di, bool allowResults)
        {
            if (di == null || !typeof(ISerialisableDrawable).IsAssignableFrom(di.Type))
                return false;

            if (!allowResults && typeof(IResultsSkinComponent).IsAssignableFrom(di.Type))
                return false;

            foreach (var child in di.Children)
            {
                if (!isValidDrawable(child, allowResults) || child.Type == typeof(AuthoredResultsPanel))
                    return false;
            }

            return true;
        }

        private void applyMigration(SkinLayoutInfo layout, GlobalSkinnableContainers target, int version)
        {
            switch (version)
            {
                case 1:
                {
                    // Combo counters were moved out of the global HUD components into per-ruleset.
                    // This is to allow some rulesets to customise further (ie. mania and catch moving the combo to within their play area).
                    if (target != GlobalSkinnableContainers.MainHUDComponents ||
                        !layout.TryGetDrawableInfo(null, out var globalHUDComponents) ||
                        resources == null)
                        break;

                    var comboCounters = globalHUDComponents.Where(c =>
                        c.Type.Name == nameof(LegacyDefaultComboCounter) ||
                        c.Type.Name == nameof(DefaultComboCounter) ||
                        c.Type.Name == nameof(ArgonComboCounter)).ToArray();

                    layout.Update(null, [.. globalHUDComponents.Except(comboCounters)]);

                    resources.RealmAccess.Run(r =>
                    {
                        foreach (var ruleset in r.All<RulesetInfo>())
                        {
                            layout.Update(ruleset, layout.TryGetDrawableInfo(ruleset, out var rulesetHUDComponents)
                                ? [.. rulesetHUDComponents, .. comboCounters]
                                : comboCounters);
                        }
                    });

                    break;
                }
            }
        }

        #endregion

        #region Disposal

        ~Skin()
        {
            // required to potentially clean up sample store from audio hierarchy.
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private bool isDisposed;

        protected virtual void Dispose(bool isDisposing)
        {
            if (isDisposed)
                return;

            isDisposed = true;

            editorPageSource?.Dispose();
            editorPageSource = null;
            PreparedGameplaySkinPackage = null;

            Textures?.Dispose();
            Samples?.Dispose();
            hitsounds?.Dispose();
            if (resourceHitsounds.IsValueCreated)
                resourceHitsounds.Value?.Dispose();
            FallbackStore?.Dispose();

            store.Dispose();
        }

        #endregion

        public override string ToString() => $"{GetType().ReadableName()} {{ Name: {Name} }}";

        private static readonly ThreadLocal<int> nested_level = new(() => 0);

        [Conditional("SKIN_LOOKUP_DEBUG")]
        internal static void LogLookupDebug(object callingClass, object lookup, LookupDebugType type, [CallerMemberName] string callerMethod = "")
        {
            string icon = string.Empty;
            int level = nested_level.Value;

            switch (type)
            {
                case LookupDebugType.Hit:
                    icon = "🟢 hit";
                    break;

                case LookupDebugType.Miss:
                    icon = "🔴 miss";
                    break;

                case LookupDebugType.Enter:
                    nested_level.Value++;
                    break;

                case LookupDebugType.Exit:
                    nested_level.Value--;
                    if (nested_level.Value == 0)
                        Logger.Log(string.Empty);
                    return;
            }

            string lookupString = lookup.ToString() ?? string.Empty;
            string callingClassString = callingClass.ToString() ?? string.Empty;

            Logger.Log($"{string.Join(null, Enumerable.Repeat("|-", level))}{callingClassString}.{callerMethod}(lookup: {lookupString}) {icon}");
        }

        internal enum LookupDebugType
        {
            Hit,
            Miss,
            Enter,
            Exit
        }

        IReadOnlyList<Color4>? IHasComboColours.ComboColours => Configuration.ComboColours;
        List<Color4> IHasComboColours.CustomComboColours => Configuration.CustomComboColours;
        Dictionary<string, Color4> IHasCustomColours.CustomColours => Configuration.CustomColours;
    }
}
