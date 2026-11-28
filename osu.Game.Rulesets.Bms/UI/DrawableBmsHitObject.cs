// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Game.Audio;
using osu.Game.Rulesets.Bms.Audio;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Rulesets.Bms.Input;
using osu.Game.Rulesets.Bms.Objects;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Rulesets.Bms.Skinning;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Drawables;
using osu.Game.Rulesets.Scoring;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osuTK.Graphics;

namespace osu.Game.Rulesets.Bms.UI
{
    public partial class DrawableBmsHitObject : DrawableHitObject<HitObject>, IKeyBindingHandler<BmsAction>
    {
        // Required only by the framework pool type constraint. Production pools override CreateNewDrawable() and
        // always construct with the exact committed layout/material publication.
        public DrawableBmsHitObject()
            : this(new BmsHitObject { Keymode = BmsKeymode.Key7K })
        {
        }

        // Autoplay disables player input while retaining scored judgements. Presentation must follow the
        // judgement's scoring contract, otherwise replay/autoplay hides both the judgement and its hit effect.
        // Auto Scratch / Auto Note explicitly remove scoring and continue to suppress those results.
        public override bool DisplayResult => HitObject.Judgement is BmsHitObjectJudgement { CountsForScore: true };

        protected override double InitialLifetimeOffset => 2000;

        protected readonly Bindable<BmsAction> Action = new Bindable<BmsAction>();

        public Func<DrawableHitObject, double, bool>? CheckHittable;
        public Action<DrawableBmsHitObject>? OnUserPressedSuccessfully;

        internal bool AcceptsPlayerInput => SupportsPlayerInput(HitObject);

        [Resolved(CanBeNull = true)]
        private BmsKeysoundStore? keysoundStore { get; set; }

        [Resolved(CanBeNull = true)]
        private DrawableBmsRuleset? drawableRuleset { get; set; }

        private readonly Drawable? mainVisual;
        protected BmsGameplayLayoutSnapshot? GameplayLayoutSnapshot { get; }
        protected GameplaySkinResolvedMaterialSet? GameplayMaterialSet { get; }

        internal BmsGameplayLayoutSnapshot? ExactLayoutSnapshot => GameplayLayoutSnapshot;
        internal GameplaySkinResolvedMaterialSet? ExactMaterialSet => GameplayMaterialSet;
        private Container? nestedHitObjectContainer;
        private bool autoAssistVisualsApplied;
        private (bool Visible, bool TintEnabled, Color4 TintColour)? autoScratchVisuals;
        private (bool Visible, bool TintEnabled, Color4 TintColour)? autoNoteVisuals;
        private long? gameplaySkinObjectId;
        protected long? GameplaySkinObjectId => gameplaySkinObjectId;
        private bool inheritsGameplaySkinObjectId;

        public override IEnumerable<HitSampleInfo> GetSamples()
        {
            IEnumerable<HitSampleInfo> samples = base.GetSamples();
            var keysoundSample = getKeysoundSample();

            if (keysoundSample != null)
                samples = samples.Append(keysoundSample);

            return samples;
        }

        public DrawableBmsHitObject(
            HitObject hitObject,
            BmsGameplayLayoutSnapshot? gameplayLayoutSnapshot = null,
            GameplaySkinResolvedMaterialSet? gameplayMaterialSet = null)
            : base(hitObject)
        {
            if (gameplayMaterialSet != null
                && (gameplayLayoutSnapshot == null || !ReferenceEquals(gameplayMaterialSet.Snapshot, gameplayLayoutSnapshot.Neutral)))
            {
                throw new ArgumentException(
                    "A BMS hit object material set must retain its exact gameplay layout.",
                    nameof(gameplayMaterialSet));
            }

            GameplayLayoutSnapshot = gameplayLayoutSnapshot;
            GameplayMaterialSet = gameplayMaterialSet;
            HandleUserInput = SupportsPlayerInput(hitObject);

            if (hitObject is BmsHitObject bmsHitObject)
                Action.Value = gameplayLayoutSnapshot?.GetLaneByLogicalIndex(bmsHitObject.LaneIndex).Action
                               ?? BmsActionExtensions.GetLaneAction(bmsHitObject.LaneIndex, bmsHitObject.IsScratch);

            if (hitObject is BmsBgmEvent)
            {
                Alpha = 0;
                return;
            }

            Anchor = Anchor.BottomLeft;
            Origin = Anchor.BottomLeft;
            RelativeSizeAxes = Axes.X;
            Width = 1;
            // Note bar thickness (regular notes + long-note head/tail caps). 22.5 = 18 + 25%.
            // The long-note parent's 28 is a non-duration fallback only — the scrolling container overrides it
            // to the hold length, so it is not a visible note thickness and is left unchanged.
            Height = hitObject is BmsHoldNote ? 28 : 22.5f;

            AddInternal(mainVisual = createMainVisual(hitObject, gameplayLayoutSnapshot, gameplayMaterialSet));

            AddInternal(nestedHitObjectContainer = new Container
            {
                RelativeSizeAxes = Axes.Both,
            });
        }

