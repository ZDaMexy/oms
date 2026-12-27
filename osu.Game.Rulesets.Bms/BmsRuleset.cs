// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using oms.Input;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Bindings;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.IR;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Configuration;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Rulesets.Bms.Input;
using osu.Game.Rulesets.Bms.Mods;
using osu.Game.Rulesets.Bms.Objects;
using osu.Game.Rulesets.Bms.Replays;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Rulesets.Bms.Skinning;
using osu.Game.Rulesets.Bms.SongSelect;
using osu.Game.Rulesets.Bms.UI;
using osu.Game.Rulesets.Configuration;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Filter;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Replays.Types;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Rulesets.Bms
{
    public class BmsRuleset : Ruleset, IGameplaySkinLayoutPreparer, IBmsDifficultyTableImporter
    {
        private static readonly OmsBindingStore default_binding_store = new OmsBindingStore();

        public const string SHORT_NAME = "bms";

        public override string Description => "BMS";

        public override string ShortName => SHORT_NAME;

        public override string PlayingVerb => "Playing BMS";

        async Task IBmsDifficultyTableImporter.ImportDifficultyTableAsync(Storage storage, RealmAccess realm, string path)
        {
            var manager = await BmsDifficultyTableManager.GetSharedAsync(storage, realm).ConfigureAwait(false);
            await manager.ImportFromPath(path).ConfigureAwait(false);
        }

        // BMS gameplay audio is entirely keysound-driven (see BmsBeatmapConverter): every note/BGM event carries its own
        // sample, and the converter never references the beatmap track. The imported AudioFile is only a song-select
        // preview (a #PREVIEW file or a large unreferenced audio file detected by BmsFolderImporter), so it must NOT be
        // played during gameplay — otherwise it is heard at the start of the chart over the keysounds. Same for charts
        // converted to mania, which keep this bms ruleset on their BeatmapInfo.
        public override bool PlayBeatmapTrackDuringGameplay => false;

        public override DrawableRuleset CreateDrawableRulesetWith(IBeatmap beatmap, IReadOnlyList<Mod>? mods = null) =>
            new DrawableBmsRuleset(this, beatmap, mods);

        public GameplaySkinLayoutPreparationResult PrepareGameplaySkinLayout(
            IBeatmap beatmap,
            IReadOnlyDependencyContainer dependencies,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(dependencies);
            cancellationToken.ThrowIfCancellationRequested();

            var bmsBeatmap = beatmap as BmsBeatmap
                             ?? throw new ArgumentException("BMS gameplay layout requires parser-owned BmsBeatmapInfo authority.", nameof(beatmap));
            GameplaySkinLayoutRevisionOwner owner = dependencies.Get<GameplaySkinLayoutRevisionOwner>()
                                                          ?? throw new InvalidOperationException("BMS gameplay layout preparation requires the exact root revision owner.");

            if (owner.PackageRevision.SourceKind == GameplaySkinPackageSourceKind.Compatibility)
                throw new InvalidOperationException("A managed BMS gameplay root requires an exact package revision.");

            ISkinSource skinSource = dependencies.Get<ISkinSource>()
                                         ?? throw new InvalidOperationException("BMS gameplay layout preparation requires the exact package skin source.");

            if (owner.CurrentPublication != null)
                throw new InvalidOperationException("A BMS gameplay root may publish exactly one immutable layout.");

            if (!BmsGameplayLayoutProvider.TryPrepareExact(
                    owner,
                    bmsBeatmap,
                    BmsPlayfieldStyle.Center,
                    skinSource,
                    dependencies.Get<GameHost>(),
                    dependencies.Get<ISafeArea>(),
                    cancellationToken,
                    out _,
                    dependencies.Get<SkinOptionPreferences>()))
            {
                return GameplaySkinLayoutPreparationResult.Retry;
            }

            return GameplaySkinLayoutPreparationResult.Prepared;
        }

        public override IBeatmapConverter CreateBeatmapConverter(IBeatmap beatmap) => new BmsBeatmapConverter(beatmap, this);

        public override ScoreProcessor CreateScoreProcessor() => new BmsScoreProcessor();

        public override HealthProcessor CreateHealthProcessor(double drainStartTime) => new BmsGaugeProcessor(drainStartTime);

        public override ISkin? CreateSkinTransformer(ISkin skin, IBeatmap beatmap)
        {
            ISkin transformer = new BmsSkinTransformer(skin);

            return skin is OmsSkin ? new OmsSkinTransformer(transformer) : transformer;
        }

        public override DifficultyCalculator CreateDifficultyCalculator(IWorkingBeatmap beatmap) => new BmsDifficultyCalculator(RulesetInfo, beatmap);

        public override IRulesetConfigManager CreateConfig(SettingsStore? settings) => new BmsRulesetConfigManager(settings, RulesetInfo);

        public override IRulesetModStatePersistence? CreateModStatePersistence(IRulesetConfigManager? configManager)
            => configManager is BmsRulesetConfigManager bmsConfig ? new BmsModStatePersistence(this, bmsConfig) : null;

        public override IConvertibleReplayFrame CreateConvertibleReplayFrame() => new BmsReplayFrame();

        public override RulesetSettingsSubsection CreateSettings() => new BmsSettingsSubsection(this);

        public override IEnumerable<Drawable> CreateKeyBindingSections() =>
            new Drawable[]
            {
                new BmsSupplementalBindingSettingsSection(this),
            };

        public override IEnumerable<int> GameplayVariants => new[] { 6, 8, 9, 16 };

        public override IEnumerable<Mod> GetModsFor(ModType type)
        {
            switch (type)
            {
                case ModType.DifficultyIncrease:
                    return new Mod[]
                    {
                        new BmsModGaugeHard(),
                        new BmsModGaugeExHard(),
                        new BmsModGaugeHazard(),
                    };

                case ModType.DifficultyReduction:
                    return new Mod[]
                    {
                        new BmsModGaugeAssistEasy(),
                        new BmsModGaugeEasy(),
                        new BmsModGaugeAutoShift(),
                        new BmsModAutoScratch(),
                        new BmsModAutoNote(),
                        new BmsModAutoplay(),
                    };

                case ModType.Conversion:
                    return new Mod[]
                    {
                        new BmsModMirror(),
                        new BmsModRandom(),
                        new BmsModChargeNote(),
                        new BmsModHellChargeNote(),
                        new BmsModGaugeRulesBeatoraja(),
                        new BmsModGaugeRulesLr2(),
                        new BmsModGaugeRulesIidx(),
                        new BmsModJudgeBeatoraja(),
                        new BmsModJudgeLr2(),
                        new BmsModJudgeIidx(),
                        new BmsModJudgeRank(),
                    };

                case ModType.System:
                    // Retain saved-score/replay decoding without offering reading settings as selectable Mods.
                    return new Mod[]
                    {
                        new BmsModSudden(),
                        new BmsModHidden(),
                        new BmsModLift(),
                    };

                default:
                    return Array.Empty<Mod>();
            }
        }

        public override IEnumerable<KeyBinding> GetDefaultKeyBindings(int variant = 0)
        {
            // The editor has its own binding namespace and is not a 7K gameplay variant.
            if (variant == EDITOR_VARIANT)
                yield break;

            variant = OmsBmsActionMap.NormalizeVariant(variant);

            foreach (var binding in default_binding_store.GetDefaultBindings(variant))
            {
                if (!OmsBmsActionMap.TryMapToBmsAction(variant, binding.Action, out var action))
                    continue;

                foreach (var keyCombination in binding.KeyboardCombinations)
                    yield return new KeyBinding(keyCombination.Keys.ToArray(), action);

                foreach (var trigger in binding.XInputButtonTriggers)
                {
                    if (OmsBindingStore.TryGetJoystickButtonInputKey(trigger.ButtonIndex, out var inputKey))
                        yield return new KeyBinding(inputKey, action);
                }
            }
        }

        public override LocalisableString GetVariantName(int variant)
            => variant switch
            {
                6 => "5K",
                8 => "7K",
                9 => "9K",
                16 => "14K",
                _ => base.GetVariantName(variant),
            };

        public override IEnumerable<RulesetBeatmapAttribute> GetBeatmapAttributesForDisplay(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods)
        {
            if (TryGetKeyCount(beatmapInfo, out int keyCount))
            {
                yield return new RulesetBeatmapAttribute(SongSelectStrings.KeyCount, @"KC", keyCount, keyCount, 18)
                {
                    Description = "Affects the number of key columns on the playfield."
                };
            }

            var chartJudgeRank = BmsJudgeRankExtensions.GetBeatmapJudgeRank(beatmapInfo);
            var judgeMode = BmsJudgeModeExtensions.GetJudgeMode(mods);
            var judgeRankOverride = judgeMode.SupportsJudgeDifficulty() ? BmsJudgeRankExtensions.GetJudgeRankOverride(mods) : null;
            var appliedJudgeRank = judgeRankOverride ?? chartJudgeRank;
            double appliedOverallDifficulty = judgeMode.SupportsJudgeDifficulty() ? appliedJudgeRank.ToOverallDifficulty() : 0;
            var colours = new Graphics.OsuColour();

            yield return new RulesetBeatmapAttribute(SongSelectStrings.Accuracy, @"RANK", 4 - chartJudgeRank.ToHeaderValue(), 4 - appliedJudgeRank.ToHeaderValue(), 4)
            {
                DisplayValue = judgeMode.SupportsJudgeDifficulty() ? appliedJudgeRank.GetDisplayName() : "FIXED",
                Description = getJudgeAttributeDescription(judgeMode, judgeRankOverride.HasValue),
                AdditionalMetrics = createJudgeAttributeMetrics(judgeMode, chartJudgeRank, appliedJudgeRank, judgeRankOverride, appliedOverallDifficulty, colours).ToArray(),
            };
        }

        public override SongSelectPanelAccent? GetSongSelectPanelAccent(ScoreInfo score)
        {
            var scoreData = score.GetRulesetData<BmsScoreInfoData>();

            if (scoreData?.HasResultStatistics != true)
                return null;

            return BmsSongSelectLampPalette.GetAccent(scoreData.ClearLamp!.Value);
        }

        public override bool? GetResultsClearState(ScoreInfo score)
        {
            if (!BmsClearLampProcessor.TryGetStoredResult(score, out BmsClearLamp lamp, out _))
                return null;

            return getClearState(lamp);
        }

        private static bool? getClearState(BmsClearLamp lamp)
            => lamp switch
            {
                BmsClearLamp.Failed => false,
                BmsClearLamp.AssistEasyClear or BmsClearLamp.EasyClear or BmsClearLamp.NormalClear
                    or BmsClearLamp.HardClear or BmsClearLamp.ExHardClear or BmsClearLamp.HazardClear
                    or BmsClearLamp.FullCombo or BmsClearLamp.Perfect => true,
                _ => null,
            };

        public override bool CanCompareGameplayScore(ScoreInfo score)
            => score.GetRulesetData<BmsScoreInfoData>() is { Version: BmsScoreInfoData.TOTAL_RULES_VERSION, HasResultStatistics: true };

        public override IReadOnlyList<APIMod> GetGameplayComparisonMods(IReadOnlyList<APIMod> mods) => BmsPersonalBestModComparison.Normalize(mods);

        public override (string Label, int? Level) GetResultsDifficulty(IBeatmapInfo beatmap)
        {
            // Keep old imports, non-integer levels and custom names intact. Splitting
            // on a space would turn an unrelated numeric suffix into a chart level.
            if (beatmap.Metadata.GetChartMetadata() is { } chart && chart.GetInternalLevelDisplay() == beatmap.DifficultyName
                && BmsChartMetadata.GetDifficultyLabel(chart.HeaderDifficulty) is { Length: > 0 } label
                && int.TryParse(chart.PlayLevel, NumberStyles.None, CultureInfo.InvariantCulture, out int level)
                && level is >= 1 and <= 99 && chart.PlayLevel == level.ToString(CultureInfo.InvariantCulture))
                return (label, level);

            return base.GetResultsDifficulty(beatmap);
        }

        public override ResultsDisplayValues GetResultsDisplayValues(ScoreInfo score)
        {
            var dj = BmsDjLevelDisplayInfo.FromScore(score);
            string? grade = dj.MaxExScore > 0 ? dj.Level.ToString() : null;
            long? notes = score.MaximumStatistics.GetValueOrDefault(HitResult.Perfect) is > 0 and var count ? count : null;
            bool separated = BmsScoreProcessor.UsesSeparatedEmptyPoorStatistics(score);
            long missed = score.Statistics.GetValueOrDefault(HitResult.Miss);
            int bad = score.Statistics.GetValueOrDefault(HitResult.Meh);
            long poor = missed + BmsScoreProcessor.GetEmptyPoorCount(score);
            long? missCount = score.Passed && score.Statistics.Count > 0 ? poor + bad : null;
            var values = new ResultsDisplayValues(grade, null, Notes: notes, Poor: score.Statistics.Count == 0 ? null : poor, MissCount: missCount,
                DoublePlay: score.BeatmapInfo != null && GetGameplaySkinKeyCount(score.BeatmapInfo, score.Mods) == 14,
                ComboBreaksAvailable: separated, MaximumScore: dj.MaxExScore, GradeOrder: grade != null ? (int)dj.Level : null)
            {
                // Empty POOR has no note. HitResult.ComboBreak only counts interruptions of a positive combo.
                ComboBreakNotes = separated && score.Statistics.Count > 0 ? missed + bad : null,
                AutoScratch = score.Mods.Any(mod => mod is BmsModAutoScratch),
            };
            if (!BmsClearLampProcessor.TryGetStoredResult(score, out BmsClearLamp lamp, out double gauge) || getClearState(lamp) is not bool cleared)
                return values;

            int played = 0;
            int? lastMeasure = null;
            if (!score.Passed && lamp == BmsClearLamp.Failed)
            {
                foreach (var hit in score.HitEvents)
                {
                    if (hit.HitObject?.Judgement.MaxResult != HitResult.Perfect || !hit.Result.IsBasic())
                        continue;

                    played++;
                    lastMeasure = (hit.HitObject as BmsHitObject)?.SourceMeasure;
                }
            }

            bool earlyFailure = played > 0 && played < notes;
            long comboHits = (long)score.Statistics.GetValueOrDefault(HitResult.Perfect)
                             + score.Statistics.GetValueOrDefault(HitResult.Great)
                             + score.Statistics.GetValueOrDefault(HitResult.Good);
            return values with
            {
                ClearType = BmsClearLampProcessor.GetDisplayName(lamp),
                LampOrder = (int)lamp,
                FinalGauge = gauge,
                GaugeThreshold = BmsGaugeProcessor.GetStoredClearThreshold(score),
                GaugeType = score.GetRulesetData<BmsScoreInfoData>() is { UsesGaugeAutoShift: false } data
                    ? BmsGaugeTypeExtensions.GetDisplayName(data.GaugeType)
                    : null,
                // GOOD keeps the gameplay combo but disqualifies the stored BMS full-combo lamp.
                // The animation may follow an unbroken run without changing either lamp.
                FullCombo = lamp is BmsClearLamp.FullCombo or BmsClearLamp.Perfect
                            || (cleared && !values.AutoScratch && missCount == 0 && notes == score.MaxCombo && notes == comboHits
                                && score.Statistics.GetValueOrDefault(HitResult.ComboBreak) == 0),
                DeadNote = earlyFailure ? played : null,
                DeadMeasure = earlyFailure ? lastMeasure : null,
            };
        }

        public override Drawable? CreateBeatmapDetailsComponent(IBindable<WorkingBeatmap> beatmap) => new BmsNoteDistributionGraph(beatmap);

        public override IRulesetFilterCriteria CreateRulesetFilterCriteria() => new BmsFilterCriteria();

        public override void OnSongSelectSetup(BeatmapManager beatmapManager, RealmAccess realmAccess, Storage storage, INotificationOverlay notifications, Action? onCacheUpdated = null)
        {
            BmsChartFilterStatsBackfill.Initialise(beatmapManager, realmAccess, storage, notifications, onCacheUpdated);

            // Bring already-imported charts in line with the current preview-audio policy (preview only from #PREVIEW,
            // played from the start; everything else no preview). One-time (completion-marker gated), background, with a
            // progress notification.
            BmsPreviewAudioBackfill.Initialise(realmAccess, storage, notifications);
        }

        public override IReadOnlyList<SortMode> GetAvailableSongSelectSortModes() =>
        [
            SortMode.Title,
            SortMode.Artist,
            SortMode.BPM,
            SortMode.Length,
            SortMode.Difficulty,
            SortMode.ClearLamp,
            SortMode.Accuracy,
            SortMode.Misses,
        ];

        public override IReadOnlyList<GroupMode> GetAvailableSongSelectGroupModes() =>
        [
            GroupMode.DifficultyTable,
            GroupMode.ExternalLibrary,
            GroupMode.InternalLibrary,
            GroupMode.Artist,
            GroupMode.Author,
            GroupMode.BPM,
            GroupMode.Difficulty,
            GroupMode.LastPlayed,
            GroupMode.Length,
            GroupMode.RankAchieved,
            GroupMode.Title,
        ];

        public override bool IsSongSelectGroupingHierarchical(GroupMode mode)
            => mode is GroupMode.DifficultyTable or GroupMode.ExternalLibrary or GroupMode.InternalLibrary;

        public override bool ShouldResetSongSelectGroupToRoot(GroupMode mode)
            => GetAvailableSongSelectGroupModes().Contains(mode);

        public override int CompareSongSelectScores(SortMode sort, ScoreInfo? a, ScoreInfo? b)
        {
            if (sort != SortMode.ClearLamp)
                return base.CompareSongSelectScores(sort, a, b);

            return getLampOrder(b).CompareTo(getLampOrder(a));

            static int getLampOrder(ScoreInfo? score)
            {
                var scoreData = score?.GetRulesetData<BmsScoreInfoData>();

                if (scoreData?.HasResultStatistics != true || scoreData.ClearLamp == null)
                    return (int)BmsClearLamp.NoPlay;

                return (int)scoreData.ClearLamp.Value;
            }
        }

        public override IEnumerable<GroupDefinition> GetSongSelectGroupDefinitions(GroupMode mode, IBeatmapInfo beatmapInfo)
        {
            return mode switch
            {
                GroupMode.DifficultyTable => BmsTableGroupMode.GetGroupDefinitions(beatmapInfo),
                GroupMode.ExternalLibrary or GroupMode.InternalLibrary => BmsLibraryGroupMode.GetGroupDefinitions(mode, beatmapInfo),
                _ => base.GetSongSelectGroupDefinitions(mode, beatmapInfo),
            };
        }

        public override void PrepareScoreInfoForResults(ScoreInfo score, IBeatmap playableBeatmap)
        {
            score.SetRulesetData(BmsClearLampProcessor.CreatePersistentData(score, playableBeatmap));
        }

        public override OmsIrSubmissionContext CaptureOmsIrSubmissionContext(IBeatmap playableBeatmap, IBeatmapInfo sourceBeatmapInfo)
        {
            if (playableBeatmap is not BmsBeatmap bmsBeatmap)
                throw new ArgumentException("BMS IR requires the actual playable BMS beatmap.", nameof(playableBeatmap));

            string keymode = bmsBeatmap.BmsInfo.KeymodeResolution.Keymode switch
            {
                BmsKeymode.Key5K => "bms_5k",
                BmsKeymode.Key7K => "bms_7k",
                BmsKeymode.Key9K_Bms => "bms_9k",
                BmsKeymode.Key9K_Pms => "pms_9k",
                BmsKeymode.Key14K => "bms_14k",
                _ => throw new InvalidOperationException("The playable BMS keymode is not supported."),
            };

            return new OmsIrSubmissionContext(SHORT_NAME, keymode, sourceBeatmapInfo, BmsJudgeRankExtensions.FromHeaderValue(bmsBeatmap.BmsInfo.Rank).ToHeaderValue());
        }

        public override string? GetOmsWebsiteKeymode(IBeatmapInfo beatmapInfo)
        {
            if (beatmapInfo.Ruleset.ShortName != SHORT_NAME || !TryGetKeyCount(beatmapInfo, out int keys))
                return null;
            if (keys != 9)
                return $"bms_{keys}k";

            // The persisted column count alone cannot distinguish BMS 9K from PMS.
            string extension = beatmapInfo is BeatmapInfo stored ? System.IO.Path.GetExtension(stored.Path)?.ToLowerInvariant() ?? string.Empty : string.Empty;
            return extension switch
            {
                ".pms" => "pms_9k",
                ".bms" or ".bme" or ".bml" => "bms_9k",
                _ => null,
            };
        }

        public override Drawable CreateResultsAccuracyDisplay(ScoreInfo score, bool withFlair = false) => new BmsResultsAccuracyDisplay(score, withFlair);

        public override Drawable CreateResultsRankBadge(ScoreInfo score) => new BmsDrawableDjLevel(BmsDjLevelDisplayInfo.FromScore(score).Level);

        public override LocalisableString? GetResultsScoreLabel(ScoreInfo score) => "EX-SCORE";

        public override string GetScoreDisplayBucket(ScoreInfo score)
            => getScoreDisplayBucket(BmsJudgeModeExtensions.GetJudgeMode(score), BmsScoreProcessor.GetLongNoteMode(score), BmsJudgeRankExtensions.GetJudgeRankOverride(score));

        public override string GetScoreDisplayBucket(IReadOnlyList<Mod>? mods, int? totalScoreVersion = null)
            => getScoreDisplayBucket(BmsJudgeModeExtensions.GetJudgeMode(mods), BmsScoreProcessor.GetLongNoteMode(mods), BmsJudgeRankExtensions.GetJudgeRankOverride(mods));

        public override StatisticItem[] CreateStatisticsForScore(ScoreInfo score, IBeatmap playableBeatmap)
        {
            var summary = createResultsSummaryData(score, playableBeatmap);

            return new[]
            {
                new StatisticItem(string.Empty, () => new SkinnableBmsResultsSummaryPanelDisplay(summary)),
                new StatisticItem(string.Empty, () => new SkinnableBmsGaugeHistoryPanelDisplay(BmsClearLampProcessor.CreateGaugeHistory(score, playableBeatmap)), requiresHitEvents: true)
            };
        }

        public override ExtendedRankingRulesetContent CreateStatisticsForResults(IScoreInfo score, IBeatmap playableBeatmap)
        {
            if (score is not ScoreInfo localScore)
                return base.CreateStatisticsForResults(score, playableBeatmap);

            var summary = createResultsSummaryData(localScore, playableBeatmap);
            return new ExtendedRankingRulesetContent(
                LeftColumn: () => [new SkinnableBmsResultsSummaryPanelDisplay(summary)],
                RightColumn: () => localScore.HitEvents.Count > 0
                    ? [new SkinnableBmsGaugeHistoryPanelDisplay(BmsClearLampProcessor.CreateGaugeHistory(localScore, playableBeatmap))]
                    : []);
        }

        private static BmsResultsSummaryData createResultsSummaryData(ScoreInfo score, IBeatmap playableBeatmap)
        {
            long exScore = BmsScoreProcessor.CalculateExScore(score.Statistics);
            long maxExScore = BmsScoreProcessor.CalculateMaxExScore(score.MaximumStatistics);
            BmsClearLampData? clearLamp = null;

            if (BmsClearLampProcessor.TryCalculate(score, playableBeatmap, out BmsClearLamp clearLampValue, out double finalGauge))
            {
                clearLamp = new BmsClearLampData(clearLampValue, BmsClearLampProcessor.GetDisplayName(clearLampValue), finalGauge);
            }

            return new BmsResultsSummaryData(
                BmsGaugeProcessor.GetGaugeType(score),
                BmsGaugeProcessor.GetGaugeDisplayName(score),
                BmsGaugeProcessor.GetGaugeRulesFamily(score),
                BmsJudgeModeExtensions.GetJudgeMode(score),
                BmsScoreProcessor.GetLongNoteMode(score),
                exScore,
                maxExScore,
                BmsScoreProcessor.GetEmptyPoorCount(score),
                BmsScoreProcessor.GetComboBreakCount(score),
                score.Accuracy,
                BmsDjLevelCalculator.Calculate(exScore, maxExScore),
                clearLamp);
        }

        public override IEnumerable<(HitResult result, LocalisableString displayName)> GetHitResultsForDisplay()
        {
            foreach (var result in new[]
                     {
                         HitResult.Perfect,
                         HitResult.Great,
                         HitResult.Good,
                         HitResult.Meh,
                         HitResult.Miss,
                         HitResult.Ok,
                         HitResult.ComboBreak,
                     })
            {
                yield return (result, GetDisplayNameForHitResult(result));
            }
        }

        public override int GetDisplayCountForHitResult(ScoreInfo score, HitResult result)
        {
            if (!BmsScoreProcessor.UsesSeparatedEmptyPoorStatistics(score))
            {
                return result switch
                {
                    HitResult.Ok => score.Statistics.GetValueOrDefault(HitResult.ComboBreak),
                    HitResult.ComboBreak => 0,
                    _ => base.GetDisplayCountForHitResult(score, result),
                };
            }

            return base.GetDisplayCountForHitResult(score, result);
        }

        public override LocalisableString GetDisplayNameForHitResult(HitResult result)
            => BmsHitResultDisplayNames.GetDisplayName(result);

        public override Drawable CreateIcon() => new SpriteIcon { Icon = FontAwesome.Solid.Music };

        public override string RulesetAPIVersionSupported => CURRENT_RULESET_API_VERSION;

        public static bool TryGetKeyCount(IBeatmapInfo beatmapInfo, out int keyCount)
        {
            int storedKeyCount = (int)Math.Round(beatmapInfo.Difficulty.CircleSize);

            if (storedKeyCount is 5 or 7 or 9 or 14)
            {
                keyCount = storedKeyCount;
                return true;
            }

            keyCount = 0;
            return false;
        }

        public static int GetKeyCount(BmsKeymode keymode)
            => keymode switch
            {
                BmsKeymode.Key5K => 5,
                BmsKeymode.Key7K => 7,
                BmsKeymode.Key9K_Bms => 9,
                BmsKeymode.Key9K_Pms => 9,
                BmsKeymode.Key14K => 14,
                _ => throw new ArgumentOutOfRangeException(nameof(keymode), keymode, "Unsupported BMS keymode authority."),
            };

        public override int? GetGameplaySkinKeyCount(IBeatmap playableBeatmap)
            => playableBeatmap is BmsBeatmap bms ? GetKeyCount(bms.BmsInfo.Keymode) : null;

        public override int? GetGameplaySkinKeyCount(IBeatmapInfo beatmapInfo, IReadOnlyList<Mod> mods)
            => TryGetKeyCount(beatmapInfo, out int keys) ? keys : null;

        /// <summary>
        /// Canonical playfield lane count for a keymode, i.e. playable keys PLUS scratch lane(s). This is the authority
        /// for lane-index bounds; <see cref="GetKeyCount"/> (keys only) must NOT be used as a lane-index bound, otherwise
        /// the rightmost key lane is wrongly rejected (scratch occupies lane 0, shifting keys to indices 1..n).
        /// </summary>
        public static int GetLaneCount(BmsKeymode keymode)
            => keymode switch
            {
                BmsKeymode.Key5K => 6,
                BmsKeymode.Key7K => 8,
                BmsKeymode.Key9K_Bms => 9,
                BmsKeymode.Key9K_Pms => 9,
                BmsKeymode.Key14K => 16,
                _ => throw new ArgumentOutOfRangeException(nameof(keymode), keymode, "Unsupported BMS keymode authority."),
            };

        private static string getScoreDisplayBucket(BmsJudgeMode judgeMode, BmsLongNoteMode longNoteMode)
            => getScoreDisplayBucket(judgeMode, longNoteMode, null);

        private static string getScoreDisplayBucket(BmsJudgeMode judgeMode, BmsLongNoteMode longNoteMode, BmsJudgeRank? judgeRankOverride)
        {
            string bucket = $"judge-mode:{judgeMode.GetDisplayName()}|long-note-mode:{longNoteMode}";

            if (judgeMode.SupportsJudgeDifficulty() && judgeRankOverride.HasValue)
                bucket += $"|judge-rank:{judgeRankOverride.Value.GetBucketToken()}";

            return bucket;
        }

        private static string getJudgeAttributeDescription(BmsJudgeMode judgeMode, bool hasJudgeRankOverride)
        {
            string description = judgeMode switch
            {
                BmsJudgeMode.Beatoraja => "Uses the current OMS beatoraja timing preset.",
                BmsJudgeMode.LR2 => "Uses the current OMS LR2 timing preset.",
                BmsJudgeMode.IIDX => "Uses the current OMS fixed IIDX timing preset. Chart #RANK and Judge Difficulty overrides do not apply.",
                _ => "Uses the BMS #RANK preset mapped to osu!mania OD timing windows.",
            };

            if (hasJudgeRankOverride)
                description += " Judge Difficulty mod is overriding the chart's default timing tier.";

            return description;
        }

        private static IEnumerable<RulesetBeatmapAttribute.AdditionalMetric> createJudgeAttributeMetrics(BmsJudgeMode judgeMode, BmsJudgeRank chartJudgeRank, BmsJudgeRank appliedJudgeRank, BmsJudgeRank? judgeRankOverride, double overallDifficulty, Graphics.OsuColour colours)
        {
            yield return new RulesetBeatmapAttribute.AdditionalMetric("Judge system", judgeMode.GetDisplayName());

            if (!judgeMode.SupportsJudgeDifficulty())
            {
                yield return new RulesetBeatmapAttribute.AdditionalMetric("Chart #RANK", $"{chartJudgeRank.ToHeaderValue()} ({chartJudgeRank.GetDisplayName()})");
                yield return new RulesetBeatmapAttribute.AdditionalMetric("Applied difficulty", "FIXED (IIDX)");
            }
            else if (judgeRankOverride.HasValue)
            {
                yield return new RulesetBeatmapAttribute.AdditionalMetric("Chart #RANK", $"{chartJudgeRank.ToHeaderValue()} ({chartJudgeRank.GetDisplayName()})");
                yield return new RulesetBeatmapAttribute.AdditionalMetric("Applied difficulty", appliedJudgeRank.GetDisplayName());
            }
            else
            {
                yield return new RulesetBeatmapAttribute.AdditionalMetric("Judge difficulty", $"{appliedJudgeRank.GetDisplayName()} (#RANK {chartJudgeRank.ToHeaderValue()})");
            }

            var judgementSystem = judgeMode.CreateJudgementSystem();
            judgementSystem.SetDifficulty(overallDifficulty);

            foreach (var result in new[] { HitResult.Perfect, HitResult.Great, HitResult.Good, HitResult.Meh, HitResult.Miss })
            {
                string label = result == HitResult.Miss
                    ? $"{BmsHitResultDisplayNames.GetDisplayName(result)} miss boundary"
                    : $"{BmsHitResultDisplayNames.GetDisplayName(result)} hit window";

                yield return new RulesetBeatmapAttribute.AdditionalMetric(label, formatJudgeWindow(judgementSystem, result), colours.ForHitResult(result));
            }

            double? excessivePoorEarlyWindow = judgementSystem.GetExcessivePoorEarlyWindow();
            double? excessivePoorLateWindow = judgementSystem.GetExcessivePoorLateWindow();

            if (excessivePoorEarlyWindow.HasValue && excessivePoorLateWindow.HasValue)
            {
                yield return new RulesetBeatmapAttribute.AdditionalMetric(
                    $"{BmsHitResultDisplayNames.GetDisplayName(HitResult.Ok)} window",
                    formatJudgeWindow(excessivePoorEarlyWindow.Value, excessivePoorLateWindow.Value),
                    colours.ForHitResult(HitResult.Ok));
            }
        }

        private static string formatJudgeWindow(BmsJudgementSystem judgementSystem, HitResult result)
        {
            double earlyWindow = judgementSystem.GetEarlyWindow(result);
            double lateWindow = judgementSystem.GetLateWindow(result);

            return formatJudgeWindow(earlyWindow, lateWindow);
        }

        private static string formatJudgeWindow(double earlyWindow, double lateWindow)
        {

            return Math.Abs(earlyWindow - lateWindow) <= 0.001
                ? $@"±{lateWindow:0.##} ms"
                : $@"-{earlyWindow:0.##} / +{lateWindow:0.##} ms";
        }
    }
}
