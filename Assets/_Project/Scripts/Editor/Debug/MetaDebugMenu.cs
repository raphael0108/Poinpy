using System;
using System.Linq;
using System.Text;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// Công cụ thử Skin/Gacha trên save THẬT (xem <see cref="SaveDebugMenu"/>): Poinpy/Debug/Equip Skin/…, Grant All Skins,
    /// Reset Skins, Set Pity 49, Gacha x1 / x10 (log). Đang Play: đi qua SaveSystem sống; không Play: sửa thẳng file.
    /// </summary>
    public static class MetaDebugMenu
    {
        private const string EquipRoot = "Poinpy/Debug/Equip Skin/";

        // ---------- Trang bị (cấp luôn nếu chưa có, để thử buff/hình trong trận) ----------

        [MenuItem(EquipRoot + "Classic_Cat", priority = 50)] private static void EquipClassic() => Equip("Classic_Cat");
        [MenuItem(EquipRoot + "Panda_Poinpy", priority = 51)] private static void EquipPanda() => Equip("Panda_Poinpy");
        [MenuItem(EquipRoot + "Dino_Poinpy", priority = 52)] private static void EquipDino() => Equip("Dino_Poinpy");
        [MenuItem(EquipRoot + "Sakura_Cat", priority = 53)] private static void EquipSakura() => Equip("Sakura_Cat");
        [MenuItem(EquipRoot + "Angel_Poinpy", priority = 54)] private static void EquipAngel() => Equip("Angel_Poinpy");
        [MenuItem(EquipRoot + "Galaxy_Cat", priority = 55)] private static void EquipGalaxy() => Equip("Galaxy_Cat");
        [MenuItem(EquipRoot + "Devil_Poinpy", priority = 56)] private static void EquipDevil() => Equip("Devil_Poinpy");
        [MenuItem(EquipRoot + "Golden_King", priority = 57)] private static void EquipGolden() => Equip("Golden_King");

        private static void Equip(string skinId)
        {
            SaveDebugMenu.EditSave(d =>
            {
                SkinInventory.Grant(d, skinId);
                d.equippedSkin = skinId;
            });
            Debug.Log($"[MetaDebugMenu] Đã cấp + trang bị {skinId}.");
        }

        // ---------- Có bảo vệ: chỉ tự chạy trên save test, save thật phải xác nhận + được sao lưu ----------

        [MenuItem("Poinpy/Debug/Unlock All Skins (test save)", priority = 58)]
        private static void UnlockAllGuarded()
        {
            var catalog = LoadCatalog();
            if (catalog == null) return;
            GuardedEdit("mở khoá TOÀN BỘ skin", d =>
            {
                foreach (var s in catalog.Skins) SkinInventory.Grant(d, s.skinId);
            });
        }

        [MenuItem("Poinpy/Debug/Equip Legendary Skin (test shield break)", priority = 59)]
        private static void EquipLegendaryGuarded()
        {
            var catalog = LoadCatalog();
            if (catalog == null) return;
            var legendary = catalog.ByRarity(Rarity.Legendary).FirstOrDefault();
            if (legendary == null)
            {
                Debug.LogError("[MetaDebugMenu] Catalog không có skin Legendary.");
                return;
            }
            GuardedEdit($"cấp + trang bị skin Legendary {legendary.skinId} (có khiên – thử khiên vỡ)", d =>
            {
                SkinInventory.Grant(d, legendary.skinId);
                d.equippedSkin = legendary.skinId;
            });
        }

        /// <summary>
        /// Sửa save: đang Play với save TEST (thư mục khác save thật) → sửa luôn; còn lại là save THẬT → hỏi xác nhận,
        /// sao lưu <c>save.json</c> thành <c>.debug.bak</c> rồi mới sửa.
        /// </summary>
        internal static void GuardedEdit(string what, Action<SaveData> edit)
        {
            var live = EditorApplication.isPlaying ? SaveSystem.Instance : null;
            if (live != null && !SavePaths.SamePath(System.IO.Path.GetDirectoryName(live.FilePath), SavePaths.RealDirectory))
            {
                edit(live.Data);
                live.Commit();
                Debug.Log($"[MetaDebugMenu] (save test) Đã {what}.");
                return;
            }

            var realPath = SaveDebugMenu.RealStore().FilePath;
            if (!EditorUtility.DisplayDialog("Poinpy – Debug trên SAVE THẬT",
                    $"Sắp {what} trên save thật:\n{realPath}\n\nSave hiện tại sẽ được sao lưu thành save.json.debug.bak.", "Sửa save thật", "Huỷ"))
                return;
            if (System.IO.File.Exists(realPath)) System.IO.File.Copy(realPath, realPath + ".debug.bak", true);
            SaveDebugMenu.EditSave(edit);
            Debug.Log($"[MetaDebugMenu] (save thật) Đã {what}. Bản sao lưu: {realPath}.debug.bak");
        }

        [MenuItem("Poinpy/Debug/Grant All Skins", priority = 60)]
        private static void GrantAll()
        {
            var catalog = LoadCatalog();
            if (catalog == null) return;
            SaveDebugMenu.EditSave(d =>
            {
                foreach (var s in catalog.Skins) SkinInventory.Grant(d, s.skinId);
            });
            Debug.Log($"[MetaDebugMenu] Đã cấp toàn bộ {catalog.Count} skin.");
        }

        [MenuItem("Poinpy/Debug/Reset Skins", priority = 61)]
        private static void ResetSkins()
        {
            var def = SaveDebugMenu.DefaultSkinId();
            SaveDebugMenu.EditSave(d =>
            {
                d.ownedSkins.Clear();
                d.ownedSkins.Add(def);
                d.equippedSkin = def;
                d.gachaPity = 0;
            });
            Debug.Log($"[MetaDebugMenu] Skin về mặc định ({def}), pity = 0.");
        }

        [MenuItem("Poinpy/Debug/Set Pity 49", priority = 62)]
        private static void SetPity49()
        {
            var pulls = LoadBalance() != null ? LoadBalance().pityPulls : 50;
            SaveDebugMenu.EditSave(d => d.gachaPity = Mathf.Max(0, pulls - 1));
            Debug.Log($"[MetaDebugMenu] Pity = {pulls - 1}: lượt quay kế tiếp chắc chắn Legendary.");
        }

        // ---------- Gacha (in log) ----------

        [MenuItem("Poinpy/Debug/Gacha x1 (log)", priority = 63)]
        private static void GachaSingle() => Pull(GachaKind.Single);

        [MenuItem("Poinpy/Debug/Gacha x10 (log)", priority = 64)]
        private static void GachaTen() => Pull(GachaKind.Ten);

        private static void Pull(GachaKind kind)
        {
            var balance = LoadBalance();
            var catalog = LoadCatalog();
            if (balance == null || catalog == null) return;

            var gacha = new GachaService(GachaConfig.FromBalance(balance), catalog.IdsByRarity(),
                new SeededRandom(Environment.TickCount ^ Guid.NewGuid().GetHashCode()));

            GachaReport report = null;
            var ok = Mutate(d => gacha.TryPull(d, kind, out report));
            if (!ok)
            {
                Debug.LogWarning($"[MetaDebugMenu] Không đủ coin cho {kind} ({gacha.Config.Cost(kind)}). Dùng Poinpy/Debug/Set Coins….");
                return;
            }
            Debug.Log(Format(report));
        }

        private static string Format(GachaReport r)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[MetaDebugMenu] Gacha {r.Kind}: trừ {r.Cost}, hoàn {r.TotalRefund}, coin {r.CoinsBefore} → {r.CoinsAfter}, pity {r.PityBefore} → {r.PityAfter}");
            for (var i = 0; i < r.Pulls.Count; i++)
            {
                var p = r.Pulls[i];
                sb.AppendLine($"  {i + 1,2}. {p.SkinId} ({p.Rarity}) {(p.IsNew ? "MỚI" : $"trùng +{p.Refund}")}{(p.ByPity ? " [pity]" : string.Empty)}");
            }
            return sb.ToString();
        }

        // ---------- Giao dịch trên save thật ----------

        /// <summary>Chạy <paramref name="change"/> trên save thật: true → ghi, false → bỏ (giống <see cref="SaveSystem.Transact"/>).</summary>
        private static bool Mutate(Func<SaveData, bool> change)
        {
            var live = SaveDebugMenu.LiveSave();
            if (live != null) return live.Transact(change);

            var store = SaveDebugMenu.RealStore();
            var data = store.Load();
            if (!change(data)) return false;
            store.Save(data);
            return true;
        }

        private static GameBalance LoadBalance()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            if (balance == null) Debug.LogError($"[MetaDebugMenu] Không thấy GameBalance ở {GameBalance.AssetPath}.");
            return balance;
        }

        private static SkinCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalog.AssetPath);
            if (catalog == null) Debug.LogError("[MetaDebugMenu] Thiếu SkinCatalog – chạy Poinpy/Build/Skin Data.");
            return catalog;
        }
    }
}
