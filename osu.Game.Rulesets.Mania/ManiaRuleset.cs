// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Game.Localisation.Mania;
using osu.Game.Online.Placeholders;
using osu.Game.Screens.RankingV2.Extended;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Bindings;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Formats;
using osu.Game.Beatmaps.Legacy;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Localisation;
using osu.Game.Online.IR;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Configuration;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Edit;
using osu.Game.Rulesets.Filter;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.Configuration;
using osu.Game.Rulesets.Mania.Difficulty;
using osu.Game.Rulesets.Mania.Edit;
using osu.Game.Rulesets.Mania.Edit.Setup;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Mania.Replays;
using osu.Game.Rulesets.Mania.Scoring;
using osu.Game.Rulesets.Mania.Skinning;
using osu.Game.Rulesets.Mania.Skinning.Argon;
using osu.Game.Rulesets.Mania.Skinning.Default;
using osu.Game.Rulesets.Mania.Skinning.Legacy;
using osu.Game.Rulesets.Mania.Skinning.Oms;
using osu.Game.Rulesets.Mania.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Replays.Types;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Scoring.Legacy;
using osu.Game.Rulesets.UI;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Screens.Edit.Setup;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osuTK;

namespace osu.Game.Rulesets.Mania
{
    public class ManiaRuleset : Ruleset, ILegacyRuleset, IGameplaySkinLayoutPreparer
    {
        private const string bms_decoded_beatmap_type = "osu.Game.Rulesets.Bms.Beatmaps.BmsDecodedBeatmap";
        private const string bms_to_mania_converter_factory_type = "osu.Game.Rulesets.Bms.Beatmaps.BmsToManiaBeatmapConverterFactory";
        private const string bms_ruleset_assembly = "osu.Game.Rulesets.Bms";

        /// <summary>
        /// The maximum number of supported keys in a single stage.
        /// </summary>
        public const int MAX_STAGE_KEYS = 10;

        public override DrawableRuleset CreateDrawableRulesetWith(IBeatmap beatmap, IReadOnlyList<Mod>? mods = null) => new DrawableManiaRuleset(this, beatmap, mods);

        public GameplaySkinLayoutPreparationResult PrepareGameplaySkinLayout(
            IBeatmap beatmap,
            IReadOnlyDependencyContainer dependencies,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(beatmap);
            ArgumentNullException.ThrowIfNull(dependencies);

            if (beatmap is not ManiaBeatmap maniaBeatmap)
                throw new ArgumentException("Mania gameplay layout preparation requires the actual mania beatmap.", nameof(beatmap));

            GameplaySkinLayoutRevisionOwner owner = dependencies.Get<GameplaySkinLayoutRevisionOwner>();

            if (owner.PackageRevision.SourceKind == GameplaySkinPackageSourceKind.Compatibility)
                throw new InvalidOperationException("A managed mania gameplay root requires an exact package revision.");

            if (owner.CurrentPublication != null)
                throw new InvalidOperationException("A mania gameplay root may publish exactly one immutable layout.");

            ManiaRulesetConfigManager config = dependencies.Get<IRulesetConfigCache>().GetConfigFor(this) as ManiaRulesetConfigManager
                                                ?? throw new InvalidOperationException("Mania gameplay layout preparation requires the final ruleset configuration.");
            GameplaySkinScrollDirection direction = config.Get<ManiaScrollingDirection>(ManiaRulesetSetting.ScrollDirection) == ManiaScrollingDirection.Up
                ? GameplaySkinScrollDirection.Up
                : GameplaySkinScrollDirection.Down;
            if (!ManiaGameplaySkinLayout.TryPrepareAndPublish(
                    maniaBeatmap,
                    dependencies.Get<ISkinSource>(),
                    owner,
                    dependencies.Get<GameHost>(),
                    direction,
                    cancellationToken,
                    out GameplaySkinLayoutPublication? publication,
                    dependencies.Get<SkinOptionPreferences>()))
            {
                return GameplaySkinLayoutPreparationResult.Retry;
            }

            GameplaySkinLayoutPublication exactPublication = publication
                                                             ?? throw new InvalidOperationException("The mania ruleset received no committed layout publication.");

            if (!ReferenceEquals(exactPublication, owner.CurrentPublication)
                || !ReferenceEquals(exactPublication.Snapshot.Context.PackageRevision, owner.PackageRevision))
            {
                throw new InvalidOperationException("The mania ruleset did not retain the exact committed layout publication.");
            }

            return GameplaySkinLayoutPreparationResult.Prepared;
        }

