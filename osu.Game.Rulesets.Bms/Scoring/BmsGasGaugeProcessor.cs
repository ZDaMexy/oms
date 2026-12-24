// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Collections.Generic;
using osu.Game.Rulesets.Judgements;

namespace osu.Game.Rulesets.Bms.Scoring
{
    public partial class BmsGasGaugeProcessor : BmsGaugeProcessor
    {
        public override bool IsGaugeAutoShiftActive => true;

        public BmsGaugeType StartingGaugeType { get; }

        public BmsGaugeType FloorGaugeType { get; }

        public IReadOnlyList<BmsGaugeType> ActivatedGaugeTypes => activatedGaugeTypes;

        private readonly List<BmsGaugeType> activatedGaugeTypes = new List<BmsGaugeType>();
        private readonly Dictionary<JudgementResult, GaugeStateSnapshot> snapshots = new Dictionary<JudgementResult, GaugeStateSnapshot>();

        public BmsGasGaugeProcessor(double drainStartTime, BmsGaugeType startingGaugeType, BmsGaugeType floorGaugeType, BmsGaugeRulesFamily gaugeRulesFamily = BmsGaugeRulesFamily.Legacy)
            : base(drainStartTime, startingGaugeType, gaugeRulesFamily)
        {
            StartingGaugeType = startingGaugeType;
            FloorGaugeType = floorGaugeType > startingGaugeType ? startingGaugeType : floorGaugeType;
        }

        protected override void ApplyResultInternal(JudgementResult result)
        {
            snapshots[result] = new GaugeStateSnapshot(GaugeType, activatedGaugeTypes.Count);

            base.ApplyResultInternal(result);

            if (shouldDowngradeAfterResult(result, out BmsGaugeType nextGaugeType))
            {
                base.RevertResultInternal(result);
                activateGauge(nextGaugeType);
                // Revert removed the depleted gauge's sample. Replay seeks still undo this judgement once.
                RecordHealth(result);
            }
        }

        protected override bool CheckDefaultFailCondition(JudgementResult result)
            => base.CheckDefaultFailCondition(result) && !TryGetDowngradeTarget(out _);

        protected override void RevertResultInternal(JudgementResult result)
        {
            base.RevertResultInternal(result);

            if (!snapshots.Remove(result, out GaugeStateSnapshot snapshot))
                return;

            GaugeType = snapshot.GaugeType;

            if (activatedGaugeTypes.Count > snapshot.ActivatedGaugeCount)
                activatedGaugeTypes.RemoveRange(snapshot.ActivatedGaugeCount, activatedGaugeTypes.Count - snapshot.ActivatedGaugeCount);

            updateCurrentGaugeBounds();
        }

        protected override void Reset(bool storeResults)
        {
            snapshots.Clear();
            activatedGaugeTypes.Clear();
            GaugeType = StartingGaugeType;
            activatedGaugeTypes.Add(GaugeType);

            base.Reset(storeResults);

            updateCurrentGaugeBounds();
            Health.Value = StartingGaugeValue;
        }

        private void activateGauge(BmsGaugeType gaugeType)
        {
            GaugeType = gaugeType;
            activatedGaugeTypes.Add(gaugeType);
            updateCurrentGaugeBounds();
            Health.Value = StartingGaugeValue;
        }

        private bool shouldDowngradeAfterResult(JudgementResult result, out BmsGaugeType nextGaugeType)
        {
            nextGaugeType = GaugeType;

            return base.CheckDefaultFailCondition(result) && TryGetDowngradeTarget(out nextGaugeType);
        }

        private bool TryGetDowngradeTarget(out BmsGaugeType nextGaugeType)
        {
            nextGaugeType = GaugeType;

            if (!UsesSurvivalClear(GaugeType) || GaugeType <= FloorGaugeType)
                return false;

            nextGaugeType = GetLowerGaugeType(GaugeType);
            return nextGaugeType >= FloorGaugeType;
        }

        private void updateCurrentGaugeBounds()
        {
            Health.MinValue = FloorGaugeValue;
            Health.MaxValue = MaximumGaugeValue;
            Health.Value = System.Math.Clamp(Health.Value, Health.MinValue, Health.MaxValue);
        }

        private readonly struct GaugeStateSnapshot
        {
            public readonly BmsGaugeType GaugeType;
            public readonly int ActivatedGaugeCount;

            public GaugeStateSnapshot(BmsGaugeType gaugeType, int activatedGaugeCount)
            {
                GaugeType = gaugeType;
                ActivatedGaugeCount = activatedGaugeCount;
            }
        }
    }
}
