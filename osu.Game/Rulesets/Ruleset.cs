// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Game.Screens.RankingV2.Extended;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.EnumExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Bindings;
using osu.Framework.IO.Stores;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Legacy;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.IR;
using osu.Game.Online.Leaderboards;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Configuration;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Edit;
using osu.Game.Rulesets.Filter;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Replays.Types;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Scoring;
using osu.Game.Screens.Edit.Setup;
using osu.Game.Screens.Ranking.Expanded.Accuracy;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osu.Game.Skinning;
using osu.Game.Users;
using osuTK;

namespace osu.Game.Rulesets
{
    public abstract class Ruleset
    {
        public RulesetInfo RulesetInfo { get; }

        private static readonly ConcurrentDictionary<string, IMod[]> mod_reference_cache = new ConcurrentDictionary<string, IMod[]>();

        /// <summary>
        /// Version history:
        /// 2022.205.0   FramedReplayInputHandler.CollectPendingInputs renamed to FramedReplayHandler.CollectReplayInputs.
        /// 2022.822.0   All strings return values have been converted to LocalisableString to allow for localisation support.
        /// 2026.818.0   Support for ruleset-specific key bindings in editor:
        ///              - `Ruleset.AvailableVariants` renamed to <see cref="GameplayVariants"/>
        ///              - Variant ID <see cref="EDITOR_VARIANT"/> reserved for editor key bindings
        ///              - Overriders of <see cref="GetVariantName"/> should ensure to return an appropriate string for <see cref="EDITOR_VARIANT"/>
        ///              - <see cref="HitObjectComposer{TObject,TAction}"/> gains a second generic parameter, representing the enumeration type with relevant actions
        ///                (it is strongly encouraged to keep it the same as the type in <see cref="RulesetInputManager{T}"/>,
        ///                as the same ID space is used in realm for storing them)
        /// </summary>
        public const string CURRENT_RULESET_API_VERSION = "2026.818.0";

        /// <summary>
        /// Define the ruleset API version supported by this ruleset.
        /// Ruleset implementations should be updated to support the latest version to ensure they can still be loaded.
        /// </summary>
        /// <remarks>
        /// Generally, all ruleset implementations should point this directly to <see cref="CURRENT_RULESET_API_VERSION"/>.
        /// This will ensure that each time you compile a new release, it will pull in the most recent version.
        /// See https://github.com/ppy/osu/wiki/Breaking-Changes for full details on required ongoing changes.
        /// </remarks>
        public virtual string RulesetAPIVersionSupported => string.Empty;

        /// <summary>
        /// A queryable source containing all available mods.
        /// Call <see cref="IMod.CreateInstance"/> for consumption purposes.
        /// </summary>
        public IEnumerable<IMod> AllMods
        {
            get
            {
                // Is the case for many test usages.
                if (string.IsNullOrEmpty(ShortName))
                    return CreateAllMods();

                if (!mod_reference_cache.TryGetValue(ShortName, out var mods))
                    mod_reference_cache[ShortName] = mods = CreateAllMods().Cast<IMod>().ToArray();

                return mods;
            }
        }

        /// <summary>
        /// Returns fresh instances of all mods.
        /// </summary>
        /// <remarks>
        /// This comes with considerable allocation overhead. If only accessing for reference purposes (ie. not changing bindables / settings)
        /// use <see cref="AllMods"/> instead.
        /// </remarks>
        public IEnumerable<Mod> CreateAllMods() => Enum.GetValues<ModType>()
                                                       // Confine all mods of each mod type into a single IEnumerable<Mod>
                                                       .SelectMany(GetModsFor)
                                                       // Filter out all null mods
                                                       // This is to handle old rulesets which were doing mods bad. Can be removed at some point we are sure nulls will not appear here.
                                                       // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
                                                       .Where(mod => mod != null)
                                                       // Resolve MultiMods as their .Mods property
                                                       .SelectMany(mod => (mod as MultiMod)?.Mods ?? new[] { mod });

