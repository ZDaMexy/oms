// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Scoring;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Skinning.Pages
{
    /// <summary>
    /// The layout and the page artwork must come from the same provider, even in an editor draft
    /// or when a history entry belongs to a different mode from the currently selected chart.
    /// </summary>
    internal sealed partial class AuthoredResultsLayout : Container
    {
        [Cached(typeof(Skin))]
        public readonly Skin Owner;

        internal SkinSettingsPreview? HistoryPreview { get; set; }

        public AuthoredResultsLayout(Skin owner)
        {
            Owner = owner;
            RelativeSizeAxes = Axes.Both;
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            HistoryPreview?.Dispose();
        }
    }

    /// <summary>A movable 1223 results component. All actions remain with the native screen and footer.</summary>
    public sealed partial class AuthoredResultsPanel : CompositeDrawable, IResultsSkinComponent
    {
        private Bindable<long>? displayedScore;

        public bool UsesFixedAnchor { get; set; } = true;

        public bool CanBeScaled(Axes axes) => axes == Axes.Both;

        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> components) => !components.OfType<AuthoredResultsPanel>().Any();

        public AuthoredResultsPanel()
        {
            RelativeSizeAxes = Axes.Both;
            Anchor = Origin = Anchor.Centre;
        }

        [BackgroundDependencyLoader]
        private void load(IBindable<IScoreInfo> selected, ScoreManager scores, SkinOptionPreferences? preferences,
                          Skin? source, SkinEditor? editor, SkinManager skins)
        {
            // Toolbox samples have no enclosing layout provider. The editor can recreate them during undo.
            Skin owner = source ?? editor?.DraftSkin?.ResultsPageOwner ?? skins.CurrentSkin.Value;
            if (owner.PreparedPages is not SkinPagePreparedPackage pages || pages.Document.ResultsV2 is not { } page
                || selected.Value is not ScoreInfo score || SkinResultsPageData.GetScope(score) is not { } scope)
                return;

            var overrides = preferences?.GetOverrides(owner.SkinInfo.ID, scope.RulesetId, scope.KeyCount);
            var (choice, playerTwo) = page.ResolveOptions(owner.GameplayOptions, scope, overrides);
            displayedScore = scores.GetBindableTotalScore(score);
            var display = new SkinResultsPageDisplay(owner, pages, SkinResultsPageData.FromScore(score, displayedScore.Value, choice), playerTwo: playerTwo);
            InternalChild = display;
            displayedScore.BindValueChanged(change => display.SetData(SkinResultsPageData.FromScore(score, change.NewValue, choice)));
        }

        protected override void Dispose(bool isDisposing)
        {
            displayedScore?.UnbindAll();
            base.Dispose(isDisposing);
        }
    }
}
