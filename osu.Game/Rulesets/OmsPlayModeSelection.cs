// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Framework.Bindables;

namespace osu.Game.Rulesets
{
    internal sealed class OmsPlayModeSelection
    {
        private readonly Bindable<RulesetInfo> ruleset;
        private readonly RulesetStore rulesets;
        private readonly Bindable<OmsPlayMode> savedBmsMode;
        private readonly Bindable<OmsPlayMode> current = new Bindable<OmsPlayMode>();

        public IBindable<OmsPlayMode> Current => current;

        public OmsPlayMode BmsMode => savedBmsMode.Value.GetKeyCount() == null ? OmsPlayMode.Bms7K : savedBmsMode.Value;

        public OmsPlayModeSelection(Bindable<RulesetInfo> ruleset, RulesetStore rulesets, Bindable<OmsPlayMode> savedBmsMode)
        {
            this.ruleset = ruleset;
            this.rulesets = rulesets;
            this.savedBmsMode = savedBmsMode;

            ruleset.BindValueChanged(_ => updateCurrent(), true);
        }

        public void Select(OmsPlayMode mode)
        {
            if (ruleset.Disabled || (mode != OmsPlayMode.Mania && mode.GetKeyCount() == null))
                return;

            RulesetInfo? nextRuleset = rulesets.GetRuleset(mode.RulesetShortName());
            if (nextRuleset == null)
                return;

            if (mode != OmsPlayMode.Mania)
                savedBmsMode.Value = mode;

            ruleset.Value = nextRuleset;
            updateCurrent();
        }

        private void updateCurrent()
        {
            OmsPlayMode next = ruleset.Value?.ShortName == "bms" ? BmsMode : OmsPlayMode.Mania;
            current.Value = next;
        }
    }
}