        /// <summary>
        /// Returns a fresh instance of the mod matching the specified acronym.
        /// </summary>
        /// <param name="acronym">The acronym to query for .</param>
        public Mod? CreateModFromAcronym(string acronym)
        {
            return AllMods.FirstOrDefault(m => string.Equals(m.Acronym, acronym, StringComparison.OrdinalIgnoreCase))?.CreateInstance();
        }

        /// <summary>
        /// Returns a fresh instance of the mod matching the specified type.
        /// </summary>
        public T? CreateMod<T>()
            where T : Mod
        {
            return AllMods.FirstOrDefault(m => m is T)?.CreateInstance() as T;
        }

        /// <summary>
        /// Creates an enumerable with mods that are supported by the ruleset for the supplied <paramref name="type"/>.
        /// </summary>
        /// <remarks>
        /// If there are no applicable mods from the given <paramref name="type"/> in this ruleset,
        /// then the proper behaviour is to return an empty enumerable.
        /// <see langword="null"/> mods should not be present in the returned enumerable.
        /// </remarks>
        public abstract IEnumerable<Mod> GetModsFor(ModType type);

        /// <summary>
        /// Converts mods from legacy enum values. Do not override if you're not a legacy ruleset.
        /// </summary>
        /// <param name="mods">The legacy enum which will be converted.</param>
        /// <returns>An enumerable of constructed <see cref="Mod"/>s.</returns>
        public virtual IEnumerable<Mod> ConvertFromLegacyMods(LegacyMods mods) => Array.Empty<Mod>();

        /// <summary>
        /// Converts mods to legacy enum values. Do not override if you're not a legacy ruleset.
        /// </summary>
        /// <param name="mods">The mods which will be converted.</param>
        /// <returns>A single bitwise enumerable value representing (to the best of our ability) the mods.</returns>
        public virtual LegacyMods ConvertToLegacyMods(Mod[] mods)
        {
            var value = LegacyMods.None;

            foreach (var mod in mods)
            {
                switch (mod)
                {
                    case ModNoFail:
                        value |= LegacyMods.NoFail;
                        break;

                    case ModEasy:
                        value |= LegacyMods.Easy;
                        break;

                    case ModHidden:
                        value |= LegacyMods.Hidden;
                        break;

                    case ModHardRock:
                        value |= LegacyMods.HardRock;
                        break;

                    case ModPerfect:
                        value |= LegacyMods.Perfect | LegacyMods.SuddenDeath;
                        break;

                    case ModSuddenDeath:
                        value |= LegacyMods.SuddenDeath;
                        break;

                    case ModNightcore:
                        value |= LegacyMods.Nightcore | LegacyMods.DoubleTime;
                        break;

                    case ModDoubleTime:
                        value |= LegacyMods.DoubleTime;
                        break;

                    case ModRelax:
                        value |= LegacyMods.Relax;
                        break;

                    case ModHalfTime:
                        value |= LegacyMods.HalfTime;
                        break;

                    case ModFlashlight:
                        value |= LegacyMods.Flashlight;
                        break;

                    case ModCinema:
                        value |= LegacyMods.Cinema | LegacyMods.Autoplay;
                        break;

                    case ModAutoplay:
                        value |= LegacyMods.Autoplay;
                        break;

                    case ModScoreV2:
                        value |= LegacyMods.ScoreV2;
                        break;
                }
            }

            return value;
        }

        public ModAutoplay? GetAutoplayMod() => CreateMod<ModAutoplay>();

        public ModTouchDevice? GetTouchDeviceMod() => CreateMod<ModTouchDevice>();

        public virtual IRulesetModStatePersistence? CreateModStatePersistence(IRulesetConfigManager? configManager) => null;

        /// <summary>
        /// Creates a <see cref="ScoreMultiplierCalculator"/> relevant to this ruleset.
        /// </summary>
        public virtual ScoreMultiplierCalculator CreateScoreMultiplierCalculator(ScoreMultiplierContext context) => new ScoreMultiplierCalculator(context);

