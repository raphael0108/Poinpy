using System;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Service toàn cục giữ <see cref="SaveData"/> trong bộ nhớ và ghi xuống đĩa qua <see cref="SaveStore"/>.
    /// Được <see cref="Bootstrap"/> tạo ở scene Boot (DontDestroyOnLoad theo Bootstrap).
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        private SaveStore store;

        public SaveData Data { get; private set; }

        /// <summary>Phát sau mỗi lần dữ liệu đổi và đã ghi (HUD/Hub cập nhật coin).</summary>
        public event Action Changed;

        /// <summary>Đường dẫn save.json đang dùng (test → thư mục test, không phải save thật).</summary>
        public string FilePath => store != null ? store.FilePath : null;

        public static SaveSystem Create(GameObject host, string defaultSkinId)
        {
            var system = host.AddComponent<SaveSystem>();
            system.Init(CreateStore(defaultSkinId));
            return system;
        }

        /// <summary>
        /// Chạy thật: save ở persistentDataPath + PlayerPrefs thật. Chạy test: thư mục test được xoá sạch mỗi lần Boot
        /// (mỗi lượt chạy test bắt đầu từ save mặc định) và không đọc/ghi PlayerPrefs (không nhập coin legacy, không ghi FTUE).
        /// </summary>
        private static SaveStore CreateStore(string defaultSkinId)
        {
            var directory = SavePaths.Current;
            if (!SavePaths.IsTestRun) return CreateRealStore(directory, defaultSkinId);

            if (SavePaths.SamePath(directory, SavePaths.RealDirectory))
                throw new InvalidOperationException($"[SaveSystem] Test không được dùng thư mục save thật: {directory}");
            if (string.IsNullOrEmpty(SavePaths.DirectoryOverride))
            {
                try
                {
                    if (System.IO.Directory.Exists(directory)) System.IO.Directory.Delete(directory, true);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SaveSystem] Không xoá được thư mục save test {directory}: {e.Message}");
                }
            }
            Debug.Log($"[SaveSystem] Chạy test → save riêng tại {directory} (không đụng save thật).");
            return new SaveStore(directory, null, defaultSkinId);
        }

        /// <summary>
        /// Android/Editor/Standalone: như cũ. WebGL: chuyển save cũ (thư mục theo hash URL) sang thư mục cố định rồi đồng bộ
        /// IndexedDB sau mỗi lần ghi. Lỗi ở bước WebGL chỉ được log, game vẫn chạy (như người chơi mới nếu không chuyển được).
        /// </summary>
        private static SaveStore CreateRealStore(string directory, string defaultSkinId)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Action afterWrite = null;
            try
            {
                WebGLSaveMigration.TryMigrate(directory, SavePaths.WebGLSearchRoot, out _);
                var sync = WebGLFsSync.Create();
                afterWrite = sync.Request;
                sync.Request(); // đẩy bản vừa chuyển (nếu có) xuống IndexedDB ngay
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Không khởi tạo được lưu cố định WebGL: {e}");
            }
            return new SaveStore(directory, new UnityPrefs(), defaultSkinId, afterWrite);
#else
            return new SaveStore(directory, new UnityPrefs(), defaultSkinId);
