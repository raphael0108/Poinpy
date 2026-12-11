using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Trạng thái điểm của một ải: nối event gameplay vào <see cref="ComboTracker"/> / <see cref="ScoreCalculator"/>
    /// rồi phát <see cref="GameEvents.ScoreChanged"/>, <see cref="GameEvents.ComboChanged"/>,
    /// <see cref="GameEvents.StageCoinsChanged"/> cho HUD.
    /// </summary>
    public class StageSession : MonoBehaviour
    {
        [SerializeField] private Transform player;

        private float startY;
        private int carriedCoins;
        private double carriedScore;

        public ComboTracker Combo { get; private set; }
        /// <summary>Điểm của ải hiện tại.</summary>
        public ScoreCalculator Score { get; private set; }
        /// <summary>Coin nhặt trong ải hiện tại.</summary>
        public int Coins { get; private set; }
        public Transform PlayerTransform => player;

        /// <summary>Điểm hiển thị = tổng run (các ải đã qua + ải này).</summary>
        public int RunDisplayScore => (int)System.Math.Floor(carriedScore + Score.Total + 1e-6);
        public int RunCoins => carriedCoins + Coins;

        private void Awake()
        {
            var balance = GameContext.Balance;
            Combo = new ComboTracker(ComboRules.FromBalance(balance));
            Score = new ScoreCalculator(ScoreRules.FromBalance(balance));
        }

        private void Start()
        {
            if (player != null) startY = player.position.y;
            RaiseAll();
        }

        private void RaiseAll()
        {
            GameEvents.RaiseScoreChanged(RunDisplayScore);
            GameEvents.RaiseComboChanged(Combo.Count, Combo.Multiplier);
            GameEvents.RaiseStageCoinsChanged(RunCoins);
        }

        private void OnEnable()
        {
            Combo.Changed += GameEvents.RaiseComboChanged;
            GameEvents.PlayerLaunched += OnLaunched;
            GameEvents.PlayerLanded += OnComboBreak;
            GameEvents.PlayerRespawned += OnComboBreak;
            GameEvents.FruitCollected += OnFruit;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.CoinCollected += OnCoin;
        }

        private void OnDisable()
        {
            Combo.Changed -= GameEvents.RaiseComboChanged;
            GameEvents.PlayerLaunched -= OnLaunched;
            GameEvents.PlayerLanded -= OnComboBreak;
            GameEvents.PlayerRespawned -= OnComboBreak;
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.CoinCollected -= OnCoin;
        }

        private void Update()
        {
            if (player != null && Score.UpdateHeight(player.position.y - startY))
                GameEvents.RaiseScoreChanged(RunDisplayScore);
        }

        /// <summary>
        /// Ải mới: điểm/coin/combo ải về 0, độ cao tính lại từ vị trí player hiện tại.
        /// <paramref name="runCoins"/>/<paramref name="runScore"/> = tổng các ải đã qua (để HUD hiện tổng run).
        /// </summary>
        public void BeginStage(int runCoins = 0, double runScore = 0d)
        {
            var balance = GameContext.Balance;
            Combo.Reset();
            Score = new ScoreCalculator(ScoreRules.FromBalance(balance));
            Coins = 0;
            carriedCoins = runCoins;
            carriedScore = runScore;
            if (player != null) startY = player.position.y;
            RaiseAll();
        }

        private void OnLaunched(bool fromGround) => Combo.RegisterLaunch();

        private void OnComboBreak() => Combo.Reset();

        private void OnFruit(FruitType type, Vector3 position)
        {
            Score.AddFruit(Combo.Multiplier);
            GameEvents.RaiseScoreChanged(RunDisplayScore);
        }

        private void OnEnemyKilled(Vector3 position)
        {
            Score.AddEnemyKill(Combo.Multiplier);
            GameEvents.RaiseScoreChanged(RunDisplayScore);
        }

        private void OnCoin(Vector3 position)
        {
            Coins++;
            if (Score.AddFruitCoin() > 0d) GameEvents.RaiseScoreChanged(RunDisplayScore);
            GameEvents.RaiseStageCoinsChanged(RunCoins);
        }
    }
}