        /// <summary>
        /// Create a transformer which adds lookups specific to a ruleset to skin sources.
        /// </summary>
        /// <param name="skin">The source skin.</param>
        /// <param name="beatmap">The current beatmap.</param>
        /// <returns>A skin with a transformer applied, or null if no transformation is provided by this ruleset.</returns>
        public virtual ISkin? CreateSkinTransformer(ISkin skin, IBeatmap beatmap) => null;

        protected Ruleset()
        {
            RulesetInfo = new RulesetInfo
            {
                Name = Description,
                ShortName = ShortName,
                OnlineID = (this as ILegacyRuleset)?.LegacyID ?? -1,
                InstantiationInfo = GetType().GetInvariantInstantiationInfo(),
                Available = true,
            };
        }

        /// <summary>
        /// Attempt to create a hit renderer for a beatmap
        /// </summary>
        /// <param name="beatmap">The beatmap to create the hit renderer for.</param>
        /// <param name="mods">The <see cref="Mod"/>s to apply.</param>
        /// <exception cref="BeatmapInvalidForRulesetException">Unable to successfully load the beatmap to be usable with this ruleset.</exception>
        public abstract DrawableRuleset CreateDrawableRulesetWith(IBeatmap beatmap, IReadOnlyList<Mod>? mods = null);

        /// <summary>
        /// Creates a <see cref="ScoreProcessor"/> for this <see cref="Ruleset"/>.
        /// </summary>
        /// <returns>The score processor.</returns>
        public virtual ScoreProcessor CreateScoreProcessor() => new ScoreProcessor(this);

        /// <summary>
        /// Creates a <see cref="HealthProcessor"/> for this <see cref="Ruleset"/>.
        /// </summary>
        /// <returns>The health processor.</returns>
        public virtual HealthProcessor CreateHealthProcessor(double drainStartTime) => new DrainingHealthProcessor(drainStartTime);

        /// <summary>
        /// Creates a <see cref="IBeatmapConverter"/> to convert a <see cref="IBeatmap"/> to one that is applicable for this <see cref="Ruleset"/>.
        /// </summary>
        /// <param name="beatmap">The <see cref="IBeatmap"/> to be converted.</param>
        /// <returns>The <see cref="IBeatmapConverter"/>.</returns>
        public abstract IBeatmapConverter CreateBeatmapConverter(IBeatmap beatmap);

        /// <summary>
        /// Optionally creates a <see cref="IBeatmapProcessor"/> to alter a <see cref="IBeatmap"/> after it has been converted.
        /// </summary>
        /// <param name="beatmap">The <see cref="IBeatmap"/> to be processed.</param>
        /// <returns>The <see cref="IBeatmapProcessor"/>.</returns>
        public virtual IBeatmapProcessor? CreateBeatmapProcessor(IBeatmap beatmap) => null;

        public abstract DifficultyCalculator CreateDifficultyCalculator(IWorkingBeatmap beatmap);

        /// <summary>
        /// Optionally creates a <see cref="PerformanceCalculator"/> to generate performance data from the provided score.
        /// </summary>
        /// <returns>A performance calculator instance for the provided score.</returns>
        public virtual PerformanceCalculator? CreatePerformanceCalculator() => null;

        public virtual HitObjectComposer? CreateHitObjectComposer() => null;

        public virtual IBeatmapVerifier? CreateBeatmapVerifier() => null;

        public virtual Drawable CreateIcon() => new SpriteIcon { Icon = FontAwesome.Solid.QuestionCircle };

        public virtual IResourceStore<byte[]> CreateResourceStore() => new NamespacedResourceStore<byte[]>(new DllResourceStore(GetType().Assembly), @"Resources");

        public abstract string Description { get; }

        public virtual RulesetSettingsSubsection? CreateSettings() => null;

        /// <summary>
        /// Can be overridden to add ruleset-specific sections to the key binding settings panel.
        /// </summary>
        public virtual IEnumerable<Drawable> CreateKeyBindingSections() => Array.Empty<Drawable>();

        /// <summary>
        /// Creates the <see cref="IRulesetConfigManager"/> for this <see cref="Ruleset"/>.
        /// </summary>
        /// <param name="settings">The <see cref="SettingsStore"/> to store the settings.</param>
        public virtual IRulesetConfigManager? CreateConfig(SettingsStore? settings) => null;