#endif
        }

        /// <summary>Tách ra để test/tool có thể inject store riêng.</summary>
        public void Init(SaveStore saveStore)
        {
            store = saveStore;
            Data = store.Load();
            Instance = this;
        }

        /// <summary>Đọc lại từ đĩa (menu debug vừa sửa file) rồi báo UI.</summary>
        public void Reload()
        {
            Data = store.Load();
            Changed?.Invoke();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.coins = (int)Math.Min((long)Data.coins + amount, int.MaxValue);
            Commit();
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount < 0 || Data.coins < amount) return false;
            Data.coins -= amount;
            Commit();
            return true;
        }

        /// <summary>Thắng run: cộng coin + Huy hiệu, cập nhật số biome đã mở (một lần Commit).</summary>
        public void RecordRunWon(int coins, int badges, int unlockedBiomeCount)
        {
            Data.coins = (int)Math.Min((long)Data.coins + Math.Max(0, coins), int.MaxValue);
            Data.badges = (int)Math.Min((long)Data.badges + Math.Max(0, badges), int.MaxValue);
            Data.unlockedBiomeCount = Math.Max(Data.unlockedBiomeCount, unlockedBiomeCount);
            Commit();
        }

        /// <summary>Ghi biome của run vừa bắt đầu (run sau không trùng biome liền trước).</summary>
        public void SetLastBiome(int biomeIndex)
        {
            Data.lastBiomeIndex = biomeIndex;
            Commit();
        }

        public void SetFtueCompleted(bool completed)
        {
            Data.ftueCompleted = completed;
            Commit();
        }

        /// <summary>Âm lượng nhạc / hiệu ứng, kẹp 0–1 (chưa có âm thanh thật).</summary>
        public void SetVolumes(float music, float sfx)
        {
            Data.settings ??= new SaveSettings();
            Data.settings.musicVolume = ClampVolume(music);
            Data.settings.sfxVolume = ClampVolume(sfx);
            Commit();
        }

        /// <summary>Ngôn ngữ hợp lệ ("vi"/"en") thì ghi save; không hợp lệ → false, save không đổi. Việc đổi chữ là của <see cref="Localization"/>.</summary>
        public bool SetLanguage(string language)
        {
            if (!SaveSettings.IsValidLanguage(language)) return false;
            Data.settings ??= new SaveSettings();
            Data.settings.language = language;
            Commit();
            return true;
        }

        public void SetShowStageGoal(bool show)
        {
            Data.settings ??= new SaveSettings();
            Data.settings.showStageGoal = show;
            Commit();
        }

        public void SetScreenShake(bool on)
        {
            Data.settings ??= new SaveSettings();
            Data.settings.screenShake = on;
            Commit();
        }

        /// <summary>Chất lượng đồ hoạ (0..2, giá trị lạ → Vừa). Chỉ ghi save; áp lên máy là việc của <see cref="GraphicsQualityService"/>.</summary>
        public void SetGraphicsQuality(int level)
        {
            Data.settings ??= new SaveSettings();
            Data.settings.graphicsQuality = GraphicsQuality.Normalize(level);
            Commit();
        }

        public static float ClampVolume(float value) => float.IsNaN(value) ? 1f : Mathf.Clamp01(value);

        /// <summary>
        /// Giao dịch nguyên tử: <paramref name="change"/> chạy trên BẢN SAO sâu của <see cref="Data"/>.
        /// Trả true → thay <see cref="Data"/> bằng bản sao + một lần Commit; trả false (hoặc ném lỗi) → bỏ, Data không đổi.
        /// </summary>
        public bool Transact(Func<SaveData, bool> change)
        {
            var copy = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(Data));
            bool ok;
            try { ok = change(copy); }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Giao dịch lỗi, đã huỷ: {e}");
                return false;
            }
            if (!ok) return false;
            Data = copy;
            Commit();
            return true;
        }

        /// <summary>Quay Gacha: một giao dịch, ghi save TRƯỚC khi UI chạy animation. Không đủ coin → false, save không đổi.</summary>
        public bool TryGachaPull(GachaService gacha, GachaKind kind, out GachaReport report)
        {
            GachaReport result = null;
            var ok = Transact(d => gacha.TryPull(d, kind, out result));
            report = ok ? result : null;
            return ok;
        }

        /// <summary>Mua skin ở Shop (không tự trang bị). Chỉ <see cref="ShopResult.Ok"/> mới đổi save.</summary>
        public ShopResult TryBuySkin(ShopService shop, SkinDefinition skin)
        {
            var result = ShopResult.Unknown;
            Transact(d =>
            {
                result = shop.TryBuy(d, skin);
                return result == ShopResult.Ok;
            });
            return result;
        }

        public bool TryEquipSkin(SkinCatalog catalog, string skinId) =>
            Transact(d => SkinInventory.TryEquip(d, catalog, skinId));

        /// <summary>Gọi sau khi sửa trực tiếp <see cref="Data"/>.</summary>
        public void Commit()
        {
            try
            {
                store.Save(Data);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Ghi save thất bại: {e}");
            }
            Changed?.Invoke();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Data != null) Commit();
        }

        private void OnApplicationQuit()
        {
            if (Data != null) Commit();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