        [BackgroundDependencyLoader(true)]
        private void load(IBindable<BmsAction>? action)
        {
            if (action is Bindable<BmsAction> bindable)
                Action.BindTo(bindable);
        }

        protected override void OnApply()
        {
            // DrawablePool reuses the same visual for unrelated hit objects. Nested long-note children inherit
            // their parent's stable event identity, so clear that transient binding before the framework applies
            // the next object; otherwise a child retired from one hold can publish the next note under the old
            // parent's object ID and violate the runtime's exact lane/group contract.
            gameplaySkinObjectId = null;
            inheritsGameplaySkinObjectId = false;

            base.OnApply();
            HandleUserInput = SupportsPlayerInput(HitObject);

            if (mainVisual is BmsAsyncNoteDrawable sceneConsumer)
            {
                if (!inheritsGameplaySkinObjectId && drawableRuleset != null)
                {
                    if (ParentHitObject is DrawableBmsHoldNote parentHold)
                        drawableRuleset.RegisterGameplaySkinNestedObjectIdentity(HitObject, parentHold.HitObject);

                    gameplaySkinObjectId = drawableRuleset.GetGameplaySkinObjectId(HitObject);
                }

                sceneConsumer.SetPooledUsageActive(true, gameplaySkinObjectId);
            }

            if (gameplaySkinObjectId.HasValue && nestedHitObjectContainer != null)
            {
                foreach (DrawableBmsHitObject child in nestedHitObjectContainer.Children.OfType<DrawableBmsHitObject>())
                    child.SetGameplaySkinObjectIdentity(gameplaySkinObjectId.Value);
            }

            applyAutoAssistVisualState();
        }

        protected override void OnFree()
        {
            if (mainVisual is BmsAsyncNoteDrawable sceneConsumer)
                sceneConsumer.SetPooledUsageActive(false);

            base.OnFree();
        }

        protected override void LoadSamples()
        {
            var samples = (keysoundStore == null ? GetSamples() : base.GetSamples()).Cast<ISampleInfo>().ToArray();

            if (samples.Length == 0)
                return;

            Samples.Samples = samples;
        }

        protected override void Update()
        {
            base.Update();

            if (autoScratchVisuals.HasValue || autoNoteVisuals.HasValue)
                applyAutoAssistVisualState();
        }

        public override void PlaySamples()
        {
            if (keysoundStore?.AutomaticPlayback == true)
                return;

            playKeysoundThroughStore();
            base.PlaySamples();
        }

        /// <summary>
        /// Plays this object's keysound on key-down for a player press that is judged but does not reach the
        /// <see cref="ArmedState.Hit"/> state (i.e. a POOR/miss press). The base state machine only fires
        /// <see cref="PlaySamples"/> on a hit, so without this a pressed POOR would be silent — diverging from
        /// IIDX/LR2/beatoraja, where every key press sounds the targeted note's keysound regardless of judgement.
        /// Clean hits keep sounding through <see cref="PlaySamples"/>, so this is only invoked for non-hit presses.
        /// </summary>
        internal void PlayKeysoundFromPress() => playKeysoundThroughStore();