        public override ScoreProcessor CreateScoreProcessor() => new ManiaScoreProcessor();

        public override HealthProcessor CreateHealthProcessor(double drainStartTime) => new ManiaHealthProcessor(drainStartTime);

        public override IBeatmapConverter CreateBeatmapConverter(IBeatmap beatmap)
        {
            if (beatmap.GetType().FullName == bms_decoded_beatmap_type && tryCreateBmsConverter(beatmap, out var converter))
                return converter;

            return new ManiaBeatmapConverter(beatmap, this);
        }

        // Reflection cached at class init so each carousel filter pass over a large BMS library doesn't pay
        // Type.GetType + GetMethod + Invoke per beatmap (mirrors the pattern already used in DrawableManiaRuleset).
        private static readonly Type? bms_converter_factory_type = Type.GetType($"{bms_to_mania_converter_factory_type}, {bms_ruleset_assembly}", throwOnError: false);
        private static readonly Func<IBeatmap, bool>? bms_can_create_converter = createConverterFactoryDelegate<Func<IBeatmap, bool>>("CanCreate");
        private static readonly Func<IBeatmap, Ruleset, IBeatmapConverter>? bms_create_converter = createConverterFactoryDelegate<Func<IBeatmap, Ruleset, IBeatmapConverter>>("Create");

        private static TDelegate? createConverterFactoryDelegate<TDelegate>(string methodName) where TDelegate : Delegate
        {
            MethodInfo? method = bms_converter_factory_type?.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);

            return method == null ? null : (TDelegate)Delegate.CreateDelegate(typeof(TDelegate), method);
        }

        private bool tryCreateBmsConverter(IBeatmap beatmap, out IBeatmapConverter converter)
        {
            converter = null!;

            if (bms_can_create_converter?.Invoke(beatmap) is not true)
                return false;

            if (bms_create_converter?.Invoke(beatmap, this) is not IBeatmapConverter createdConverter)
                return false;

            converter = createdConverter;
            return true;
        }

        public override PerformanceCalculator CreatePerformanceCalculator() => new ManiaPerformanceCalculator();

        public const string SHORT_NAME = "mania";

        public override OmsIrSubmissionContext CaptureOmsIrSubmissionContext(IBeatmap playableBeatmap, IBeatmapInfo sourceBeatmapInfo)
        {
            if (playableBeatmap is not ManiaBeatmap maniaBeatmap)
                throw new ArgumentException("Mania IR requires the actual playable mania beatmap.", nameof(playableBeatmap));

            return new OmsIrSubmissionContext(SHORT_NAME, $"mania_{maniaBeatmap.TotalColumns}k", sourceBeatmapInfo);
        }

        public override string? GetOmsWebsiteKeymode(IBeatmapInfo beatmapInfo) => beatmapInfo.Ruleset.ShortName is SHORT_NAME or "bms"
            ? $"mania_{GetKeyCount(beatmapInfo, Array.Empty<Mod>())}k" : null;

        public override string RulesetAPIVersionSupported => CURRENT_RULESET_API_VERSION;

        public override HitObjectComposer CreateHitObjectComposer() => new ManiaHitObjectComposer(this);

        public override IBeatmapVerifier CreateBeatmapVerifier() => new ManiaBeatmapVerifier();

