using System;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Core
{
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        private SaveStore store;

        public SaveData Data { get; private set; }

        public event Action Changed;

        public string FilePath => store != null ? store.FilePath : null;

        public static SaveSystem Create(GameObject host, string defaultSkinId)
        {
            var system = host.AddComponent<SaveSystem>();
            system.Init(CreateStore(defaultSkinId));
            return system;
        }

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

        private static SaveStore CreateRealStore(string directory, string defaultSkinId)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Action afterWrite = null;
            try
            {
                WebGLSaveMigration.TryMigrate(directory, SavePaths.WebGLSearchRoot, out _);
                var sync = WebGLFsSync.Create();
                afterWrite = sync.Request;
                sync.Request();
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

        public void Init(SaveStore saveStore)
        {
            store = saveStore;
            Data = store.Load();
            Instance = this;
        }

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

        public void RecordRunWon(int coins, int badges, int unlockedBiomeCount)
        {
            Data.coins = (int)Math.Min((long)Data.coins + Math.Max(0, coins), int.MaxValue);
            Data.badges = (int)Math.Min((long)Data.badges + Math.Max(0, badges), int.MaxValue);
            Data.unlockedBiomeCount = Math.Max(Data.unlockedBiomeCount, unlockedBiomeCount);
            Commit();
        }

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

        public bool MarkEnemySeen(string kindId)
        {
            if (string.IsNullOrEmpty(kindId)) return false;
            Data.seenEnemyKinds ??= new System.Collections.Generic.List<string>();
            if (Data.seenEnemyKinds.Contains(kindId)) return false;
            Data.seenEnemyKinds.Add(kindId);
            Commit();
            return true;
        }

        public void SetVolumes(float music, float sfx)
        {
            Data.settings ??= new SaveSettings();
            Data.settings.musicVolume = ClampVolume(music);
            Data.settings.sfxVolume = ClampVolume(sfx);
            Commit();
        }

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

        public void SetGraphicsQuality(int level)
        {
            Data.settings ??= new SaveSettings();
            Data.settings.graphicsQuality = GraphicsQuality.Normalize(level);
            Commit();
        }

        public static float ClampVolume(float value) => float.IsNaN(value) ? 1f : Mathf.Clamp01(value);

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

        public bool TryGachaPull(GachaService gacha, GachaKind kind, out GachaReport report)
        {
            GachaReport result = null;
            var ok = Transact(d => gacha.TryPull(d, kind, out result));
            report = ok ? result : null;
            return ok;
        }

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