        /// <summary>
        /// A unique short name to reference this ruleset in online requests.
        /// </summary>
        public abstract string ShortName { get; }

        /// <summary>
        /// The playing verb to be shown in the <see cref="UserActivity.InGame"/> activities.
        /// </summary>
        public virtual string PlayingVerb => "Playing";

        /// <summary>
        /// Whether the beatmap's audio track should be played during gameplay.
        /// </summary>
        /// <remarks>
        /// Rulesets whose gameplay audio is fully self-contained (e.g. BMS, where every sound is a keysound triggered by
        /// the chart) should return <c>false</c>. For those, the imported audio file only exists to provide a song-select
        /// preview, and must not be heard over the gameplay audio. When <c>false</c>, gameplay runs on a silent virtual
        /// track instead of the beatmap track. Defaults to <c>true</c>.
        /// </remarks>
        public virtual bool PlayBeatmapTrackDuringGameplay => true;

        /// <summary>
        /// A list of available variant ids.
        /// </summary>
        public virtual IEnumerable<int> GameplayVariants => new[] { 0 };

        /// <summary>
        /// A list of all available variants.
        /// Includes special variants like <see cref="EDITOR_VARIANT"/>.
        /// </summary>
        public IEnumerable<int> AllVariants => GameplayVariants.Append(EDITOR_VARIANT);

        /// <summary>
        /// A special variant used for supporting editor-specific customisable key bindings.
        /// </summary>
        public const int EDITOR_VARIANT = int.MaxValue;

        /// <summary>
        /// Get a list of default keys for the specified variant.
        /// </summary>
        /// <param name="variant">A variant.</param>
        /// <returns>A list of valid <see cref="KeyBinding"/>s.</returns>
        public virtual IEnumerable<KeyBinding> GetDefaultKeyBindings(int variant = 0) => Array.Empty<KeyBinding>();

        /// <summary>
        /// Text that describes what variants in a ruleset are.
        /// Override this to provide better copy than the generic "Variant" text which may not tell users much.
        /// </summary>
        public virtual LocalisableString VariantDescription => "Variant";

        /// <summary>
        /// Gets the name for a key binding variant. This is used for display in the settings overlay.
        /// </summary>
        /// <param name="variant">The variant.</param>
        /// <returns>A descriptive name of the variant.</returns>
        public virtual LocalisableString GetVariantName(int variant) => string.Empty;

        /// <summary>
        /// Returns the ID of the variant that is applicable for the given <paramref name="beatmapInfo"/>, given the current active <paramref name="mods"/>.
        /// </summary>
        public virtual int GetVariantForBeatmap(IBeatmapInfo beatmapInfo, IReadOnlyList<Mod>? mods = null) => 0;

        /// <summary>
        /// For rulesets which support legacy (osu-stable) replay conversion, this method will create an empty replay frame
        /// for conversion use.
        /// </summary>
        /// <returns>An empty frame for the current ruleset, or null if unsupported.</returns>
        public virtual IConvertibleReplayFrame? CreateConvertibleReplayFrame() => null;

        /// <summary>
        /// Allows rulesets to attach persisted, ruleset-specific data to a <see cref="ScoreInfo"/>
        /// before it is imported and shown on the results screen.
        /// </summary>
        /// <param name="score">The score to mutate.</param>
        /// <param name="playableBeatmap">The <see cref="IBeatmap"/>, converted for this <see cref="Ruleset"/> with all relevant <see cref="Mod"/>s applied.</param>
        public virtual void PrepareScoreInfoForResults(ScoreInfo score, IBeatmap playableBeatmap)
        {
        }

        /// <summary>
        /// Captures the actual playable conditions of a new play for opt-in OMS IR submission after local saving.
        /// </summary>
        /// <param name="playableBeatmap">The converted beatmap with this play's mods applied.</param>
        /// <param name="sourceBeatmapInfo">The original chart identity verified by the working beatmap loader.</param>
        /// <returns>A captured context, or null when this ruleset does not support OMS IR.</returns>
        public virtual OmsIrSubmissionContext? CaptureOmsIrSubmissionContext(IBeatmap playableBeatmap, IBeatmapInfo sourceBeatmapInfo) => null;