        public override ISkin? CreateSkinTransformer(ISkin skin, IBeatmap beatmap)
        {
            switch (skin)
            {
                case OmsSkin:
                    return new OmsSkinTransformer(new ManiaOmsSkinTransformer(skin, beatmap));

                case TrianglesSkin:
                    return new ManiaTrianglesSkinTransformer(skin, beatmap);

                case ArgonSkin:
                    return new ManiaArgonSkinTransformer(skin, beatmap);

                case DefaultLegacySkin:
                case RetroSkin:
                    return new ManiaClassicSkinTransformer(skin, beatmap);

                case LegacySkin:
                    return new ManiaLegacySkinTransformer(skin, beatmap);
            }

            return null;
        }

        public override IEnumerable<Mod> ConvertFromLegacyMods(LegacyMods mods)
        {
            if (mods.HasFlag(LegacyMods.Nightcore))
                yield return new ManiaModNightcore();
            else if (mods.HasFlag(LegacyMods.DoubleTime))
                yield return new ManiaModDoubleTime();

            if (mods.HasFlag(LegacyMods.Perfect))
                yield return new ManiaModPerfect();
            else if (mods.HasFlag(LegacyMods.SuddenDeath))
                yield return new ManiaModSuddenDeath();

            if (mods.HasFlag(LegacyMods.Cinema))
                yield return new ManiaModCinema();
            else if (mods.HasFlag(LegacyMods.Autoplay))
                yield return new ManiaModAutoplay();

            if (mods.HasFlag(LegacyMods.Easy))
                yield return new ManiaModEasy();

            if (mods.HasFlag(LegacyMods.FadeIn))
                yield return new ManiaModFadeIn();

            if (mods.HasFlag(LegacyMods.Flashlight))
                yield return new ManiaModFlashlight();

            if (mods.HasFlag(LegacyMods.HalfTime))
                yield return new ManiaModHalfTime();

            if (mods.HasFlag(LegacyMods.HardRock))
                yield return new ManiaModHardRock();

            if (mods.HasFlag(LegacyMods.Hidden))
                yield return new ManiaModHidden();

            if (mods.HasFlag(LegacyMods.Key1))
                yield return new ManiaModKey1();

            if (mods.HasFlag(LegacyMods.Key2))
                yield return new ManiaModKey2();

            if (mods.HasFlag(LegacyMods.Key3))
                yield return new ManiaModKey3();

            if (mods.HasFlag(LegacyMods.Key4))
                yield return new ManiaModKey4();

            if (mods.HasFlag(LegacyMods.Key5))
                yield return new ManiaModKey5();

            if (mods.HasFlag(LegacyMods.Key6))
                yield return new ManiaModKey6();

            if (mods.HasFlag(LegacyMods.Key7))
                yield return new ManiaModKey7();

            if (mods.HasFlag(LegacyMods.Key8))
                yield return new ManiaModKey8();

            if (mods.HasFlag(LegacyMods.Key9))
                yield return new ManiaModKey9();

            if (mods.HasFlag(LegacyMods.KeyCoop))
                yield return new ManiaModDualStages();

            if (mods.HasFlag(LegacyMods.NoFail))
                yield return new ManiaModNoFail();

            if (mods.HasFlag(LegacyMods.Random))
                yield return new ManiaModRandom();

            if (mods.HasFlag(LegacyMods.Mirror))
                yield return new ManiaModMirror();

            if (mods.HasFlag(LegacyMods.ScoreV2))
                yield return new ManiaModScoreV2();
        }

