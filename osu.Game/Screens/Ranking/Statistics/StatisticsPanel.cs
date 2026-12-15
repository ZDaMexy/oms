// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Input.Events;
using osu.Framework.Threading;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.Placeholders;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking.Statistics.User;
using osuTK;
using Realms;

namespace osu.Game.Screens.Ranking.Statistics
{
    public partial class StatisticsPanel : VisibilityContainer
    {
        public const float SIDE_PADDING = 20;

        public readonly Bindable<ScoreInfo?> Score = new Bindable<ScoreInfo?>();

        /// <summary>
        /// The score which was achieved by the local user.
        /// If this is set to a non-null score, an <see cref="OverallRanking"/> component will be displayed showing changes to the local user's ranking and statistics
        /// when a statistics update related to this score is received from spectator server.
        /// </summary>
        public ScoreInfo? AchievedScore { get; init; }

        protected override bool StartHidden => true;

        [Resolved]
        private BeatmapManager beatmapManager { get; set; } = null!;

        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        private readonly Container content;
        private readonly LoadingSpinner spinner;

        private bool wasOpened;
        private Sample? popInSample;
        private Sample? popOutSample;
        private CancellationTokenSource? loadCancellation;
        private PendingAsyncDrawableOwnership<Container<Drawable>>? pendingStatisticsLoad;

        internal Func<Container<Drawable>, Container<Drawable>> StatisticsContainerFactory { get; set; }
            = container => container;

        internal Func<ScoreInfo, IBeatmap, IEnumerable<StatisticItem>>? StatisticsItemsFactory { get; set; }

        internal Scheduler? StatisticsLoadCallbackScheduler { get; set; }

        internal Task? PendingStatisticsLoadTask
            => Volatile.Read(ref pendingStatisticsLoad)?.LoadTask;

        public StatisticsPanel(bool compact = false)
        {
            InternalChild = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Padding = compact ? default : new MarginPadding
                {
                    Left = ScorePanel.EXPANDED_WIDTH + SIDE_PADDING * 2,
                    Right = SIDE_PADDING,
                    Top = SIDE_PADDING,
                    Bottom = 50 // Approximate padding to the bottom of the score panel.
                },
                Children = new Drawable[]
                {
                    content = new Container { RelativeSizeAxes = Axes.Both },
                    spinner = new LoadingSpinner()
                }
            };
        }

        [BackgroundDependencyLoader]
        private void load(AudioManager audio)
        {
            Score.BindValueChanged(populateStatistics, true);

            popInSample = audio.Samples.Get(@"Results/statistics-panel-pop-in");
            popOutSample = audio.Samples.Get(@"Results/statistics-panel-pop-out");
        }

        private void populateStatistics(ValueChangedEvent<ScoreInfo?> score)
        {
            cancelPendingStatisticsLoad();

            foreach (var child in content)
                child.FadeOut(150).Expire();

            spinner.Hide();

            var newScore = score.NewValue;

            if (newScore == null)
                return;

            spinner.Show();

            var localCancellationSource = new CancellationTokenSource();
            Volatile.Write(ref loadCancellation, localCancellationSource);
            CancellationToken cancellationToken = localCancellationSource.Token;

            var workingBeatmap = beatmapManager.GetWorkingBeatmap(newScore.BeatmapInfo);

            // Todo: The placement of this is temporary. Eventually we'll both generate the playable beatmap _and_ run through it in a background task to generate the hit events.
            Task.Run(() => workingBeatmap.GetPlayableBeatmap(newScore.Ruleset, newScore.Mods), cancellationToken).ContinueWith(task => Schedule(() =>
            {
                if (cancellationToken.IsCancellationRequested
                    || IsDisposed
                    || Score.Value?.Equals(newScore) != true)
                {
                    return;
                }

                bool hitEventsAvailable = newScore.HitEvents.Count != 0;
                Container<Drawable> container;

                IBeatmap playableBeatmap;
                try
                {
                    playableBeatmap = task.GetAwaiter().GetResult();
                }
                catch (Exception ex) when (WorkingBeatmap.IsFileReadFailure(ex) || ex is OperationCanceledException)
                {
                    cancelPendingStatisticsLoad();
                    spinner.Hide();
                    content.Add(new MessagePlaceholder(PlayerLoaderOmsStrings.StatisticsUnavailable));
                    return;
                }

                var statisticItems = (StatisticsItemsFactory?.Invoke(newScore, playableBeatmap)
                                      ?? CreateStatisticItems(newScore, playableBeatmap)).ToArray();

                if (!hitEventsAvailable && statisticItems.All(c => c.RequiresHitEvents))
                {
                    container = new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Direction = FillDirection.Vertical,
                        Children = new Drawable[]
                        {
                            new MessagePlaceholder("Extended statistics are only available after watching a replay!"),
                            new ReplayDownloadButton(newScore)
                            {
                                Scale = new Vector2(1.5f),
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                            },
                        }
                    };
                }
                else
                {
                    FillFlowContainer flow;
                    container = new OsuScrollContainer(Direction.Vertical)
                    {
                        RelativeSizeAxes = Axes.Both,
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Masking = false,
                        ScrollbarOverlapsContent = false,
                        Alpha = 0,
                        Children = new[]
                        {
                            flow = new FillFlowContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Direction = FillDirection.Vertical,
                            }
                        }
                    };

                    bool anyRequiredHitEvents = false;

                    foreach (var item in statisticItems)
                    {
                        if (!hitEventsAvailable && item.RequiresHitEvents)
                        {
                            anyRequiredHitEvents = true;
                            continue;
                        }

                        flow.Add(new StatisticItemContainer(item)
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                        });
                    }

                    if (anyRequiredHitEvents)
                    {
                        flow.Add(new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Vertical,
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Children = new Drawable[]
                            {
                                new MessagePlaceholder("More statistics available after watching a replay!"),
                                new ReplayDownloadButton(newScore)
                                {
                                    Scale = new Vector2(1.5f),
                                    Anchor = Anchor.Centre,
                                    Origin = Anchor.Centre,
                                },
                            }
                        });
                    }
                }

