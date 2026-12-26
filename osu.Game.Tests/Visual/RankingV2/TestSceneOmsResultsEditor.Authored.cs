// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Extensions;
using osu.Framework.Graphics.Containers;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Database;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Skinning.Pages;
using osu.Game.Tests.NonVisual.Skinning;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneOmsResultsEditor
    {
        [TestCase(false)]
        [TestCase(true)]
        public void TestAuthoredHistoryUsesTheScoreScope(bool invalid)
        {
            ScoreInfo score = null!;
            Guid originalMania = default;
            var mania = new SkinSelectionScope("mania");
            AddStep("store an uncleared BMS play and switch to mania", () =>
            {
                score = importScore(true, failedLamp: true);
                Game.PlayModes.Select(OmsPlayMode.Mania);
            });
            assignPage(new SkinSelectionScope("bms", 7), invalid);
            AddUntilStep("another ruleset is active", () => Game.Ruleset.Value.ShortName == "mania" && !skins.CurrentSkin.Disabled);
            AddStep("remember the mania assignment", () => originalMania = skins.GetConfiguredSkin(mania).ID);
            AddStep("open the saved score from history", () => Game.PresentScore(score, ScorePresentType.Results));
            AddUntilStep("results have content", () => layer?.ComponentsLoaded == true);
            AddAssert("the stored lamp survived import", () =>
                ((ScoreInfo)((SoloResultsScreenV2)Game.ScreenStack.CurrentScreen).Score).GetRulesetData<BmsScoreInfoData>()?.ClearLamp == BmsClearLamp.Failed);
            if (invalid)
            {
                AddAssert("an invalid optional page falls back to native scoring", () =>
                    layer!.Components.OfType<ArgonTotalScorePanel>().Any() && !layer.Components.OfType<AuthoredResultsPanel>().Any());
            }
            else
            {
                AddUntilStep("the stored lamp owns the scorecard despite reaching the end", () =>
                    layer!.ChildrenOfType<SkinResultsPageDisplay>().SingleOrDefault()?.ChildrenOfType<OsuSpriteText>().Any(t => t.Text == "FAILED") == true);
                AddAssert("the display uses the BMS override", () =>
                    layer!.ChildrenOfType<AuthoredResultsLayout>().Single().Owner.SkinInfo.ID == skins.GetConfiguredSkin(new SkinSelectionScope("bms", 7)).ID);
            }

            AddAssert("the other mode preference is unchanged", () => skins.GetConfiguredSkin(mania).ID == originalMania);
            AddUntilStep("original details remain available", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().Any(b => b.IsPresent));
            AddStep("open original details", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().First(b => b.IsPresent).TriggerClick());
            AddUntilStep("original score still available", () => Game.ScreenStack.CurrentScreen is SoloResultsScreen details && details.Score?.ID == score.ID);
        }

        [Test]
        public void TestEditAndReopenAuthoredScorecard()
        {
            ScoreInfo score = null!;
            Guid saved = default;
            AddStep("store a mania play", () => score = importScore(false));
            assignPage(new SkinSelectionScope("mania"), false);
            PushAndConfirm(() => new SoloSongSelect());
            AddUntilStep("authored skin applied", () => skins.CurrentSkin.Value.Pages?.ResultsV2 != null && !skins.CurrentSkin.Disabled);
            AddStep("open editor", () => overlay.Show());
            AddUntilStep("draft ready", () => overlay.ChildrenOfType<SkinEditor>().Any(e => e.DraftSkin != null));
            AddStep("preview this score", () =>
                editor.ChildrenOfType<SkinEditorSceneLibrary.SceneButton>().Single(b => b.Text == SkinEditorStrings.Results).TriggerClick());
            AddUntilStep("draft has the original scorecard and a footer", () =>
                layer?.ComponentsLoaded == true && layer.ChildrenOfType<SkinResultsPageDisplay>().Any() && layer.Components.OfType<ArgonResultsFooter>().Any());
            AddStep("remove only the extra total", () =>
            {
                saved = editor.DraftSkin!.SkinInfo.ID;
                editor.DeleteItems([layer!.Components.OfType<ArgonTotalScorePanel>().Single()]);
            });
            AddUntilStep("the scorecard stays visible", () => editor.CanFinishEditing && layer!.ChildrenOfType<SkinResultsPageDisplay>().Any()
                && !layer!.Components.OfType<ArgonTotalScorePanel>().Any());
            AddStep("save", () =>
            {
                editor.Save();
                Assert.That(editor.HasSavedChanges, Is.True);
                overlay.Hide();
            });
            AddUntilStep("editor hidden", () => overlay.State.Value == Visibility.Hidden && !overlay.ChildrenOfType<SkinEditor>().Any());
            AddStep("leave preview", () =>
            {
                if (Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 results)
                    results.Exit();
            });
            AddUntilStep("the separate skin is active", () => skins.CurrentSkinInfo.Value.ID == saved && Game.ScreenStack.CurrentScreen is SoloSongSelect);
            AddStep("reopen from history", () => Game.PresentScore(score, ScorePresentType.Results));
            AddUntilStep("the edited page still has its artwork and original score", () =>
                layer?.ComponentsLoaded == true && !layer.Components.OfType<ArgonTotalScorePanel>().Any()
                && layer.ChildrenOfType<SkinResultsPageDisplay>().SingleOrDefault()?.ChildrenOfType<OsuSpriteText>().Any(t => t.Text == "714,532") == true);
        }

        private void assignPage(SkinSelectionScope scope, bool invalid)
        {
            Task<Live<SkinInfo>?> importing = null!;
            AddStep("import the two results files and original texture", () =>
                importing = skins.Import(new ImportTask(authoredArchive(invalid), "authored.osk")));
            AddUntilStep("import completed", () => importing.IsCompleted);
            AddStep("assign the skin to the scope", () =>
            {
                var skin = importing.GetAwaiter().GetResult()!;
                skins.SelectionPreferences!.SetSkin(scope, skin.ID);
                if (scope.RulesetId == "mania")
                    skins.CurrentSkinInfo.Value = skin;
            });
        }

        private static MemoryStream authoredArchive(bool invalid)
        {
            var output = new MemoryStream();
            using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                write("skin.ini", Encoding.UTF8.GetBytes("[General]\nName: Scorecard\nAuthor: OMS tests\nVersion: latest\n"));
                write("ResultsV2.json", Encoding.UTF8.GetBytes("""
                    {"Version":1,"DrawableInfo":{"global":[
                      {"Type":"osu.Game.Skinning.Pages.AuthoredResultsPanel, osu.Game","Anchor":"Centre","Origin":"Centre","UsesFixedAnchor":true},
                      {"Type":"osu.Game.Screens.RankingV2.Argon.ArgonTotalScorePanel, osu.Game"},
                      {"Type":"osu.Game.Screens.RankingV2.Argon.ArgonResultsFooter, osu.Game","UsesFixedAnchor":true}]}}
                    """));
                var document = SkinPageCodecTest.PageJson();
                document["resultsV2"] = document["results"];
                document.Remove("results");
                document["resultsV2"]!["elements"]![3]!["source"] = "score.clear-type";
                foreach (var (path, bytes) in SkinPageCodecTest.PageFiles(document))
                    write(path, invalid && path == SkinPageContracts.FILE_NAME ? Encoding.UTF8.GetBytes("{") : bytes);

                void write(string path, byte[] bytes)
                {
                    using Stream stream = zip.CreateEntry(path).Open();
                    stream.Write(bytes);
                }
            }

            output.Position = 0;
            return output;
        }
    }
}