        public override LegacyMods ConvertToLegacyMods(Mod[] mods)
        {
            var value = base.ConvertToLegacyMods(mods);

            foreach (var mod in mods)
            {
                switch (mod)
                {
                    case ManiaModKey1:
                        value |= LegacyMods.Key1;
                        break;

                    case ManiaModKey2:
                        value |= LegacyMods.Key2;
                        break;

                    case ManiaModKey3:
                        value |= LegacyMods.Key3;
                        break;

                    case ManiaModKey4:
                        value |= LegacyMods.Key4;
                        break;

                    case ManiaModKey5:
                        value |= LegacyMods.Key5;
                        break;

                    case ManiaModKey6:
                        value |= LegacyMods.Key6;
                        break;

                    case ManiaModKey7:
                        value |= LegacyMods.Key7;
                        break;

                    case ManiaModKey8:
                        value |= LegacyMods.Key8;
                        break;

                    case ManiaModKey9:
                        value |= LegacyMods.Key9;
                        break;

                    case ManiaModDualStages:
                        value |= LegacyMods.KeyCoop;
                        break;

                    case ManiaModFadeIn:
                        value |= LegacyMods.FadeIn;
                        value &= ~LegacyMods.Hidden; // this is toggled on in the base call due to inheritance, but we don't want that.
                        break;

                    case ManiaModMirror:
                        value |= LegacyMods.Mirror;
                        break;

                    case ManiaModRandom:
                        value |= LegacyMods.Random;
                        break;
                }
            }

            return value;
        }

        public override IEnumerable<Mod> GetModsFor(ModType type)
        {
            switch (type)
            {
                case ModType.DifficultyReduction:
                    return new Mod[]
                    {
                        new ManiaModEasy(),
                        new ManiaModNoFail(),
                        new MultiMod(new ManiaModHalfTime(), new ManiaModDaycore()),
                        new ManiaModNoRelease(),
                    };

                case ModType.DifficultyIncrease:
                    return new Mod[]
                    {
                        new ManiaModHardRock(),
                        new MultiMod(new ManiaModSuddenDeath(), new ManiaModPerfect()),
                        new MultiMod(new ManiaModDoubleTime(), new ManiaModNightcore()),
                        new MultiMod(new ManiaModFadeIn(), new ManiaModHidden(), new ManiaModCover()),
                        new ManiaModFlashlight(),
                        new ModAccuracyChallenge(),
                    };

                case ModType.Conversion:
                    return new Mod[]
                    {
                        new ManiaModRandom(),
                        new ManiaModDualStages(),
                        new ManiaModMirror(),
                        new ManiaModDifficultyAdjust(),
                        new ManiaModClassic(),
                        new ManiaModInvert(),
                        new ManiaModConstantSpeed(),
                        new ManiaModHoldOff(),
                        new MultiMod(
                            new ManiaModKey1(),
                            new ManiaModKey2(),
                            new ManiaModKey3(),
                            new ManiaModKey4(),
                            new ManiaModKey5(),
                            new ManiaModKey6(),
                            new ManiaModKey7(),
                            new ManiaModKey8(),
                            new ManiaModKey9(),
                            new ManiaModKey10()
                        ),
                    };

                case ModType.Automation:
                    return new Mod[]
                    {
                        new MultiMod(new ManiaModAutoplay(), new ManiaModCinema()),
                    };

                case ModType.Fun:
                    return new Mod[]
                    {
                        new MultiMod(new ModWindUp(), new ModWindDown()),
                        new ManiaModMuted(),
                        new ModAdaptiveSpeed()
                    };

                case ModType.System:
                    return new Mod[]
                    {
                        new ManiaModScoreV2(),
                    };

                default:
                    return Array.Empty<Mod>();
            }
        }

        public override ScoreMultiplierCalculator CreateScoreMultiplierCalculator(ScoreMultiplierContext context) => new ManiaScoreMultiplierCalculator(context);

        public override string Description => "osu!mania";

        public override string ShortName => SHORT_NAME;

        public override string PlayingVerb => "Smashing keys";

        public override Drawable CreateIcon() => new SpriteIcon { Icon = OsuIcon.RulesetMania };