        /// <summary>The website scope proven by persisted chart metadata, or null when the player must select a scope on the website.</summary>
        public virtual string? GetOmsWebsiteKeymode(IBeatmapInfo beatmapInfo) => null;

        /// <summary>The final playable key count, after conversion and mods, used for per-key skin selection.</summary>
        public virtual int? GetGameplaySkinKeyCount(IBeatmap playableBeatmap) => null;

        /// <summary>Predicts the playable key count for editor compatibility checks, using the ruleset's converter rules.</summary>
        public virtual int? GetGameplaySkinKeyCount(IBeatmapInfo beatmapInfo, IReadOnlyList<Mod> mods) => null;

        /// <summary>
        /// Creates the main accuracy / rank display shown in the expanded results panel.
        /// </summary>
        /// <param name="score">The score being displayed.</param>
        /// <param name="withFlair">Whether to show the first-load results flair animation.</param>
        public virtual Drawable CreateResultsAccuracyDisplay(ScoreInfo score, bool withFlair = false) => new AccuracyCircle(score, withFlair);

        /// <summary>
        /// Creates the rank badge shown in the contracted results panel.
        /// </summary>
        /// <param name="score">The score being displayed.</param>
        public virtual Drawable CreateResultsRankBadge(ScoreInfo score) => new DrawableRank(score.Rank);

        /// <summary>
        /// The ruleset's authoritative clear outcome for a saved score. Null means that this record does not contain
        /// a reliable outcome; completing a play and meeting a ruleset's clear condition may be different facts.
        /// </summary>
        public virtual bool? GetResultsClearState(ScoreInfo score) => score.Passed;

        /// <summary>Separate a known chart level from its label. Preserve arbitrary difficulty names verbatim.</summary>
        public virtual (string Label, int? Level) GetResultsDifficulty(IBeatmapInfo beatmap) => (beatmap.DifficultyName, null);

        /// <summary>Local comparison rules shared by the gameplay graph and the previous score column.</summary>
        public virtual bool CanCompareGameplayScore(ScoreInfo score) => true;

        public virtual IReadOnlyList<APIMod> GetGameplayComparisonMods(IReadOnlyList<APIMod> mods) => mods;

        /// <summary>A missing measurement stays absent. A lamp is independent of finishing the chart.</summary>
        public readonly record struct ResultsDisplayValues(string? Grade, string? ClearType, double? FinalGauge = null, double? GaugeThreshold = null,
                                                           long? Notes = null, long? Poor = null, long? MissCount = null, bool FullCombo = false,
                                                           int? DeadNote = null, string? GaugeType = null, bool DoublePlay = false, bool ComboBreaksAvailable = true,
                                                           long? MaximumScore = null, int? GradeOrder = null, int? LampOrder = null)
        {
            /// <summary>Notes judged with a combo-breaking result, including consecutive misses at zero combo.</summary>
            public long? ComboBreakNotes { get; init; }

            /// <summary>The chart measure of the last counted note at an early failure, when known.</summary>
            public int? DeadMeasure { get; init; }

            /// <summary>Whether this play explicitly used automatic scratching.</summary>
            public bool AutoScratch { get; init; }
        }

        public virtual ResultsDisplayValues GetResultsDisplayValues(ScoreInfo score)
            => new ResultsDisplayValues(score.Rank switch
            {
                ScoreRank.X or ScoreRank.XH => "SS",
                ScoreRank.SH => "S",
                _ => score.Rank.ToString(),
            }, score.Passed ? "CLEAR" : "FAILED", GradeOrder: (int)(score.Rank switch
            {
                ScoreRank.XH => ScoreRank.X,
                ScoreRank.SH => ScoreRank.S,
                _ => score.Rank,
            }));

