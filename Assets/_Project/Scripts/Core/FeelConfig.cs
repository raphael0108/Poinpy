using UnityEngine;

namespace Poinpy.Core
{
    [CreateAssetMenu(menuName = "Poinpy/Feel Config", fileName = "FeelConfig")]
    public class FeelConfig : ScriptableObject
    {
        public const string ResourceName = "FeelConfig";
        public const string AssetPath = "Assets/_Project/Data/Resources/FeelConfig.asset";

        [Header("Đồng hồ ải – cảnh báo (≤ timerWarningSeconds)")]
        [Tooltip("Màu chữ số khi cảnh báo.")]
        public Color timerWarnTextColor = new Color(1f, 0.18f, 0.18f, 1f);
        [Tooltip("Màu nền đỏ đậm của khung khi nhấp nháy (lớp phủ trên Pill).")]
        public Color timerWarnFillColor = new Color(0.62f, 0.04f, 0.06f, 0.95f);
        [Tooltip("Màu viền khung khi nhấp nháy 'sáng'.")]
        public Color timerWarnBorderColor = new Color(1f, 0.25f, 0.2f, 1f);
        [Tooltip("Độ dày viền (px canvas).")]
        public float timerWarnBorderSize = 7f;
        [Tooltip("Số lần nhấp nháy / giây (khung đỏ).")]
        public float timerBlinkHz = 2f;
        [Tooltip("Mỗi giây chữ số 'đập' phóng to tới hệ số này rồi thu về.")]
        public float timerPulseScale = 1.3f;
        public float timerPulseSeconds = 0.3f;

        [Header("Đồng hồ Speed Rush – khẩn cấp (≤ timerUrgentSeconds)")]
        public float timerUrgentSeconds = 3f;
        public float timerUrgentPulseScale = 1.45f;
        public float timerUrgentPulseSeconds = 0.2f;
        public float timerUrgentBlinkHz = 4f;

        [Header("Âm thanh")]
        [Tooltip("Số AudioSource trong pool SFX.")]
        public int sfxPoolSize = 12;
        [Tooltip("Thời gian crossfade nhạc khi đổi bài (giây, thời gian thật).")]
        public float musicCrossfadeSeconds = 1.0f;
        [Tooltip("Khi Tạm dừng/Hồi sinh: nhạc nhân hệ số này (0..1).")]
        [Range(0f, 1f)] public float pausedMusicFactor = 0.35f;
        public float pauseDuckSeconds = 0.25f;
        [Tooltip("Mỗi quả liên tiếp trong combo tăng pitch tiếng ăn quả thêm bấy nhiêu bán cung.")]
        public float comboPitchSemitones = 1f;
        [Tooltip("Trần pitch tiếng ăn quả theo combo (×).")]
        public float comboPitchMax = 2f;

        [Header("Squash & stretch (chỉ child Visual, không đụng collider)")]
        [Tooltip("Độ nén tối đa khi kéo ngắm hết lực (0.25 = cao 75%, rộng 125%).")]
        public float squashAimMax = 0.25f;
        [Tooltip("Độ kéo dài khi phóng (0.35 = cao 135%, hẹp 65%).")]
        public float squashLaunchStretch = 0.35f;
        [Tooltip("Độ bẹp khi đáp: nhẹ nhất (rơi chậm) → mạnh nhất (rơi ≥ squashLandRefSpeed).")]
        public float squashLandMin = 0.12f;
        public float squashLandMax = 0.4f;
        public float squashLandRefSpeed = 18f;
        [Tooltip("Độ bẹp khi dậm xuống chạm đất.")]
        public float squashDiveLand = 0.5f;
        [Tooltip("Lò xo đưa hình về dạng thường: tần số (rad/s) và hệ số tắt (0..1, nhỏ = nảy nhiều).")]
        public float squashSpringOmega = 22f;
        [Range(0.05f, 1f)] public float squashSpringDamping = 0.45f;