        public override DifficultyCalculator CreateDifficultyCalculator(IWorkingBeatmap beatmap) => new ManiaDifficultyCalculator(RulesetInfo, beatmap);

        public int LegacyID => 3;

        public ILegacyScoreSimulator CreateLegacyScoreSimulator() => new ManiaLegacyScoreSimulator();

        public override IConvertibleReplayFrame CreateConvertibleReplayFrame() => new ManiaReplayFrame();

        public override IRulesetConfigManager CreateConfig(SettingsStore? settings) => new ManiaRulesetConfigManager(settings, RulesetInfo);

        public override RulesetSettingsSubsection CreateSettings() => new ManiaSettingsSubsection(this);

        public override LocalisableString VariantDescription => ManiaRulesetStrings.VariantDescription;

        public override IEnumerable<int> GameplayVariants
        {
            get
            {
                for (int i = 1; i <= MAX_STAGE_KEYS; i++)
                    yield return (int)PlayfieldType.Single + i;
                for (int i = 2; i <= MAX_STAGE_KEYS * 2; i++)
                {
                    if (i % 2 == 0 || (i > MAX_STAGE_KEYS && i <= LegacyBeatmapDecoder.MAX_MANIA_KEY_COUNT))
                        yield return (int)PlayfieldType.Dual + i;
                }
            }
        }

        public override IEnumerable<KeyBinding> GetDefaultKeyBindings(int variant = 0)
        {
            if (variant == EDITOR_VARIANT)
            {
                return
                [
                    new KeyBinding(InputKey.Number2, ManiaAction.EditorNoteTool),
                    new KeyBinding(InputKey.Number3, ManiaAction.EditorHoldNoteTool),
                ];
            }

            switch (getPlayfieldType(variant))
            {
                case PlayfieldType.Single:
                    return new SingleStageVariantGenerator(variant).GenerateMappings();

                case PlayfieldType.Dual:
                    var (left, right) = StageDefinition.SplitDualColumns(variant - (int)PlayfieldType.Dual);
                    return new DualStageVariantGenerator(left, right).GenerateMappings();
            }

            return Array.Empty<KeyBinding>();
        }

        public override LocalisableString GetVariantName(int variant)
        {
            if (variant == EDITOR_VARIANT)
                return base.GetVariantName(variant);

            switch (getPlayfieldType(variant))
            {
                default:
                    return $"{variant}K";

                case PlayfieldType.Dual:
                {
                    var (left, right) = StageDefinition.SplitDualColumns(variant - (int)PlayfieldType.Dual);
                    return $"{left}K + {right}K";
                }
            }
        }

        /// <summary>
        /// Finds the <see cref="PlayfieldType"/> that corresponds to a variant value.
        /// </summary>
        /// <param name="variant">The variant value.</param>
        /// <returns>The <see cref="PlayfieldType"/> that corresponds to <paramref name="variant"/>.</returns>
        private PlayfieldType getPlayfieldType(int variant)
        {
            return (PlayfieldType)Enum.GetValues(typeof(PlayfieldType)).Cast<int>().OrderDescending().First(v => variant >= v);
        }

        public override IEnumerable<HitResult> GetValidHitResults()
        {
            return new[]
            {
                HitResult.Perfect,
                HitResult.Great,
                HitResult.Good,
                HitResult.Ok,
                HitResult.Meh,
                HitResult.Miss,

                HitResult.IgnoreHit,
                HitResult.ComboBreak,
                HitResult.IgnoreMiss,
            };
        }

        private static readonly string currentScoreBucket = LegacyScoreEncoder.LATEST_VERSION.ToString(CultureInfo.InvariantCulture);
        private static readonly string originalScoreBucket = LegacyScoreEncoder.FIRST_OMS_SCORE_VERSION.ToString(CultureInfo.InvariantCulture);