                container = StatisticsContainerFactory(container);

                if (cancellationToken.IsCancellationRequested
                    || IsDisposed
                    || Score.Value?.Equals(newScore) != true)
                {
                    container.Dispose();
                    return;
                }

                var ownership = new PendingAsyncDrawableOwnership<Container<Drawable>>(container);
                Interlocked.Exchange(ref pendingStatisticsLoad, ownership)?.Cancel();

                try
                {
                    Scheduler callbackScheduler = StatisticsLoadCallbackScheduler ?? Scheduler;
                    Task loadTask = LoadComponentAsync(
                        ownership.Loadable,
                        loaded => finishStatisticsLoad(ownership, loaded, newScore, localCancellationSource),
                        cancellationToken,
                        callbackScheduler);
                    ownership.Attach(loadTask, callbackScheduler);
                }
                catch
                {
                    Interlocked.CompareExchange(ref pendingStatisticsLoad, null, ownership);
                    if (ReferenceEquals(Interlocked.CompareExchange(ref loadCancellation, null, localCancellationSource), localCancellationSource))
                        localCancellationSource.Dispose();

                    ownership.ReclaimUnstarted();
                    throw;
                }
            }), cancellationToken);
        }

        private void finishStatisticsLoad(
            PendingAsyncDrawableOwnership<Container<Drawable>> ownership,
            Drawable loaded,
            ScoreInfo expectedScore,
            CancellationTokenSource cancellation)
        {
            if (IsDisposed
                || Score.Value?.Equals(expectedScore) != true
                || !ReferenceEquals(Volatile.Read(ref pendingStatisticsLoad), ownership)
                || !ownership.TryTransfer(loaded, out Container<Drawable>? transferred))
            {
                Interlocked.CompareExchange(ref pendingStatisticsLoad, null, ownership);
                ownership.Cancel();
                return;
            }

            Interlocked.CompareExchange(ref pendingStatisticsLoad, null, ownership);

            if (ReferenceEquals(Interlocked.CompareExchange(ref loadCancellation, null, cancellation), cancellation))
                cancellation.Dispose();

            spinner.Hide();
            Container<Drawable> owned = transferred!;

            try
            {
                content.Add(owned);
                owned.FadeIn(250, Easing.OutQuint);
            }
            catch
            {
                if (owned.Parent == null)
                    owned.Dispose();

                throw;
            }
            finally
            {
                ownership.CompleteTransfer();
            }
        }

        private PendingAsyncDrawableOwnership<Container<Drawable>>? cancelPendingStatisticsLoad()
        {
            PendingAsyncDrawableOwnership<Container<Drawable>>? ownership =
                Interlocked.Exchange(ref pendingStatisticsLoad, null);
            ownership?.Cancel();
            CancellationTokenSource? cancellation = Interlocked.Exchange(ref loadCancellation, null);

            if (cancellation != null)
            {
                try
                {
                    cancellation.Cancel();
                }
                finally
                {
                    cancellation.Dispose();
                }
            }

            return ownership;
        }

        /// <summary>
        /// Cancels work whose completion callback depends on this panel's scheduler. A containing screen must call
        /// this before suspension, because a suspended scheduler cannot run either the framework callback or its
        /// ownership-reclamation sentinel.
        /// </summary>
        internal void CancelPendingLoad() => cancelPendingStatisticsLoad();

        /// <summary>
        /// Creates the <see cref="StatisticItem"/>s to be displayed in this panel for a given <paramref name="newScore"/>.
        /// </summary>
        /// <param name="newScore">The score to create the rows for.</param>
        /// <param name="playableBeatmap">The beatmap on which the score was set.</param>
        protected virtual IEnumerable<StatisticItem> CreateStatisticItems(ScoreInfo newScore, IBeatmap playableBeatmap)
        {
            foreach (var statistic in newScore.Ruleset.CreateInstance().CreateStatisticsForScore(newScore, playableBeatmap))
                yield return statistic;

            if (AchievedScore != null
                && newScore.UserID > 1
                && newScore.UserID == AchievedScore.UserID
                && newScore.OnlineID > 0
                && newScore.OnlineID == AchievedScore.OnlineID)
            {
                yield return new StatisticItem("Overall Ranking", () => new OverallRanking(newScore)
                {
                    RelativeSizeAxes = Axes.X,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                });
            }

            if (newScore.BeatmapInfo!.OnlineID > 0
                && api.IsLoggedIn)
            {
                string? preventTaggingReason = null;

                // We may want to iterate on the following conditions further in the future

                var localUserScore = AchievedScore ?? realm.Run(r =>
                    r.GetAllLocalScoresForUser(api.LocalUser.Value.Id)
                     .Filter($@"{nameof(ScoreInfo.BeatmapInfo)}.{nameof(BeatmapInfo.ID)} == $0", newScore.BeatmapInfo.ID)
                     .AsEnumerable()
                     .OrderByDescending(score => score.Ruleset.MatchesOnlineID(newScore.BeatmapInfo.Ruleset))
                     .ThenByDescending(score => score.Rank)
                     .FirstOrDefault());

                if (localUserScore == null)
                    preventTaggingReason = "Play the beatmap to contribute to beatmap tags!";
                else if (localUserScore.Ruleset.OnlineID != newScore.BeatmapInfo!.Ruleset.OnlineID)
                    preventTaggingReason = "Play the beatmap in its original ruleset to contribute to beatmap tags!";
                else if (localUserScore.Rank < ScoreRank.C)
                    preventTaggingReason = "Set a better score to contribute to beatmap tags!";
                else if (localUserScore.Mods.Any(m => (m.Type == ModType.Conversion) && !(m is ModClassic)))
                    preventTaggingReason = "Play this beatmap without conversion mods to contribute to beatmap tags!";

                if (preventTaggingReason == null)
                {
                    yield return new StatisticItem("Tag the beatmap!", () => new UserTagControl(newScore.BeatmapInfo)
                    {
                        Writable = true,
                        RelativeSizeAxes = Axes.X,
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                    });
                }
                else
                {
                    yield return new StatisticItem("Tag the beatmap!", () => new FillFlowContainer<CompositeDrawable>
                    {
                        Children = new CompositeDrawable[]
                        {
                            new OsuTextFlowContainer(cp => cp.Font = OsuFont.GetFont(size: StatisticItem.FONT_SIZE, weight: FontWeight.SemiBold))
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                TextAnchor = Anchor.Centre,
                                Text = preventTaggingReason,
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                            },
                            new UserTagControl(newScore.BeatmapInfo)
                            {
                                Writable = false,
                                RelativeSizeAxes = Axes.X,
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                            }
                        },
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(4),
                    });
                }
            }
        }

        protected override bool OnClick(ClickEvent e)
        {
            ToggleVisibility();
            return true;
        }

        protected override void PopIn()
        {
            this.FadeIn(350, Easing.OutQuint);

            popInSample?.Play();
            wasOpened = true;
        }

        protected override void PopOut()
        {
            this.FadeOut(250, Easing.OutQuint);

            if (wasOpened)
            {
                popOutSample?.Play();
                this.HidePopover(); // targeted at the user tag control
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            PendingAsyncDrawableOwnership<Container<Drawable>>? pendingOwnership = cancelPendingStatisticsLoad();

            base.Dispose(isDisposing);
            pendingOwnership?.JoinAfterParentDisposal();
        }
    }
}
