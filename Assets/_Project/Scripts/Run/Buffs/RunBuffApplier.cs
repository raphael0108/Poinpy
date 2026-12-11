using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Meta;

namespace Poinpy.Run
{
    /// <summary>
    /// Áp buff roguelike của run vào player đầu mỗi ải (và ngay khi chọn): độ cao phóng, số lượt tối đa, nam châm.
    /// Độ lớn lấy từ <see cref="RunBuffs"/> (= GameBalance). Mạng dự phòng/coin xử lý ở GameFlowController/RunSettlement.
    /// </summary>
    public sealed class RunBuffApplier
    {
        private readonly PlayerLauncher launcher;
        private readonly GameBalance balance;
        private readonly SkinLoadout skin;

        public RunBuffApplier(PlayerLauncher launcher, GameBalance balance, SkinLoadout skin = default)
        {
            this.launcher = launcher;
            this.balance = balance;
            this.skin = skin;
        }

        public void Apply(RunBuffs buffs)
        {
            launcher.MaxLaunchHeightBonus = buffs.LaunchHeightBonus;
            launcher.SkinLaunchHeightBonus = skin.LaunchHeightBonus;
            launcher.Charges.SetMax(buffs.MaxLaunches(balance.maxLaunches + skin.ExtraLaunches));

            var magnet = launcher.GetComponent<FruitMagnet>();
            if (buffs.MagnetRadius > 0f)
            {
                if (magnet == null) magnet = launcher.gameObject.AddComponent<FruitMagnet>();
                magnet.Configure(buffs.MagnetRadius, balance.roguelikeFruitMagnetPullSpeed);
            }
            else if (magnet != null)
            {
                magnet.Configure(0f, 0f);
            }
        }
    }
}
