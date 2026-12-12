// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using osu.Framework.Extensions;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.Rulesets.Bms.Beatmaps;

namespace osu.Game.Rulesets.Bms.DifficultyTable
{
    /// <summary>
    /// Explicit single-chart check. Never writes to the library, refreshes a table or returns file names.
    /// </summary>
    internal static class BmsDifficultyTableCheck
    {
        public static string Check(Guid chartId, Storage storage, RealmAccess realm,
                                   IReadOnlyList<BmsDifficultyTableSourceInfo> sources)
        {
            try
            {
                var chart = realm.Run(db =>
                {
                    var map = db.Find<BeatmapInfo>(chartId);
                    if (map?.Ruleset.ShortName != BmsRuleset.SHORT_NAME || map.BeatmapSet is not { DeletePending: false, FilesystemUnavailable: false } set
                        || !FilesystemBeatmapLocation.TryGetSetDirectory(set, storage, out string folder))
                        return null;

                    string? root = set.IsExternalFilesystemStorage ? set.ExternalLibraryRootPath : storage.GetFullPath(BmsFolderImporter.SONGS_STORAGE_PATH);
                    return new { root, folder, map.LocalFilePath, map.MD5Hash, map.Metadata.RulesetDataJson };
                });

                if (chart == null)
                    return "当前谱面没有可用的本地登记。请在选歌页重新选择一张 BMS 谱面。";

                string? file = chart.LocalFilePath;
                if (string.IsNullOrWhiteSpace(chart.root) || !Path.IsPathFullyQualified(chart.root) || !Path.IsPathFullyQualified(chart.folder)
                    || !FilesystemBeatmapIndex.ContainsPath(chart.root, chart.folder) || string.IsNullOrWhiteSpace(file)
                    || Path.GetFileName(file) != file || file.Contains(':') || !BmsImportExtensions.IsBeatmapFile(file))
                    return "原谱位置无法确认，未读取文件。请检查谱库登记。";

                string path = Path.Combine(chart.folder, file);

                for (string? part = path; part != null; part = Path.GetDirectoryName(part))
                {
                    if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0)
                        return "原谱位置包含链接，未读取文件。请检查实际谱库目录。";
                }

                string actual;
                using (var stream = File.OpenRead(path))
                    actual = stream.ComputeMD5Hash().ToLowerInvariant();

                string indexed = chart.MD5Hash?.Trim().ToLowerInvariant() ?? string.Empty;
                if (actual != indexed)
                {
                    string recorded = indexed.Length == 32 && indexed.All(Uri.IsHexDigit) ? indexed[..12] : "无有效值";
                    return $"原谱 MD5 前 12 位为 {actual[..12]}，库内为 {recorded}。完整 MD5 不一致，请在选歌页右键刷新当前歌曲目录。";
                }

                // Use the same source positions as the cards. A display name may contain a local path.
                var matches = sources.SelectMany((s, i) => s.Entries.Where(e => e.Md5 == actual).Select(e => (Number: i + 1, s.Enabled, Entry: e))).ToArray();
                var enabled = matches.Where(x => x.Enabled).Select(x => x.Entry).ToArray();
                string summary = $"原谱与库内 MD5 一致（{actual[..12]}…）。";

                if (matches.Length > 0)
                    summary += "收录此谱面的来源：" + string.Join("、", matches.Select(m => m.Enabled ? $"#{m.Number}" : $"#{m.Number}（未启用）").Distinct()) + "。";

                var saved = new BeatmapMetadata { RulesetDataJson = chart.RulesetDataJson }.GetDifficultyTableEntries();
                if (!saved.SequenceEqual(BmsBeatmapMetadataExtensions.OrderTableEntries(enabled)))
                    return summary + "\n难度表与谱库保存的表级不同。请刷新对应的难度表后再核对。";

                if (enabled.Length == 0)
                    return summary + (matches.Length > 0 ? "\n请启用收录此谱面的难度表。" : "\n已导入的表没有收录这个文件版本。请核对表来源和谱面版本。");

                return summary + "\n谱库保存的表级与已启用的难度表一致。如果谱卡未显示表级，请先检查分组和筛选。";
            }
            catch (JsonException)
            {
                return "无法读取谱面保存的难度表资料。请检查谱库元数据。";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return "无法读取原谱。请检查磁盘连接、文件位置和读取权限。";
            }
        }
    }
}