        private void playKeysoundThroughStore()
        {
            if (keysoundStore == null || keysoundStore.AutomaticPlayback)
                return;

            var keysoundSample = getKeysoundSample();

            if (keysoundSample == null)
                return;

            double balance = CalculateSamplePlaybackBalance(SamplePlaybackPosition);
            int? cutGroup = getKeysoundCutGroup();

            if (cutGroup.HasValue)
                keysoundStore.Play(keysoundSample, balance, cutGroup.Value);
            else
                keysoundStore.Play(keysoundSample, balance);
        }

        // The BMS WAV slot backing getKeysoundSample(), used as the per-WAV cut group so a re-struck slot restarts
        // its own channel without grouping different slots that happen to share a file.
        private int? getKeysoundCutGroup() => HitObject switch
        {
            BmsHitObject bmsHitObject => bmsHitObject.KeysoundId,
            BmsBgmEvent bgmEvent => bgmEvent.KeysoundId,
            _ => null,
        };

        protected override void CheckForResult(bool userTriggered, double timeOffset)
        {
            if (AcceptsPlayerInput)
            {
                if (userTriggered)
                {
                    var result = ResultForPlayerInput(HitObject, timeOffset);

                    if (result != HitResult.None)
                    {
                        ApplyTimingResult(result, hasPlayerTiming: true);

                        if (result.IsHit())
                            OnUserPressedSuccessfully?.Invoke(this);
                    }

                    return;
                }

                if (!CanStillBeHitByPlayer(HitObject, timeOffset))
                    ApplyTimingResult(Result.Judgement.MinResult, isNaturalMiss: true);

                return;
            }

            if (timeOffset < 0)
                return;

            ApplyTimingResult(ShouldAutoApplyMaxResult(HitObject) ? Result.Judgement.MaxResult : Result.Judgement.MinResult);
        }

        protected internal override JudgementResult CreateResult(Judgement judgement)
            => new BmsJudgementTimingResult(HitObject, judgement);

        protected void ApplyTimingResult(HitResult result, bool hasPlayerTiming = false, bool isNaturalMiss = false)
            => ApplyResult(static (judgement, state) =>
            {
                // Reset provenance on every application, including automatic results after a replay rewind.
                var timingResult = (BmsJudgementTimingResult)judgement;
                timingResult.HasPlayerTiming = state.HasPlayerTiming;
                timingResult.IsNaturalMiss = state.IsNaturalMiss;
                judgement.Type = state.Result;
            }, (Result: result, HasPlayerTiming: hasPlayerTiming && HitObject is BmsHitObject { AutoPlay: false },
                IsNaturalMiss: isNaturalMiss && result == HitResult.Miss && HitObject is BmsHitObject { AutoPlay: false, CountsForScore: true }));

        protected override void UpdateHitStateTransforms(ArmedState state)
        {
            base.UpdateHitStateTransforms(state);

            switch (state)
            {
                case ArmedState.Hit:
                case ArmedState.Miss:
                    this.FadeOut(120).Expire();
                    break;
            }
        }

        private static Drawable createMainVisual(
            HitObject hitObject,
            BmsGameplayLayoutSnapshot? gameplayLayoutSnapshot,
            GameplaySkinResolvedMaterialSet? gameplayMaterialSet)
        {
            if (createLookup(hitObject, gameplayLayoutSnapshot, gameplayMaterialSet) is BmsNoteSkinLookup lookup)
            {
                if (lookup.Element is BmsNoteSkinElements.Note
                    or BmsNoteSkinElements.LongNoteHead
                    or BmsNoteSkinElements.LongNoteBody
                    or BmsNoteSkinElements.LongNoteTail)
                {
                    return new BmsAsyncNoteDrawable(lookup)
                    {
                        RelativeSizeAxes = Axes.Both,
                    };
                }

                return new SkinnableDrawable(lookup)
                {
                    RelativeSizeAxes = Axes.Both,
                    CentreComponent = false,
                };
            }

            return new Box
            {
                RelativeSizeAxes = Axes.Both,
            };
        }