        [Header("Hit-stop (giây thời gian thật; không đụng đồng hồ Speed Rush)")]
        public float hitStopStompSeconds = 0.06f;
        public float hitStopDeathSeconds = 0.12f;
        [Tooltip("Time.timeScale trong lúc hit-stop (0 = đứng hình).")]
        [Range(0f, 0.5f)] public float hitStopTimeScale = 0f;

        [Header("Rung màn hình (trauma 0..1; offset = maxOffset × trauma²)")]
        public float shakeMaxOffset = 0.4f;
        public float shakeFrequency = 26f;
        [Tooltip("Trauma giảm bấy nhiêu mỗi giây.")]
        public float shakeDecayPerSecond = 2.4f;
        public float shakeStomp = 0.25f;
        public float shakeDive = 0.5f;
        public float shakeDeath = 0.8f;
        public float shakeBossSkill = 0.3f;
        [Tooltip("Đáp rất nhẹ: chỉ khi tốc độ rơi ≥ shakeHardLandSpeed.")]
        public float shakeHardLand = 0.15f;
        public float shakeHardLandSpeed = 16f;

        [Header("Hạt / bụi (số hạt gốc; nhân theo Chất lượng đồ hoạ)")]
        public int particlesLaunch = 6;
        public int particlesLand = 8;
        public int particlesDive = 18;
        public int particlesStomp = 12;
        public int particlesFruit = 10;
        public int particlesCoin = 5;
        public float particleLifetime = 0.45f;
        public float particleSpeed = 3.2f;
        public float particleSize = 0.16f;
        public float ringSeconds = 0.35f;
        public float ringRadiusDive = 1.7f;
        public float ringRadiusStomp = 1.1f;
        public Color dustColor = new Color(0.93f, 0.9f, 0.82f, 0.9f);
        public Color stompSmokeColor = new Color(0.7f, 0.55f, 0.95f, 0.9f);
        public Color starColor = new Color(1f, 0.92f, 0.35f, 1f);

        [Header("Chữ nổi điểm/combo")]
        public float floatRiseDistance = 140f;
        public float floatLifetime = 0.8f;
        [Tooltip("Lúc mới hiện chữ phóng tới hệ số này rồi thu về 1.")]
        public float floatPopScale = 1.35f;
        public float floatPopSeconds = 0.15f;

        [Header("Coin bay về HUD")]
        public float coinFlySeconds = 0.4f;
        public float coinFlySize = 64f;
        [Tooltip("Icon xu trên HUD nảy tới hệ số này khi coin tới.")]
        public float coinIconPunch = 1.3f;
        public float coinIconPunchSeconds = 0.18f;
        [Tooltip("Tối đa coin bay cùng lúc (nhặt dồn: coin thừa chỉ nảy icon).")]
        public int coinFlyMax = 10;

        [Header("Số xu HUD đếm lên (roll-up)")]
        [Tooltip("Chờ bấy nhiêu giây (≈ thời gian coin bay) rồi mới đếm; coin bay tới thì số chạy lên.")]
        public float coinRollDelaySeconds = 0.4f;
        public float coinRollSeconds = 0.35f;

        [Header("Chuyển cảnh (wipe thống nhất: Hub ↔ Game ↔ Tutorial + giữa các ải)")]
        [Tooltip("Mỗi chiều (đóng / mở) – tổng một lần chuyển ≈ 2 × giá trị này.")]
        public float wipeSeconds = 0.2f;
        public Color wipeColor = new Color(0.18f, 0.1f, 0.36f, 1f);
        public Color wipeEdgeColor = new Color(1f, 0.91f, 0.66f, 1f);
        [Tooltip("Dải viền kem ở mép tấm màn (px canvas).")]
        public float wipeEdgeSize = 28f;