        /// <summary>
        /// Returns optional label text to display above the main score counter in the expanded results panel.
        /// </summary>
        /// <param name="score">The score being displayed.</param>
        public virtual LocalisableString? GetResultsScoreLabel(ScoreInfo score) => null;

        /// <summary>
        /// Creates the statistics for a <see cref="ScoreInfo"/> to be displayed in the results screen.
        /// </summary>
        /// <param name="score">The <see cref="ScoreInfo"/> to create the statistics for. The score is guaranteed to have <see cref="ScoreInfo.HitEvents"/> populated.</param>
        /// <param name="playableBeatmap">The <see cref="IBeatmap"/>, converted for this <see cref="Ruleset"/> with all relevant <see cref="Mod"/>s applied.</param>
        /// <returns>The <see cref="StatisticItem"/>s to display.</returns>
        public virtual StatisticItem[] CreateStatisticsForScore(ScoreInfo score, IBeatmap playableBeatmap) => Array.Empty<StatisticItem>();

        public virtual ExtendedRankingRulesetContent CreateStatisticsForResults(IScoreInfo score, IBeatmap playableBeatmap)
            => new ExtendedRankingRulesetContent(Array.Empty<Drawable>, Array.Empty<Drawable>);

        /// <summary>
        /// Returns a ruleset-specific key used to keep local score displays separated into independent buckets.
        /// </summary>
        /// <remarks>
        /// This is intended for cases where a ruleset needs local bests, replays, or leaderboards to remain separated
        /// even when beatmap, ruleset, and exact mod filters would otherwise match.
        /// A return value of <see langword="null"/> means no extra bucketing is required.
        /// </remarks>
        /// <param name="score">The score being inspected.</param>
        public virtual string? GetScoreDisplayBucket(ScoreInfo score) => null;

        /// <summary>
        /// Returns the active ruleset-specific score display bucket for a mod selection.
        /// </summary>
        /// <remarks>
        /// This is used by local score displays to determine which bucket should be visible before a score exists.
        /// A return value of <see langword="null"/> means no extra bucketing is required.
        /// </remarks>
        /// <param name="mods">The active mods.</param>
        /// <param name="totalScoreVersion">The recorded scoring version, or null for a new play.</param>
        public virtual string? GetScoreDisplayBucket(IReadOnlyList<Mod>? mods, int? totalScoreVersion = null) => null;

        /// <summary>
        /// Get all <see cref="HitResult"/>s for this ruleset which are important enough to displayed to the end user.
        /// Used for results display purposes, where it can't be determined if zero-count means the user has not achieved any or the type is not used by this ruleset.
        /// </summary>
        /// <remarks>
        /// <see cref="HitResult.Miss"/> is implicitly included. Special types like <see cref="HitResult.IgnoreHit"/> are not returned by this method.
        /// Values are returned as ordered by <see cref="OrderAttribute"/>.
        /// </remarks>
        /// <returns>
        /// All relevant <see cref="HitResult"/>s along with a display-friendly name.
        /// </returns>
        public virtual IEnumerable<(HitResult result, LocalisableString displayName)> GetHitResultsForDisplay()
        {
            var validResults = GetValidHitResults();

            // enumerate over ordered list to guarantee return order is stable.
            foreach (var result in EnumExtensions.GetValuesInOrder<HitResult>())
            {
                switch (result)
                {
                    // hard blocked types, should never be displayed even if the ruleset tells us to.
                    case HitResult.None:
                    case HitResult.IgnoreHit:
                    case HitResult.IgnoreMiss:
                    case HitResult.ComboBreak:
                    // display is handled as a completion count with corresponding "hit" type.
                    case HitResult.LargeTickMiss:
                    case HitResult.SmallTickMiss:
                        continue;
                }

                if (result == HitResult.Miss || validResults.Contains(result))
                    yield return (result, GetDisplayNameForHitResult(result));
            }
        }

        /// <summary>
        /// Get all valid <see cref="HitResult"/>s for this ruleset.
        /// Used for strict validation purposes. The ruleset should return ALL applicable <see cref="HitResult"/> types here
        /// (except <see cref="HitResult.None"/> and obsolete types).
        /// </summary>
        public virtual IEnumerable<HitResult> GetValidHitResults() => EnumExtensions.GetValuesInOrder<HitResult>();