        private static BmsNoteSkinLookup? createLookup(
            HitObject hitObject,
            BmsGameplayLayoutSnapshot? gameplayLayoutSnapshot,
            GameplaySkinResolvedMaterialSet? gameplayMaterialSet)
            => hitObject switch
            {
                BmsHoldNote holdNote => createLookup(BmsNoteSkinElements.LongNoteBody, holdNote, gameplayLayoutSnapshot, gameplayMaterialSet),
                BmsHoldNoteHead head => createLookup(BmsNoteSkinElements.LongNoteHead, head, gameplayLayoutSnapshot, gameplayMaterialSet),
                BmsHoldNoteTailEvent tail => createLookup(BmsNoteSkinElements.LongNoteTail, tail, gameplayLayoutSnapshot, gameplayMaterialSet),
                BmsHitObject note => createLookup(BmsNoteSkinElements.Note, note, gameplayLayoutSnapshot, gameplayMaterialSet),
                _ => null,
            };

        private static BmsNoteSkinLookup createLookup(
            BmsNoteSkinElements element,
            BmsHitObject hitObject,
            BmsGameplayLayoutSnapshot? gameplayLayoutSnapshot,
            GameplaySkinResolvedMaterialSet? gameplayMaterialSet)
            => new BmsNoteSkinLookup(
                element,
                hitObject.LaneIndex,
                hitObject.IsScratch,
                gameplayLayoutSnapshot?.Keymode ?? hitObject.Keymode,
                laneId(gameplayLayoutSnapshot, hitObject),
                gameplayLayoutSnapshot,
                gameplayMaterialSet);

        private static GameplaySkinLaneId? laneId(BmsGameplayLayoutSnapshot? gameplayLayoutSnapshot, BmsHitObject hitObject)
            => gameplayLayoutSnapshot?.GetLaneByLogicalIndex(hitObject.LaneIndex).LaneId;

        internal static bool ShouldAutoApplyMaxResult(HitObject hitObject) => hitObject switch
        {
            BmsHoldNoteTailEvent => false,
            BmsHitObject { AutoPlay: true } => true,
            BmsBgmEvent => true,
            _ => false,
        };

        internal static bool SupportsPlayerInput(HitObject hitObject)
            => hitObject is BmsHitObject { AutoPlay: false } && hitObject is not BmsHoldNoteTailEvent;

        internal static HitResult ResultForPlayerInput(HitObject hitObject, double timeOffset)
        {
            if (!SupportsPlayerInput(hitObject) || hitObject.HitWindows == null)
                return HitResult.None;

            if (hitObject.HitWindows is BmsTimingWindows bmsTimingWindows)
                return bmsTimingWindows.Evaluate(timeOffset);

            return hitObject.HitWindows.ResultFor(timeOffset);
        }

        internal static bool CanStillBeHitByPlayer(HitObject hitObject, double timeOffset)
        {
            if (!SupportsPlayerInput(hitObject) || hitObject.HitWindows == null)
                return false;

            if (hitObject.HitWindows is BmsTimingWindows bmsTimingWindows)
                return timeOffset <= bmsTimingWindows.PoorWindow;

            return hitObject.HitWindows.CanBeHit(timeOffset);
        }

        public virtual bool OnPressed(KeyBindingPressEvent<BmsAction> e)
        {
            if (!AcceptsPlayerInput || e.Action != Action.Value)
                return false;

            if (CheckHittable?.Invoke(this, Time.Current) == false)
                return false;

            bool judged = UpdateResult(true);

            // A pressed POOR/miss is judged (and consumes the press, so the lane fallback never fires) but never
            // reaches the Hit state, so PlaySamples does not play the keysound. Sound it here on key-down so the
            // press is not silent; clean hits already play via PlaySamples and must not double up.
            if (judged && !Result.IsHit)
                PlayKeysoundFromPress();

            return judged;
        }

        public virtual void OnReleased(KeyBindingReleaseEvent<BmsAction> e)
        {
        }

        internal virtual void HitForcefully()
        {
            if (!Judged)
                ApplyTimingResult(Result.Judgement.MaxResult);
        }

        internal virtual void MissForcefully()
        {
            if (!Judged)
                ApplyTimingResult(Result.Judgement.MinResult);
        }

