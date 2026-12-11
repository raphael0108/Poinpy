using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Contact sheet icon buff + khiên cho người dùng duyệt, và áp lựa chọn mặc định.
    /// <c>Poinpy/Art/Build Icon Choice Sheets</c> → contact sheet ứng viên (mọi ứng viên, đánh số) +
    /// <c>7h_icon_choices.png</c> (lựa chọn hiện tại). <c>Poinpy/Art/Apply Icon Choices</c> gán icon cho 6 buff + chip khiên HUD.
    /// Muốn đổi icon: sửa số ở <see cref="IconChoices.CsvPath"/> rồi chạy lại hai menu này.
    /// Batchmode: <c>-executeMethod Poinpy.Editor.Art.IconChoiceSheets.BuildBatch</c> / <c>ApplyBatch</c>.
    /// </summary>
    public static class IconChoiceSheets
    {
        public static readonly string[] BuffIds = { "LaunchHeight", "FruitMagnet", "ExtraLife", "ExtraLaunch", "CoinBonus", "RopeRange" };

        private const string BuffDir = "Assets/_Project/Data/Buffs";

        [MenuItem("Poinpy/Art/Build Icon Choice Sheets", priority = 15)]
        private static void BuildMenu() => BuildBatch();

        [MenuItem("Poinpy/Art/Apply Icon Choices", priority = 16)]
        private static void ApplyMenu() => ApplyBatch();

        public static void BuildBatch()
        {
            Directory.CreateDirectory(ArtPaths.DocsContactSheetDir);
            var all = Enumerable.Range(1, IconCandidates.Count).ToList();
            File.WriteAllBytes($"{ArtPaths.DocsContactSheetDir}/7h_icon_candidates.png",
                ContactSheetBuilder.BuildSheet(all.Select(IconCandidates.AssetPathOf).ToList(), all.Select(IconCandidates.Label).ToList()));

            var choices = IconChoices.Load();
            File.WriteAllBytes($"{ArtPaths.DocsContactSheetDir}/7h_icon_choices.png",
                ContactSheetBuilder.BuildSheet(choices.Values.Select(IconCandidates.AssetPathOf).ToList(),
                    choices.Select(kv => $"{kv.Key.Replace("Buff_", string.Empty)} {kv.Value:00}").ToList()));
            Debug.Log($"[IconChoiceSheets] Đã ghi 7h_icon_candidates.png ({IconCandidates.Count} ứng viên) + 7h_icon_choices.png trong {ArtPaths.DocsContactSheetDir}.");
        }

        public static void ApplyBatch()
        {
            var changed = new List<string>();
            foreach (var id in BuffIds)
            {
                var asset = AssetDatabase.LoadAssetAtPath<Poinpy.Run.RoguelikeBuff>($"{BuffDir}/Buff_{id}.asset");
                if (asset == null)
                {
                    Debug.LogError($"[IconChoiceSheets] Thiếu {BuffDir}/Buff_{id}.asset – chạy Poinpy/Build/Run Data trước.");
                    continue;
                }
                var icon = IconChoices.Require(IconChoices.BuffSlot(id));
                if (asset.icon == icon) continue;
                asset.icon = icon;
                EditorUtility.SetDirty(asset);
                changed.Add(id);
            }
            AssetDatabase.SaveAssets();
            Poinpy.Editor.Build.GameUiBuilder.ApplyToGameScene(); // chip khiên HUD (Shield) nằm trong scene Game
            Debug.Log($"[IconChoiceSheets] Đã áp icon: {(changed.Count == 0 ? "không buff nào đổi" : string.Join(", ", changed))}; chip khiên HUD dựng lại.");
        }
    }
}
