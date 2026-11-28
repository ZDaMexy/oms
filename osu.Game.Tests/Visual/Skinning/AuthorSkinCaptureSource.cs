// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using osu.Game.Database;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Tests.Visual.Skinning
{
    internal static class AuthorSkinCaptureSource
    {
        public static bool UsesInstalledPackage => Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_BUILTIN") != null;

        public static Live<SkinInfo> Resolve(SkinManager skins)
        {
            string? package = Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_PACKAGE");
            if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_BUILTIN") is string builtIn)
            {
                if (builtIn != "simpletou" || !string.IsNullOrEmpty(package))
                    throw new ArgumentException("Use OMS_AUTHOR_SKIN_BUILTIN=simpletou or OMS_AUTHOR_SKIN_PACKAGE=<path>.");

                Assert.That(skins.CurrentSkinInfo.Value.ID, Is.EqualTo(SkinInfo.OMS_SKIN), "A fresh installation should start with Still.");
                Assert.That(CanonicalSkinPackage.IsCanonicalSkin(skins.CurrentSkin.Value), Is.True);
                Assert.That(skins.SelectionPreferences!.GetEffectiveSkinId(new SkinSelectionScope("bms")), Is.EqualTo(SkinInfo.OMS_SKIN));
                Assert.That(skins.SelectionPreferences.GetEffectiveSkinId(new SkinSelectionScope("mania")), Is.EqualTo(SkinInfo.OMS_SKIN));
                return skins.GetAllUsableSkins().Single(skin => skin.ID == SkinInfo.OMS_SIMPLETOU_SKIN);
            }

            if (string.IsNullOrEmpty(package))
                Assert.Ignore("Set OMS_AUTHOR_SKIN_PACKAGE or OMS_AUTHOR_SKIN_BUILTIN to run this opt-in capture.");

            // Large author archives may take longer than the visual runner's ten-second UntilStep deadline.
            return skins.Import(new PreservingImportTask(File.OpenRead(package!), Path.GetFileName(package!))).GetAwaiter().GetResult();
        }

        public static void VerifyPublication(SkinManager skins, GameplaySkinLayoutRevisionOwner owner, Live<SkinInfo> desired)
        {
            Assert.That(owner.PackageRevision.RetainsExact(skins.CurrentRevision), Is.True);
            Assert.That(owner.PackageRevision.RecordId, Is.EqualTo(desired.ID));
            Assert.That(CanonicalSkinPackage.IsCanonicalSkin(skins.CurrentSkin.Value), Is.False);
            if (!UsesInstalledPackage)
                return;

            Assert.That(owner.PackageRevision.SourceKind, Is.EqualTo(GameplaySkinPackageSourceKind.ProtectedBuiltIn));
            var publication = owner.CurrentPublication!;
            foreach (var slot in new[] { GameplaySkinSlotCatalog.Note, GameplaySkinSlotCatalog.LongNoteHead, GameplaySkinSlotCatalog.LongNoteBody })
            {
                var entries = publication.MaterialSet.Entries.Where(entry => entry.Slot == slot).ToArray();
                Assert.That(entries, Has.Length.EqualTo(publication.Snapshot.LanesInLogicalOrder.Count), slot.Id);
                foreach (var entry in entries)
                {
                    Assert.That(entry.State, Is.EqualTo(GameplaySkinResolvedMaterialState.Provide), slot.Id);
                    Assert.That(entry.Source.Kind, Is.EqualTo(GameplaySkinResolvedMaterialSourceKind.SelectedPackage), slot.Id);
                }
            }
        }

        private sealed class PreservingImportTask : ImportTask
        {
            public PreservingImportTask(Stream stream, string filename)
                : base(stream, filename)
            {
            }

            public override void DeleteFile()
            {
                // Retain the author's original package when importing into disposable storage.
            }
        }
    }
}