        internal void ApplyAutoScratchVisuals(bool visible, bool tintEnabled, Color4 tintColour)
            => applyAutoAssistVisuals(appliesToScratch: true, visible, tintEnabled, tintColour);

        internal void ApplyAutoNoteVisuals(bool visible, bool tintEnabled, Color4 tintColour)
            => applyAutoAssistVisuals(appliesToScratch: false, visible, tintEnabled, tintColour);

        private void applyAutoAssistVisuals(bool appliesToScratch, bool visible, bool tintEnabled, Color4 tintColour)
        {
            // The pooled playfield applies drawable mods once, before it assigns the first real hit object. Store
            // each role's settings even when this drawable still carries its unassisted constructor placeholder.
            if (appliesToScratch)
                autoScratchVisuals = (visible, tintEnabled, tintColour);
            else
                autoNoteVisuals = (visible, tintEnabled, tintColour);

            applyAutoAssistVisualState();
        }

        private void applyAutoAssistVisualState()
        {
            if (mainVisual == null)
                return;

            (bool Visible, bool TintEnabled, Color4 TintColour)? settings = HitObject is BmsHitObject { AutoPlay: true, CountsForScore: false } note
                ? note.IsScratch ? autoScratchVisuals : autoNoteVisuals
                : null;

            if (!settings.HasValue && !autoAssistVisualsApplied)
                return;

            float alpha = settings.HasValue && !settings.Value.Visible ? 0 : 1;
            Color4 colour = settings.HasValue && settings.Value.TintEnabled ? settings.Value.TintColour : Color4.White;
            autoAssistVisualsApplied = settings.HasValue;

            if (mainVisual is SkinnableDrawable skinnableDrawable && skinnableDrawable.IsLoaded)
            {
                skinnableDrawable.Alpha = 1;
                skinnableDrawable.Colour = Color4.White;
                skinnableDrawable.Drawable.Alpha = alpha;
                skinnableDrawable.Drawable.Colour = colour;
                return;
            }

            mainVisual.Alpha = alpha;
            mainVisual.Colour = colour;
        }

        private BmsKeysoundSampleInfo? getKeysoundSample()
        {
            switch (HitObject)
            {
                case BmsHoldNote { HeadKeysoundSample: not null } holdNote:
                    return holdNote.HeadKeysoundSample;

                case BmsHitObject { KeysoundSample: not null } bmsHitObject:
                    return bmsHitObject.KeysoundSample;

                case BmsBgmEvent { KeysoundSample: not null } bgmEvent:
                    return bgmEvent.KeysoundSample;
            }

            return null;
        }

        protected override void AddNestedHitObject(DrawableHitObject hitObject)
        {
            base.AddNestedHitObject(hitObject);
            nestedHitObjectContainer?.Add(hitObject);

            if (gameplaySkinObjectId.HasValue && hitObject is DrawableBmsHitObject bmsChild)
                bmsChild.SetGameplaySkinObjectIdentity(gameplaySkinObjectId.Value);
        }

        internal void SetGameplaySkinObjectIdentity(long objectId)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(objectId);
            inheritsGameplaySkinObjectId = true;
            gameplaySkinObjectId = objectId;

            if (mainVisual is BmsAsyncNoteDrawable sceneConsumer)
                sceneConsumer.SetPooledUsageActive(true, objectId);

            if (nestedHitObjectContainer == null)
                return;

            foreach (DrawableBmsHitObject child in nestedHitObjectContainer.Children.OfType<DrawableBmsHitObject>())
                child.SetGameplaySkinObjectIdentity(objectId);
        }

        protected override void ClearNestedHitObjects()
        {
            base.ClearNestedHitObjects();
            nestedHitObjectContainer?.Clear(false);
        }

        protected override DrawableHitObject CreateNestedHitObject(HitObject hitObject)
        {
            if (hitObject is BmsHoldNoteTailEvent tailEvent)
                return new DrawableBmsHitObject(tailEvent, GameplayLayoutSnapshot, GameplayMaterialSet);

            return base.CreateNestedHitObject(hitObject);
        }
    }
}