        public override ResultsDisplayValues GetResultsDisplayValues(ScoreInfo score)
        {
            int notes = score.MaximumStatistics.GetValueOrDefault(HitResult.Perfect);
            return base.GetResultsDisplayValues(score) with
            {
                Notes = notes > 0 ? notes : null,
                MissCount = score.Passed && score.Statistics.Count > 0 ? score.Statistics.GetValueOrDefault(HitResult.Miss) : null,
                FullCombo = score.Passed && score.IsPerfect(),
                MaximumScore = score.BeatmapInfo != null && notes > 0 && score.TotalScoreVersion == LegacyScoreEncoder.LATEST_VERSION
                               && !score.MaximumStatistics.Any(pair => pair.Key.IsBonus() && pair.Value != 0)
                    ? (long)Math.Round(ScoreProcessor.MAX_SCORE * CreateScoreMultiplierCalculator(new ScoreMultiplierContext(score.BeatmapInfo.Difficulty, score)).CalculateFor(score.Mods))
                    : null,
            };
        }

        public override string GetScoreDisplayBucket(ScoreInfo score)
            => GetScoreDisplayBucket(null, score.TotalScoreVersion);

        public override string GetScoreDisplayBucket(IReadOnlyList<Mod>? mods, int? totalScoreVersion = null)
            => totalScoreVersion switch
            {
                null or LegacyScoreEncoder.LATEST_VERSION => currentScoreBucket,
                LegacyScoreEncoder.FIRST_OMS_SCORE_VERSION => originalScoreBucket,
                _ => totalScoreVersion.Value.ToString(CultureInfo.InvariantCulture),
            };