        /// <summary>
        /// Get a display friendly name for the specified result type.
        /// </summary>
        /// <param name="result">The result type to get the name for.</param>
        /// <returns>The display name.</returns>
        public virtual LocalisableString GetDisplayNameForHitResult(HitResult result) => result.GetLocalisableDescription();

        /// <summary>
        /// Gets the score count that should be displayed for the specified result type.
        /// </summary>
        /// <param name="score">The score being displayed.</param>
        /// <param name="result">The result type to get the display count for.</param>
        /// <returns>The count to display.</returns>
        public virtual int GetDisplayCountForHitResult(ScoreInfo score, HitResult result)
            => score.Statistics.GetValueOrDefault(result);

        /// <summary>
        /// Applies changes to difficulty attributes for presenting to a user a rough estimate of how mods affect difficulty.
        /// Importantly, this should NOT BE USED FOR ANY CALCULATIONS.
        ///
        /// It is also not always correct, and arguably is never correct depending on your frame of mind.
        /// </summary>
        /// <param name="beatmapInfo">The <see cref="IBeatmapInfo"/> for which to display the adjusted difficulty.</param>
        /// <param name="mods">The active mods.</param>
        /// <returns>The adjusted difficulty attributes.</returns>
        public virtual BeatmapDifficulty GetAdjustedDisplayDifficulty(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods)
        {
            BeatmapDifficulty adjustedDifficulty = new BeatmapDifficulty(beatmapInfo.Difficulty);

            foreach (var mod in mods.OfType<IApplicableToDifficulty>())
                mod.ApplyToDifficulty(adjustedDifficulty);

            return adjustedDifficulty;
        }

        /// <summary>
        /// Returns a list of <see cref="RulesetBeatmapAttribute"/>s to be displayed wherever it is wanted to display a given beatmap's difficulty information.
        /// The returned data includes both material changes to difficulty from <see cref="IApplicableToDifficulty"/> mods,
        /// as well as "effective" adjustments coming from <see cref="GetAdjustedDisplayDifficulty"/>.
        /// </summary>
        public virtual IEnumerable<RulesetBeatmapAttribute> GetBeatmapAttributesForDisplay(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods)
        {
            var originalDifficulty = beatmapInfo.Difficulty;
            var adjustedDifficulty = GetAdjustedDisplayDifficulty(beatmapInfo, mods);

            yield return new RulesetBeatmapAttribute(SongSelectStrings.CircleSize, @"CS", originalDifficulty.CircleSize, adjustedDifficulty.CircleSize, 10);
            yield return new RulesetBeatmapAttribute(SongSelectStrings.ApproachRate, @"AR", originalDifficulty.ApproachRate, adjustedDifficulty.ApproachRate, 10);
            yield return new RulesetBeatmapAttribute(SongSelectStrings.Accuracy, @"OD", originalDifficulty.OverallDifficulty, adjustedDifficulty.OverallDifficulty, 10);
            yield return new RulesetBeatmapAttribute(SongSelectStrings.HPDrain, @"HP", originalDifficulty.DrainRate, adjustedDifficulty.DrainRate, 10);
        }

        public virtual IEnumerable<RulesetBeatmapAttribute> GetBeatmapAttributesForRankedPlayCard(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods) =>
            GetBeatmapAttributesForDisplay(beatmapInfo, mods);

        /// <summary>
        /// Returns optional ruleset-specific accent data for a song select beatmap panel representing the provided score.
        /// Returning <c>null</c> keeps the default panel visuals.
        /// </summary>
        public virtual SongSelectPanelAccent? GetSongSelectPanelAccent(ScoreInfo score) => null;

        /// <summary>
        /// Creates an optional ruleset-specific component to be displayed in the song select beatmap details area.
        /// </summary>
        /// <param name="beatmap">The currently selected working beatmap bindable.</param>
        public virtual Drawable? CreateBeatmapDetailsComponent(IBindable<WorkingBeatmap> beatmap) => null;

