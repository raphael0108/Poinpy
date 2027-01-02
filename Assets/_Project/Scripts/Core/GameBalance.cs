using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Poinpy.Core
{
    [CreateAssetMenu(menuName = "Poinpy/Game Balance", fileName = "GameBalance")]
    public class GameBalance : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/GameBalance.asset";

        [Header("Phóng")]
        [Tooltip("Tổng số lần phóng tối đa, GỒM cả cú phóng từ mặt đất. Skin Legendary +extraLaunches.")]
        [FormerlySerializedAs("maxAirLaunches")]
        public int maxLaunches = 2;
        [Tooltip("Độ cao đỉnh (units) khi phóng thẳng đứng với độ kéo tối đa (kéo hết tầm). Vận tốc v = sqrt(2·g·h), g = |Physics2D.gravity.y| × playerGravityScale. Dùng cho cả phóng trên không.")]
        public float maxLaunchHeight = 7f;
        [Tooltip("Độ cao đỉnh (units) khi phóng thẳng đứng với độ kéo nhỏ nhất còn hợp lệ (= minDragDistance).")]
        public float minLaunchHeight = 1.5f;
        [Tooltip("Khoảng kéo tối đa, units (khởi đầu từ code cũ). Kéo từ minDragDistance → maxDragDistance nội suy tuyến tính minLaunchHeight → maxLaunchHeight.")]
        public float maxDragDistance = 3f;
        [Tooltip("Time.timeScale khi đang ngắm (khởi đầu từ code cũ).")]
        public float aimSlowMoScale = 0.2f;
        [Tooltip("Dẫm đầu quái hồi bao nhiêu lần phóng, không vượt tối đa; không reset combo. Ăn quả KHÔNG hồi lượt.")]
        public int launchRefillOnKill = 1;
        [Tooltip("Đáp đất/platform chỉ tính khi pháp tuyến tiếp xúc normal.y ≥ ngưỡng này và vận tốc dọc ≤ 0.")]
        public float landingNormalThreshold = 0.5f;
        [Tooltip("Đáp chỉ tính khi player đang rơi: vận tốc dọc ≤ giá trị này (u/s; dương nhỏ để bù sai số solver khi đứng yên).")]
        public float landingMaxVerticalSpeed = 0.05f;
        [Tooltip("Đáy collider player phải ≥ mặt tiếp xúc − sai số này (units); chặn tính là đáp khi đang ở giữa thân platform lúc bay xuyên.")]
        public float landingSurfaceTolerance = 0.05f;
        [Header("Đáp khi nằm yên & cứu kẹt")]
        [Tooltip("Đáp khi nằm yên (kể cả tiếp xúc ở góc): tốc độ tối đa (u/s) coi là đứng yên.")]
        public float restLandingMaxSpeed = 0.1f;
        [Tooltip("Đứng yên + Ground ngay dưới chân liên tục ≥ N giây thì tính là đáp (hồi đầy lượt + reset combo).")]
        public float restLandingSeconds = 0.1f;
        [Tooltip("Khoảng dò Ground dưới đáy collider (units) cho nhận đáp khi nằm yên.")]
        public float restProbeDistance = 0.08f;
        [Tooltip("Cứu kẹt: hết lượt phóng, không đáp được, tốc độ < ngưỡng này (u/s) liên tục đủ thời gian → cho lượt cứu hộ.")]
        public float rescueMaxSpeed = 0.15f;
        [Tooltip("Cứu kẹt: số giây kẹt liên tục trước khi cấp lượt cứu hộ.")]
        public float rescueIdleSeconds = 0.75f;
        [Tooltip("Cứu kẹt: số lượt phóng cấp mỗi lần.")]
        public int rescueCharges = 1;

        [Tooltip("Nảy tường: vận tốc ngang mới = −vận tốc ngang cũ × hệ số này; vận tốc dọc giữ nguyên.")]
        public float wallBounceFactor = 0.6f;
        [Tooltip("Pháp tuyến va chạm y > ngưỡng = đáp từ trên → quái chết.")]
        public float stompNormalThreshold = 0.5f;
        [Tooltip("Vận tốc nảy lên sau khi diệt quái (khởi đầu từ code cũ).")]
        public float stompBounceVelocity = 6f;
        [Tooltip("Phóng từ mặt đất có trừ 1 lượt không? true = mọi cú phóng đều tốn lượt, tổng = maxLaunches.")]
        public bool groundLaunchConsumesCharge = true;
        [Tooltip("Kéo ngắn hơn khoảng này (units) khi thả = không phóng; nếu thả nhanh thì là Dậm xuống. Giá trị khởi đầu.")]
        public float minDragDistance = 0.3f;

        [Header("Năng lượng (quả nạp, mỗi cú phóng tiêu)")]
        [Tooltip("Năng lượng tối đa (thanh HUD).")]
        public int energyMax = 100;
        [Tooltip("Mỗi cú phóng (đất hoặc trên không) tiêu bấy nhiêu năng lượng.")]
        public int energyCostPerLaunch = 15;
        [Tooltip("Ăn 1 quả nạp bấy nhiêu năng lượng.")]
        public int energyPerFruit = 20;
        [Tooltip("Chạm checkpoint nạp bấy nhiêu năng lượng.")]
        public int energyPerCheckpoint = 25;
        [Tooltip("Đầu mỗi ải nạp đầy năng lượng.")]
        public bool energyRefillOnStageStart = true;
        [Tooltip("Không đủ năng lượng cho 1 cú phóng thì độ cao tối đa của cú phóng × hệ số này (sàn minLaunchHeight). Không khoá phóng.")]
        [Range(0f, 1f)] public float energyLowHeightFactor = 0.5f;
        [Tooltip("Hồi sinh: nạp năng lượng tới ít nhất tỷ lệ này của energyMax.")]
        [Range(0f, 1f)] public float energyRespawnMinRatio = 0.5f;
        [Tooltip("HUD: năng lượng ≤ tỷ lệ này của energyMax thì thanh đỏ nhấp nháy.")]
        [Range(0f, 1f)] public float energyLowWarnRatio = 0.2f;
        [Tooltip("Chỉ dùng cho test ngân sách năng lượng: độ cao leo trung bình mỗi cú phóng (units).")]
        public float energyExpectedClimbPerLaunch = 3.5f;
        [Tooltip("Chỉ dùng cho test ngân sách năng lượng: tỷ lệ quả người chơi nhặt được.")]
        [Range(0f, 1f)] public float energyExpectedFruitPickupRatio = 0.5f;

        [Header("Dậm xuống")]
        [Tooltip("Chạm rồi thả trong ≤ N giây (thời gian thật) với độ kéo < minDragDistance = Dậm xuống.")]
        public float tapMaxDuration = 0.2f;
        [Tooltip("Vận tốc rơi khi dậm (u/s), giữ cố định tới khi chạm đất/quái (khởi đầu từ slamForce code cũ).")]
        public float diveSpeed = 25f;

        [Header("Vật lý Player (khởi đầu từ prefab Player_P1 cũ)")]
        public float playerGravityScale = 1f;
        public float playerMass = 1f;

        [Header("Đường ngắm (khởi đầu từ code cũ)")]
        public int trajectoryPoints = 15;
        [Tooltip("Bước thời gian giữa 2 điểm đường ngắm, giây mô phỏng.")]
        public float trajectoryTimeStep = 0.05f;

        [Header("Đặt item")]
        [Tooltip("Quả / Fruit Coin phải cách ô Ground (và Wall) ít nhất N ô theo cả chiều ngang lẫn dọc.")]
        public int itemClearance = 1;

        [Header("Quái / Camera (giá trị khởi đầu)")]
        [Tooltip("Tốc độ đi tuần của Slime, units/s.")]
        public float slimeMoveSpeed = 1f;
        [Tooltip("Orthographic size camera Hub (nửa chiều cao màn hình, units). Camera ải Solo tính tự động từ levelWidth.")]
        public float cameraOrthoSize = 9f;
        [Tooltip("Bề rộng màn chơi Solo tính cả 2 tường (units). Phải khớp builder Game Scene (tường x −6..6 = 12).")]
        public float levelWidth = 12f;
        [Tooltip("Lề thêm tổng cộng vào bề rộng nhìn thấy (units). Camera ải Solo: orthographicSize = ((levelWidth + cameraWidthMargin) / 2) / aspect, aspect = width / height màn hình; X cố định giữa màn chơi, chỉ theo player theo Y.")]
        public float cameraWidthMargin = 0.4f;

        [Header("Combo")]
        [Tooltip("Hệ số khi combo dưới comboStartLaunches (0–4 lần: ×1.0).")]
        public float comboBaseMultiplier = 1f;
        public int comboStartLaunches = 5;
        public float comboStartMultiplier = 1.5f;
        public int comboMaxLaunches = 10;
        public float comboMaxMultiplier = 2f;

        [Header("Điểm")]
        public int fruitPoints = 10;
        public int enemyKillPoints = 25;
        [Tooltip("Fruit Coin nhặt được không cộng điểm.")]
        public int fruitCoinPoints = 0;
        [Tooltip("Điểm / 1 unit độ cao cao nhất mới đạt, không nhân combo.")]
        public float heightPointsPerUnit = 1f;

        [Header("Ải")]
        public int stagesPerRun = 4;
        [Tooltip("Độ cao tới Portal + tỷ lệ spawn % quả/quái/bẫy (khởi đầu từ LevelConfig cũ) + % ô Slot thành coin + % quả Slot bị bỏ.")]
        public StageBalance[] stages =
        {
            new StageBalance(StageType.SpeedRush, 150f, 100f, 0f, 0f, 16f, 45f),
            new StageBalance(StageType.Survival, 250f, 20f, 52f, 28f, 0f, 30f, 100f),
            new StageBalance(StageType.Hybrid, 250f, 44f, 31f, 25f, 6f, 30f, 100f),
            new StageBalance(StageType.Boss, 150f, 40f, 30f, 30f, 5f, 30f, 100f),
        };
        [Tooltip("Khoảng cách dọc giữa các lần spawn, units (khởi đầu từ code cũ).")]
        public float spawnIntervalY = 5f;
        [Tooltip("Các loại ải có đồng hồ đếm ngược (StageTimerRules). Mặc định chỉ ải 3 (Hybrid).")]
        public StageType[] timedStages = { StageType.Hybrid };
        [Tooltip("Thời gian (giây) của ải có đồng hồ.")]
        [FormerlySerializedAs("speedRushTimeLimit")]
        public float stageTimeLimitSeconds = 90f;
        [Tooltip("Hết giờ, xem quảng cáo = +N giây.")]
        [FormerlySerializedAs("speedRushReviveBonusSeconds")]
        public float timerReviveBonusSeconds = 15f;
        public float checkpointSpacing = 50f;

        [Header("Boss bất tử")]
        [Tooltip("Bề rộng boss = tỷ lệ × bề ngang giữa hai tường (levelWidth).")]
        public float bossWidthRatio = 0.55f;
        [Tooltip("Phần trên cùng của khung nhìn (tỷ lệ chiều cao) dành cho hàng HUD; boss treo ngay dưới.")]
        public float bossHudReserveRatio = 0.12f;
        [Tooltip("Khoảng từ Portal tới đáy boss ở đỉnh ải Boss (u) – Portal không bị che và còn chạm được.")]
        public float bossPortalClearance = 4f;
        [Tooltip("Vị trí dọc của player trên màn ở ải Boss (0 = đáy, 1 = đỉnh): thấp hơn mặc định để xa thân boss.")]
        public float bossPlayerScreenY = 0.38f;
        [Tooltip("Biên độ đung đưa ngang (0..1 của khoảng trống hai bên boss).")]
        public float bossSwayRange = 0.8f;
        [Tooltip("Tốc độ đung đưa (rad/s).")]
        public float bossSwaySpeed = 0.6f;
        [Tooltip("Skill dày thêm tối đa +N% (0.25 = +25%) khi player lên tới Portal.")]
        public float bossIntensityBonus = 0.25f;
        [Tooltip("Trần số dải sóng dậm mỗi lần (kể cả khi đã cộng bossIntensityBonus).")]
        public int bossMaxShockwaveRows = 2;
        [Tooltip("Trần số slime con cùng lúc trên màn.")]
        public int bossMaxMinions = 2;
        [Tooltip("Đáy boss luôn cao hơn đỉnh đầu player ít nhất N units; player leo nhanh hơn camera thì boss + camera bị đẩy lên ngay.")]
        public float bossMinPlayerGap = 6f;
        [Tooltip("Khi đung đưa, mép boss cách mép trong tường ít nhất N units.")]
        public float bossWallMargin = 0.5f;
        [Tooltip("Bề rộng một làn dọc của skill Bat_King/Lava_Golem (u); lòng màn chia thành các làn này, luôn chừa ≥ 2 làn trống.")]
        public float bossLaneWidth = 1.6f;
        [Tooltip("Trần số làn đạn mưa / thiên thạch mỗi đợt (kể cả khi đã cộng bossIntensityBonus).")]
        public int bossMaxProjectiles = 4;
        [Tooltip("Trần số cột lửa mỗi đợt.")]
        public int bossMaxColumns = 3;
        [Tooltip("Tốc độ cú lao xuống của Bat_King (u/s).")]
        public float bossDiveSpeed = 14f;

        [Header("Hồi sinh")]
        public float reviveCountdownSeconds = 5f;
        public float reviveInvulnerableSeconds = 2f;
        [Tooltip("Số lần hồi sinh bằng quảng cáo cho CẢ run. Gồm cả +15s hết giờ Speed Rush.")]
        [UnityEngine.Serialization.FormerlySerializedAs("adRevivesPerStage")]
        public int adRevivesPerRun = 1;
        [Tooltip("Độ mờ nền đen bảng hồi sinh, kẹp trong [Min, Max] (50–70%).")]
        [Range(0f, 1f)] public float reviveOverlayAlpha = 0.6f;
        [Range(0f, 1f)] public float reviveOverlayAlphaMin = 0.5f;
        [Range(0f, 1f)] public float reviveOverlayAlphaMax = 0.7f;
        [Tooltip("Khiên chặn được rơi vực? (giả định: không).")]
        public bool shieldBlocksFall = false;
        [Tooltip("Bất tử (nhấp nháy) sau khi khiên vỡ, giây.")]
        public float shieldBreakInvulnerableSeconds = 1f;
        [Tooltip("Vận tốc dọc nảy lên khi khiên vỡ, u/s.")]
        public float shieldBreakBounceVelocity = 6f;

        [Header("Kinh tế")]
        public int pointsPerFruitCoin = 100;
        public float fullRunCoinMultiplier = 2f;
        public int badgesPerFullRun = 1;
        [Tooltip("Thua giữa chừng giữ bao nhiêu % coin đã nhặt (100%).")]
        public float lossCoinKeepRatio = 1f;

        [Header("Gacha")]
        public int singlePullCost = 500;
        public int tenPullCost = 4500;
        public int tenPullCount = 10;
        [Tooltip("Tỷ lệ % theo độ hiếm, tổng phải = 100.")]
        public RarityValues gachaRates = new RarityValues(70f, 20f, 9f, 1f);
        [Tooltip("Chắc chắn Legendary ở lượt thứ N kể từ Legendary gần nhất.")]
        public int pityPulls = 50;
        [Tooltip("Hoàn khi trùng skin, tính trên giá thực trả mỗi lượt (250 / 225).")]
        public float duplicateRefundRatio = 0.5f;

        [Header("Shop")]
        public RarityValues shopPrices = new RarityValues(2000f, 4000f, 7000f, 10000f);

        [Header("Skin")]
        public string defaultSkinId = "Classic_Cat";
        public SkinRarityBuff[] skinBuffs =
        {
            new SkinRarityBuff(Rarity.Common, 0f, 0f, 0, 0),
            new SkinRarityBuff(Rarity.Rare, 0.05f, 0f, 0, 0),
            new SkinRarityBuff(Rarity.Epic, 0.05f, 0.05f, 0, 0),
            new SkinRarityBuff(Rarity.Legendary, 0.10f, 0f, 1, 1),
        };
        public SkinRarityEntry[] skinRarities =
        {
            new SkinRarityEntry("Classic_Cat", Rarity.Common),
            new SkinRarityEntry("Panda_Poinpy", Rarity.Common),
            new SkinRarityEntry("Dino_Poinpy", Rarity.Common),
            new SkinRarityEntry("Sakura_Cat", Rarity.Rare),
            new SkinRarityEntry("Angel_Poinpy", Rarity.Rare),
            new SkinRarityEntry("Galaxy_Cat", Rarity.Epic),
            new SkinRarityEntry("Devil_Poinpy", Rarity.Epic),
            new SkinRarityEntry("Golden_King", Rarity.Legendary),
        };

        [Header("Buff roguelike")]
        [Tooltip("+units maxLaunchHeight mỗi lần chọn, cộng dồn. Độ cao hiệu dụng = (maxLaunchHeight + bonus) × (1 + buff skin).")]
        public float roguelikeLaunchHeightBonus = 1f;
        [Tooltip("Bán kính trường hút quả + Fruit Coin, units; chọn trùng không tăng.")]
        public float roguelikeFruitMagnetRadius = 2.5f;
        [Tooltip("Tốc độ quả/Fruit Coin bay về player khi trong trường hút, units/s.")]
        public float roguelikeFruitMagnetPullSpeed = 10f;
        [Tooltip("+lượt phóng mỗi lần chọn.")]
        public int roguelikeExtraLaunches = 1;
        [Tooltip("Tổng lượt phóng cộng thêm tối đa từ buff trong một run.")]
        public int roguelikeExtraLaunchesCap = 2;
        [Tooltip("+% coin cuối run mỗi lần chọn, cộng dồn; chỉ áp khi thắng.")]
        public float roguelikeCoinBonus = 0.20f;
        [Tooltip("+% phạm vi dây Co-op (tạm).")]
        public float roguelikeRopeRangeBonus = 0.20f;
        [Tooltip("Số mạng dự phòng mỗi lần chọn buff.")]
        public int roguelikeExtraLifeCount = 1;
        public int buffChoicesPerStage = 3;
        public bool roguelikeBuffsStack = true;

        [Header("Cửa hàng buff ở Cổng (mua bằng coin nhặt trong run)")]
        [Tooltip("Giá gốc theo BuffEffect (chỉ số = giá trị enum): LaunchHeight, FruitMagnet, ExtraLife, ExtraLaunch, CoinBonus, RopeRange.")]
        public int[] buffPrices = { 4, 3, 6, 5, 2, 4 };
        [Tooltip("Mỗi lần đã sở hữu buff đó thì giá +bấy nhiêu coin.")]
        public int buffPriceIncreasePerOwned = 1;
        [Tooltip("Dậm chết 1 quái (ngoài tutorial) rơi ra bấy nhiêu coin, tự cộng vào coin trong run.")]
        public int coinPerStomp = 1;
        [Tooltip("Chỉ dùng cho test ngân sách coin: tỷ lệ coin người chơi lấy được (coin rải + coin dậm quái).")]
        [Range(0f, 1f)] public float coinExpectedPickupRatio = 0.6f;

        [Header("Sinh màn theo chunk (giá trị khởi đầu)")]
        [Tooltip("Bề rộng lòng màn (ô) giữa hai tường. Phải = levelWidth − 2.")]
        public int chunkWidthCells = 10;
        [Tooltip("Khoảng cách dọc tối đa (units) giữa hai mặt đáp liên tiếp; phải < maxLaunchHeight để luôn leo được bằng 1 cú phóng.")]
        public float maxPlatformGap = 5f;
        [Tooltip("Cứ mỗi N units độ cao phải có ít nhất 1 chunk cần nảy tường.")]
        public float wallBounceEveryHeight = 60f;
        [Tooltip("Mỗi đoạn platform luôn còn ≥ N ô trống để đáp (không bị bẫy/quái chiếm hết).")]
        public int safeLandingCells = 3;
        [Tooltip("Vùng an toàn đầu ải (units, tính từ chân điểm xuất phát lên): không sinh bẫy đứng yên, bẫy di chuyển hay quái – chỉ quả/coin. Áp cho cả marker đặt sẵn lẫn ô Slot; Tutorial không dùng.")]
        public float safeStartHeight = 8f;
        [Tooltip("Phần bẫy là chướng ngại di động (0–1) theo loại ải (không đặt trong StageBalance để asset cũ không mất giá trị).")]
        public StageHazardSplit[] hazardSplits =
        {
            new StageHazardSplit(StageType.SpeedRush, 0f),
            new StageHazardSplit(StageType.Survival, 0.5f),
            new StageHazardSplit(StageType.Hybrid, 0.3f),
            new StageHazardSplit(StageType.Boss, 0.3f),
        };
        [Tooltip("Tốc độ chướng ngại di động, units/s.")]
        public float movingHazardSpeed = 1.5f;
        [Tooltip("Quãng di chuyển mặc định (ô, mỗi phía) của chướng ngại di động sinh từ slot.")]
        public int movingHazardTravelCells = 2;
        [Tooltip("Thời gian fade đen/sáng khi chuyển ải (giây).")]
        public float stageFadeSeconds = 0.35f;

        [Header("Rơi vực theo camera (giá trị khởi đầu)")]
        [Tooltip("Lề dưới đáy khung camera (units), tính từ CHÂN player: chân thấp hơn mép dưới - lề = rơi vực (dương = cho lọt thêm). Camera chỉ đi lên.")]
        public float cameraFallMargin = 0f;

        [Header("Quái bay / HUD Speed Rush (giá trị khởi đầu)")]
        public float flyerSpeed = 1.2f;
        public float flyerWaveAmplitude = 0.5f;
        [Header("Quái mới (giá trị khởi đầu)")]
        [Tooltip("Bird (Băng Tuyết): bay ngang nhanh hơn Bat (flyerSpeed) nhưng lượn nông hơn.")]
        public float birdSpeed = 1.8f;
        public float birdWaveAmplitude = 0.35f;
        [Tooltip("Flower (Khu Vườn) đứng yên chặn đường: đoạn platform có Flower phải còn thêm ngần này ô trống ngoài safeLandingCells.")]
        public int stationaryExtraLandingCells = 1;
        [Tooltip("Đồng hồ ải đổi màu cảnh báo khi còn ≤ N giây.")]
        [FormerlySerializedAs("speedRushWarningSeconds")]
        public float timerWarningSeconds = 10f;

        [Header("Boss – theo bossId")]
        public BossBalance[] bosses =
        {
            new BossBalance("King_Slime"),
            new BossBalance("Bat_King"),
            new BossBalance("Lava_Golem"),
        };

        [Header("Run / Biome")]
        [Tooltip("Không chọn lại biome của run liền trước khi đã mở ≥ N biome.")]
        public int noRepeatBiomeMinUnlocked = 2;

        [Header("Tutorial / FTUE (tham số UX; lưu trong GameBalance.asset qua menu Poinpy/Build/Apply Tutorial Balance)")]
        [Tooltip("Thời gian tối thiểu hiện chữ trước khi bước được hoàn thành.")]
        public float tutorialMinStepSeconds = 1f;
        [Tooltip("Thẻ ghi chú (Trái cây, Combo): tự chuyển bước sau bấy nhiêu giây (hoặc chạm thẻ).")]
        public float tutorialNoteSeconds = 2.5f;
        [Tooltip("Thẻ ghi chú hết giờ / được chạm khi mèo đang bay: chờ mèo đáp mới chuyển bước, tối đa thêm bấy nhiêu giây.")]
        public float tutorialNoteLandWaitSeconds = 3f;
        [Tooltip("Slow-mo khi khung dừng hướng dẫn.")]
        public float tutorialPromptTimeScale = 0.05f;
        [Tooltip("Bước Dậm xuống: slow-mo nhẹ khi player đang trên không để kịp chạm.")]
        public float tutorialDiveSlowMoScale = 0.45f;
        [Tooltip("Bước Dậm xuống: chỉ hiện gợi ý chạm khi đang bay và tốc độ bay LÊN ≤ giá trị này (gần đỉnh quỹ đạo / đang rơi).")]
        public float tutorialDiveHintMaxRiseSpeed = 3f;
        [Tooltip("Bước Dậm xuống: slow-mo khi mèo gần đỉnh VÀ đang ở phía trên bục đích (dậm lúc này là rơi trúng bục).")]
        public float tutorialDiveGoalSlowMoScale = 0.25f;
        [Tooltip("Bước Dậm xuống: slow-mo chậm nhất được phép khi khoảng dậm trúng bục quá ngắn.")]
        public float tutorialDiveGoalMinSlowMoScale = 0.1f;
        [Tooltip("Bước Dậm xuống: vòng chạm phía trên bục đích phải hiện ít nhất bấy nhiêu giây THỰC.")]
        public float tutorialDiveGoalRingRealSeconds = 0.8f;
        public float tutorialRespawnInvulnerableSeconds = 1f;
        [Tooltip("Tutorial: chạm bẫy/quái/rơi thì KHÔNG chết – chớp tối nhanh rồi đặt lại đầu bước (giây mỗi chiều).")]
        public float tutorialResetFadeSeconds = 0.15f;
        [Tooltip("Bước 2 (Lên cao hơn): sau cú phóng từ mặt đất, khi tốc độ bay LÊN ≤ giá trị này (u/s, gần đỉnh) thì DỪNG HẲN game chờ kéo lần nữa.")]
        public float tutorialAirFreezeRiseSpeed = 1f;
        [Tooltip("Bước 2: chân phải cao hơn bục xuất phát ít nhất N units mới dừng (tránh dừng ngay khi vừa rời bục).")]
        public float tutorialAirFreezeMinFeetAboveStart = 1f;
        [Tooltip("Khung dừng cảnh báo bẫy (bước Né bẫy).")]
        public float tutorialHazardWarnSeconds = 0f;
        [Tooltip("Khung hướng dẫn đổi chỗ (trên/dưới) để né player: tối thiểu bấy nhiêu giây giữa hai lần đổi.")]
        public float tutorialPanelSwitchSeconds = 1f;
        [Tooltip("Màn kết \"Bạn đã sẵn sàng!\": tự chuyển sau bấy nhiêu giây (hoặc chạm).")]
        public float tutorialReadySeconds = 2f;
        [Tooltip("Bước Nảy tường: đáp lên bục đích mà chưa nảy tường thì hiện dòng nhắc bấy nhiêu giây (mèo ở yên trên bục, không đặt lại).")]
        public float tutorialGoalEarlyHintSeconds = 3f;
        [Tooltip("Bước Cổng: mọi buff giá bấy nhiêu coin (tutorial có đúng 2 coin). Thiếu coin thì 1 thẻ được miễn phí để luôn qua được.")]
        public int tutorialBuffPrice = 2;

        [Header("Dòng mục tiêu đầu ải (tham số UX; lưu trong GameBalance.asset qua menu Poinpy/Build/Apply Tutorial Balance)")]
        [Tooltip("Banner giữ nguyên bấy nhiêu giây rồi mờ dần.")]
        public float stageGoalHoldSeconds = 2.5f;
        [Tooltip("Thời gian mờ dần của banner mục tiêu.")]
        public float stageGoalFadeSeconds = 0.6f;

        [Header("Co-op")]
        public float teamRescueBonusPerSave = 0.1f;
        public float teamMultiplierCap = 1.5f;
        [Tooltip("Chỉ thua khi cả hai cùng rơi (mặc định).")]
        public bool coopLoseOnlyWhenBothFall = true;

        public float GetMovingHazardShare(StageType type)
        {
            if (hazardSplits != null)
            {
                foreach (var split in hazardSplits)
                {
                    if (split != null && split.type == type) return Mathf.Clamp01(split.movingShare);
                }
            }
            return 0f;
        }

        public BossBalance GetBoss(string bossId)
        {
            if (bosses != null)
            {
                foreach (var boss in bosses)
                {
                    if (boss != null && boss.bossId == bossId) return boss;
                }
            }
            throw new ArgumentException($"GameBalance thiếu số liệu boss {bossId}", nameof(bossId));
        }

        public StageBalance GetStage(StageType type)
        {
            foreach (var stage in stages)
            {
                if (stage != null && stage.type == type) return stage;
            }
            throw new ArgumentException($"GameBalance thiếu cấu hình ải {type}", nameof(type));
        }

        public int MaxLaunchesFor(Rarity rarity) => maxLaunches + GetSkinBuff(rarity).extraLaunches;

        public SkinRarityBuff GetSkinBuff(Rarity rarity)
        {
            foreach (var buff in skinBuffs)
            {
                if (buff != null && buff.rarity == rarity) return buff;
            }
            throw new ArgumentException($"GameBalance thiếu buff skin {rarity}", nameof(rarity));
        }

        public bool TryGetSkinRarity(string skinId, out Rarity rarity)
        {
            foreach (var entry in skinRarities)
            {
                if (entry != null && entry.skinId == skinId)
                {
                    rarity = entry.rarity;
                    return true;
                }
            }
            rarity = Rarity.Common;
            return false;
        }

        private void OnValidate()
        {
            if (gachaRates != null && Mathf.Abs(gachaRates.Sum - 100f) > 0.001f)
                Debug.LogWarning($"[GameBalance] Tổng tỷ lệ gacha = {gachaRates.Sum}, phải = 100.", this);

            if (Mathf.Abs(chunkWidthCells + 2 - levelWidth) > 0.001f)
                Debug.LogWarning($"[GameBalance] chunkWidthCells ({chunkWidthCells}) + 2 tường phải = levelWidth ({levelWidth}).", this);
            if (maxPlatformGap >= maxLaunchHeight)
                Debug.LogWarning($"[GameBalance] maxPlatformGap ({maxPlatformGap}) phải < maxLaunchHeight ({maxLaunchHeight}) để luôn leo được.", this);

            if (stages == null) return;
            foreach (var stage in stages)
            {
                if (stage != null && Mathf.Abs(stage.RateSum - 100f) > 0.001f)
                    Debug.LogWarning($"[GameBalance] Tỷ lệ spawn ải {stage.type} = {stage.RateSum}, phải = 100.", this);
            }
        }
    }
}