        public override StatisticItem[] CreateStatisticsForScore(ScoreInfo score, IBeatmap playableBeatmap) => new[]
        {
            new StatisticItem("Performance Breakdown", () => new PerformanceBreakdownChart(score)
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y
            }),
            new StatisticItem("Timing Distribution", () => new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 15),
                Children = new Drawable[]
                {
                    new HitEventTimingDistributionGraph(score.HitEvents)
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 150,
                    },
                    new SimpleStatisticTable(1, new SimpleStatisticItem[]
                    {
                        new AverageHitError(score.HitEvents),
                        new UnstableRate(score.HitEvents),
                    }),
                },
            }, requiresHitEvents: true)
        };

        public override ExtendedRankingRulesetContent CreateStatisticsForResults(IScoreInfo score, IBeatmap playableBeatmap)
        {
            IEnumerable<Drawable> leftColumn()
            {
                if (score is IScoreWithReplayData scoreWithReplayData)
                    yield return new TimingStatisticsPanel(scoreWithReplayData);

                yield return new PerformanceBreakdownChartV2();
            }

            IEnumerable<Drawable> rightColumn()
            {
                if (score is not IScoreWithReplayData scoreWithReplayData || scoreWithReplayData.HitEvents.Count == 0)
                {
                    yield return new MessagePlaceholder(ResultsScreenStrings.NoReplayDataPlaceholder)
                    {
                        AutoSizeAxes = Axes.None,
                        Height = 300,
                    };

                    yield break;
                }

                yield return new StatisticItemPanel(ResultsScreenStrings.TimingDistributionGraphPanelHeader)
                {
                    Child = new HitEventTimingDistributionGraph(scoreWithReplayData.HitEvents)
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 200,
                    },
                };

                yield return new HealthGraphPanel(scoreWithReplayData);
            }

            return new ExtendedRankingRulesetContent(
                LeftColumn: leftColumn,
                RightColumn: rightColumn);
        }

        /// <seealso cref="ManiaHitWindows"/>
        public override BeatmapDifficulty GetAdjustedDisplayDifficulty(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods)
        {
            BeatmapDifficulty adjustedDifficulty = base.GetAdjustedDisplayDifficulty(beatmapInfo, mods);

            // notably, in mania, hit windows are designed to be independent of track playback rate (see `ManiaHitWindows.SpeedMultiplier`).
            // *however*, to not make matters *too* simple, mania Hard Rock and Easy differ from all other rulesets
            // in that they apply multipliers *to hit window durations directly* rather than to the Overall Difficulty attribute itself.
            // because the duration of hit window durations as a function of OD is not a linear function,
            // this means that multiplying the OD is *not* the same thing as multiplying the hit window duration.
            // in fact, the second operation is *much* harsher and will produce values much farther outside of normal operating range
            // (even negative in the case of Easy).
            // stable handles this wrong on song select and just assumes that it can handle mania EZ / HR the same way as all other rulesets.

            double perfectHitWindow = IBeatmapDifficultyInfo.DifficultyRange(adjustedDifficulty.OverallDifficulty, ManiaHitWindows.PERFECT_WINDOW_RANGE);

            if (mods.Any(m => m is ManiaModHardRock))
                perfectHitWindow /= ManiaModHardRock.HIT_WINDOW_DIFFICULTY_MULTIPLIER;
            else if (mods.Any(m => m is ManiaModEasy))
                perfectHitWindow /= ManiaModEasy.HIT_WINDOW_DIFFICULTY_MULTIPLIER;

            adjustedDifficulty.OverallDifficulty = (float)IBeatmapDifficultyInfo.InverseDifficultyRange(perfectHitWindow, ManiaHitWindows.PERFECT_WINDOW_RANGE);
            adjustedDifficulty.CircleSize = ManiaBeatmapConverter.GetColumnCount(LegacyBeatmapConversionDifficultyInfo.FromBeatmapInfo(beatmapInfo), mods);

            return adjustedDifficulty;
        }

        public override IEnumerable<RulesetBeatmapAttribute> GetBeatmapAttributesForDisplay(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods)
        {
            // a special touch-up of key count is required to the original difficulty, since key conversion mods are not `IApplicableToDifficulty`
            var originalDifficulty = new BeatmapDifficulty(beatmapInfo.Difficulty)
            {
                CircleSize = ManiaBeatmapConverter.GetColumnCount(LegacyBeatmapConversionDifficultyInfo.FromBeatmapInfo(beatmapInfo), [])
            };
            var adjustedDifficulty = GetAdjustedDisplayDifficulty(beatmapInfo, mods);
            var colours = new OsuColour();

            yield return new RulesetBeatmapAttribute(SongSelectStrings.KeyCount, @"KC", originalDifficulty.CircleSize, adjustedDifficulty.CircleSize, 18)
            {
                Description = ManiaRulesetStrings.KeyCountDescription
            };

            var hitWindows = new ManiaHitWindows();
            hitWindows.SetDifficulty(adjustedDifficulty.OverallDifficulty);
            hitWindows.IsConvert = !beatmapInfo.Ruleset.Equals(RulesetInfo);
            hitWindows.ClassicModActive = mods.Any(m => m is ManiaModClassic);
            yield return new RulesetBeatmapAttribute(SongSelectStrings.Accuracy, @"OD", originalDifficulty.OverallDifficulty, adjustedDifficulty.OverallDifficulty, 10)
            {
                Description = ManiaRulesetStrings.AccuracyDescription,
                AdditionalMetrics = hitWindows.GetAllAvailableWindows()
                                              .Reverse()
                                              .Select(window => new RulesetBeatmapAttribute.AdditionalMetric(
                                                  SongSelectStrings.HitResultWindow(window.result.GetDescription().ToUpperInvariant()),
                                                  LocalisableString.Interpolate($@"±{hitWindows.WindowFor(window.result):0.##} ms"),
                                                  colours.ForHitResult(window.result)
                                              )).ToArray()
            };

            yield return new RulesetBeatmapAttribute(SongSelectStrings.HPDrain, @"HP", originalDifficulty.DrainRate, adjustedDifficulty.DrainRate, 10)
            {
                Description = SongSelectStrings.HPDrainDescription
            };
        }

        public override IEnumerable<RulesetBeatmapAttribute> GetBeatmapAttributesForRankedPlayCard(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods)
        {
            var attributes = GetBeatmapAttributesForDisplay(beatmapInfo, mods).ToList();

            // Key count attribute isn't relevant to ranked play (it's decided by the pool).
            attributes.RemoveAll(a => a.Acronym == "KC");

            float holdNoteRatio = beatmapInfo.TotalObjectCount == 0 ? 0 : (float)beatmapInfo.EndTimeObjectCount / beatmapInfo.TotalObjectCount;
            attributes.Insert(0, new RulesetBeatmapAttribute(BeatmapStatisticStrings.HoldNotes, @"HN", holdNoteRatio, holdNoteRatio, 1)
            {
                ValueFormat = "P0"
            });

            return attributes;
        }

        public override IRulesetFilterCriteria CreateRulesetFilterCriteria()
        {
            return new ManiaFilterCriteria();
        }

        public override IReadOnlyList<GroupMode> GetAvailableSongSelectGroupModes()
        {
            // Surface the BMS difficulty-table grouping for mania. It shows ONLY BMS converts (native mania charts are
            // excluded by BmsConvertedDifficultyTableGrouping returning no group definitions for them); an empty result
            // is explained by NoResultsPlaceholder. Placed right after "No grouping" for prominence.
            var modes = base.GetAvailableSongSelectGroupModes().ToList();
            modes.Insert(Math.Min(1, modes.Count), GroupMode.DifficultyTable);
            modes.Add(GroupMode.Keys);
            return modes;
        }

        public override bool IsSongSelectGroupingHierarchical(GroupMode mode)
            => mode == GroupMode.DifficultyTable || base.IsSongSelectGroupingHierarchical(mode);

        public override bool ShouldResetSongSelectGroupToRoot(GroupMode mode)
            => mode == GroupMode.DifficultyTable || base.ShouldResetSongSelectGroupToRoot(mode);

        public override IEnumerable<GroupDefinition> GetSongSelectGroupDefinitions(GroupMode mode, IBeatmapInfo beatmapInfo)
            => mode == GroupMode.DifficultyTable
                ? BmsConvertedDifficultyTableGrouping.GetGroupDefinitions(beatmapInfo)
                : base.GetSongSelectGroupDefinitions(mode, beatmapInfo);

        public override IEnumerable<Drawable> CreateEditorSetupSections() =>
        [
            new MetadataSection(),
            new ManiaDifficultySection(),
            new ResourcesSection(),
            new DesignSection(),
        ];

        public int GetKeyCount(IBeatmapInfo beatmapInfo, IReadOnlyList<Mod>? mods = null)
            => ManiaBeatmapConverter.GetColumnCount(LegacyBeatmapConversionDifficultyInfo.FromBeatmapInfo(beatmapInfo), mods);

        public override int GetVariantForBeatmap(IBeatmapInfo beatmapInfo, IReadOnlyList<Mod>? mods = null)
            => GetKeyCount(beatmapInfo, mods);

        public override int? GetGameplaySkinKeyCount(IBeatmap playableBeatmap)
            => playableBeatmap is ManiaBeatmap mania ? mania.TotalColumns : null;

        public override int? GetGameplaySkinKeyCount(IBeatmapInfo beatmapInfo, IReadOnlyList<Mod> mods)
            => GetKeyCount(beatmapInfo, mods);
    }

    public enum PlayfieldType
    {
        /// <summary>
        /// Columns are grouped into a single stage.
        /// Number of columns in this stage lies at (item - Single).
        /// </summary>
        Single = 0,

        /// <summary>
        /// Columns are grouped into two stages.
        /// Overall number of columns lies at (item - Dual), further computation is required for
        /// number of columns in each individual stage.
        /// </summary>
        Dual = 1000,
    }
}