        [Header("Chết: chớp trắng + vignette đỏ")]
        public Color deathFlashColor = new Color(1f, 1f, 1f, 0.8f);
        public float deathFlashSeconds = 0.14f;
        public Color deathVignetteColor = new Color(0.85f, 0.04f, 0.06f, 0.85f);
        public float deathVignetteSeconds = 0.7f;

        [Header("Khiên vỡ / hồi sinh")]
        public int particlesShieldShards = 14;
        public Color shieldShardColor = new Color(0.55f, 0.85f, 1f, 1f);
        public float shieldRingRadius = 1.6f;
        public Color reviveRingColor = new Color(1f, 0.95f, 0.6f, 1f);
        public float reviveRingRadius = 2.2f;
        public int particlesReviveBeam = 10;

        [Header("Portal: xoáy hạt + hút player")]
        public int portalSwirlDots = 8;
        public float portalSwirlRadius = 1.1f;
        [Tooltip("Độ/giây.")]
        public float portalSwirlSpeed = 160f;
        public float portalDotSize = 0.2f;
        public Color portalSwirlColor = new Color(0.75f, 0.6f, 1f, 1f);
        [Tooltip("Thời gian hình player bị hút vào tâm Portal và thu nhỏ.")]
        public float portalPullSeconds = 0.4f;
        public int particlesPortalBurst = 16;

        [Header("Chọn buff")]
        public float buffPickSeconds = 0.25f;
        [Tooltip("Thẻ được chọn phóng tới hệ số này; 2 thẻ còn lại mờ về buffDimAlpha.")]
        public float buffPickScale = 1.08f;
        [Range(0f, 1f)] public float buffDimAlpha = 0.3f;
        [Tooltip("Cửa hàng ở Cổng: thẻ không đủ coin mờ về alpha này và không bấm được.")]
        [Range(0f, 1f)] public float buffLockedAlpha = 0.45f;

        [Header("Sảnh (Hub)")]
        public int hubCloudCount = 4;
        [Tooltip("Đơn vị thế giới / giây.")]
        public float hubCloudSpeed = 0.35f;
        [Tooltip("Hệ số cỡ mây pixel-art (1 = 3.5 × 1.25 unit).")]
        public float hubCloudScale = 1f;
        [Range(0f, 1f)] public float hubCloudAlpha = 0.5f;
        [Tooltip("Dải cao độ mây theo tỉ lệ nửa chiều cao camera (0 = giữa màn, 1 = mép trên): nằm trên đầu nhân vật, dưới thanh trên cùng.")]
        public Vector2 hubCloudBand = new Vector2(0.55f, 0.8f);
        public int hubSparkleMax = 14;
        public float hubSparkleInterval = 0.3f;
        public float hubSparkleLifetime = 1.6f;
        public Color hubSparkleColor = new Color(1f, 0.95f, 0.7f, 0.9f);

        [Header("Chất lượng đồ hoạ (0 Thấp / 1 Vừa / 2 Cao)")]
        public int qualityLowFps = 30;
        public int qualityMediumFps = 60;
        public int qualityHighFps = 60;
        [Tooltip("Hệ số số hạt chính theo mức (Thấp còn tắt hạt phụ: sao, vòng sóng, xoáy Portal, mây/hạt sảnh).")]
        public float particleScaleLow = 0.25f;
        public float particleScaleMedium = 0.5f;
        public float particleScaleHigh = 1f;

        [Header("Quái đứng yên (Flower): nhún theo nhịp để nổi hơn hoa trang trí – chỉ đổi scale child Visual")]
        [Tooltip("Một nhịp nhún (giây).")]
        public float stationaryBobSeconds = 0.7f;
        [Tooltip("Biên độ: cao ×(1 + x), rộng ×(1 − x/2) – đáy (pivot) đứng yên.")]
        public float stationaryBobAmount = 0.14f;