        /// <summary>
        /// Creates ruleset-specific beatmap filter criteria to be used on the song select screen.
        /// </summary>
        public virtual IRulesetFilterCriteria? CreateRulesetFilterCriteria() => null;

        /// <summary>
        /// Called once when the song select screen is ready, before the first filter operation runs.
        /// Rulesets that require early initialisation (e.g. backfill of per-beatmap statistics)
        /// should override this method.
        /// </summary>
        public virtual void OnSongSelectSetup(BeatmapManager beatmapManager, RealmAccess realmAccess, Storage storage, INotificationOverlay notifications, Action? onCacheUpdated = null) { }

        /// <summary>
        /// Returns the song select sorting modes that should be exposed for this ruleset.
        /// </summary>
        public virtual IReadOnlyList<SortMode> GetAvailableSongSelectSortModes()
            => Enum.GetValues<SortMode>()
                   .Where(mode => mode is not SortMode.ClearLamp and not SortMode.Accuracy and not SortMode.Misses)
                   .ToArray();

        /// <summary>
        /// Compares two local scores for song select score-based sorts.
        /// </summary>
        public virtual int CompareSongSelectScores(SortMode sort, ScoreInfo? a, ScoreInfo? b)
        {
            switch (sort)
            {
                case SortMode.Accuracy:
                    return (b?.Accuracy ?? double.MinValue).CompareTo(a?.Accuracy ?? double.MinValue);

                case SortMode.Misses:
                    return getMissCount(a).CompareTo(getMissCount(b));

                default:
                    throw new ArgumentOutOfRangeException(nameof(sort), sort, null);
            }

            static int getMissCount(ScoreInfo? score)
                => score?.Statistics.GetValueOrDefault(HitResult.Miss, 0) ?? int.MaxValue;
        }

        /// <summary>
        /// Returns the song select grouping modes that should be exposed for this ruleset.
        /// </summary>
        public virtual IReadOnlyList<GroupMode> GetAvailableSongSelectGroupModes()
            => Enum.GetValues<GroupMode>().Where(mode => mode is not GroupMode.DifficultyTable and not GroupMode.ExternalLibrary and not GroupMode.InternalLibrary and not GroupMode.Keys).ToArray();

        /// <summary>
        /// Whether the specified song select grouping is ruleset-specific hierarchical grouping.
        /// Hierarchical groupings are rendered via <see cref="GroupDefinition"/> trees rather than
        /// the shared flat grouping switch in <see cref="BeatmapCarouselFilterGrouping"/>.
        /// </summary>
        public virtual bool IsSongSelectGroupingHierarchical(GroupMode mode) => false;

        /// <summary>
        /// Whether switching to the specified song select grouping should reset the carousel to the root level.
        /// This is evaluated when entering song select fresh and when the active group mode changes.
        /// </summary>
        public virtual bool ShouldResetSongSelectGroupToRoot(GroupMode mode) => false;

        /// <summary>
        /// Returns optional ruleset-specific group definitions for the supplied beatmap.
        /// Only queried when the active song select group mode is ruleset-specific.
        /// </summary>
        public virtual IEnumerable<GroupDefinition> GetSongSelectGroupDefinitions(GroupMode mode, IBeatmapInfo beatmapInfo)
            => Array.Empty<GroupDefinition>();

        /// <summary>
        /// Can be overridden to add ruleset-specific sections to the editor beatmap setup screen.
        /// </summary>
        public virtual IEnumerable<Drawable> CreateEditorSetupSections() =>
        [
            new MetadataSection(),
            new DifficultySection(),
            new FillFlowContainer
            {
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(25),
                Children = new Drawable[]
                {
                    new ResourcesSection
                    {
                        RelativeSizeAxes = Axes.X,
                    },
                    new ColoursSection
                    {
                        RelativeSizeAxes = Axes.X,
                    }
                }
            },
            new DesignSection(),
        ];

        /// <summary>
        /// Can be overridden to avoid showing scroll speed changes in the editor.
        /// </summary>
        public virtual bool EditorShowScrollSpeed => true;
    }
}