        [Header("Tutorial: cảnh báo bẫy + hiệu ứng thế giới (TutorialWorldFx)")]
        public float tutorialWarnFps = 8f;
        [Tooltip("Cỡ hình cảnh báo so với bẫy (1 = vừa khít).")]
        public float tutorialWarnScale = 1.3f;
        [Tooltip("Thời gian hiện hiệu ứng ăn quả / chạm Cổng của Tutorial (giây).")]
        public float tutorialFxSeconds = 0.75f;
        [Tooltip("Chuyển bước Tutorial: thời gian mờ MỖI CHIỀU (giây, thời gian thật) của chữ trong dải, nền tối, vệt sáng bục đích và bàn tay.")]
        public float tutorialSwitchSeconds = 0.2f;
        [Tooltip("Bàn tay kéo chỉ hiện lại khi mèo đã đứng trên bục liên tục bấy nhiêu giây (thời gian thật).")]
        public float tutorialHandLandDelaySeconds = 0.15f;

        [Header("Thanh năng lượng HUD")]
        public Color energyFillColor = new Color(0.36f, 0.88f, 0.42f, 1f);
        [Tooltip("Màu thanh khi năng lượng thấp (≤ GameBalance.energyLowWarnRatio); nhấp nháy với màu thường.")]
        public Color energyLowColor = new Color(0.95f, 0.22f, 0.2f, 1f);
        public float energyLowBlinkHz = 3f;
        [Tooltip("Dòng \"Hết năng lượng\" (lần đầu cạn trong run) hiện bấy nhiêu giây.")]
        public float energyEmptyHintSeconds = 2.5f;

        [Header("Góc HUD dưới trái (thanh năng lượng + hàng buff) mờ khi mèo nằm sau")]
        [Range(0f, 1f)] public float hudCornerFadedAlpha = 0.3f;
        [Tooltip("Mèo rời đi bấy nhiêu giây thì góc HUD mới rõ lại (tránh nhấp nháy khi mèo đứng sát mép).")]
        public float hudCornerUnfadeDelay = 0.4f;
        [Tooltip("Tốc độ chuyển độ mờ (càng lớn càng nhanh).")]
        public float hudCornerFadeRate = 12f;

        [Header("Cảnh báo quái: dấu \"!\" khi vào khung, mũi tên mép cho quái bay")]
        [Tooltip("Dấu \"!\" hiện bấy nhiêu giây (bật ra rồi mờ đi). Mỗi con chỉ một lần.")]
        public float enemyAlertSeconds = 0.8f;
        [Tooltip("Lúc bật ra dấu \"!\" phóng tới hệ số này rồi thu về 1.")]
        public float enemyAlertPopScale = 1.4f;
        [Tooltip("Cỡ dấu \"!\" (unit thế giới).")]
        public float enemyAlertSize = 0.7f;
        [Tooltip("Quái phải vào trong khung ít nhất bấy nhiêu (tỉ lệ viewport) mới tính là \"vào khung\".")]
        [Range(0f, 0.3f)] public float enemyAlertViewportMargin = 0.05f;
        [Tooltip("Quái bay ngoài khung cách mép ≤ bấy nhiêu unit thì hiện mũi tên ở mép màn.")]
        public float enemyArrowLookAhead = 6f;
        [Tooltip("Tối đa số mũi tên cùng lúc (ưu tiên con gần nhất).")]
        public int enemyArrowMax = 3;
        public float enemyArrowBlinkHz = 3f;
        [Tooltip("Vùng đặt mũi tên (viewport): kẹp trong khung này để không lọt dưới hàng HUD trên cùng hay mép màn.")]
        public Rect enemyArrowSafeViewport = new Rect(0.08f, 0.1f, 0.84f, 0.68f);

        private static FeelConfig current;

        public static FeelConfig Current
        {
            get
            {
                if (current == null) current = Resources.Load<FeelConfig>(ResourceName);
                if (current == null)
                {
                    current = CreateInstance<FeelConfig>();
                    current.hideFlags = HideFlags.HideAndDontSave;
                }
                return current;
            }
        }
    }
}
