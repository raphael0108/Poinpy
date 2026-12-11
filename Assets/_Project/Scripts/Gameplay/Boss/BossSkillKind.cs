namespace Poinpy.Gameplay
{
    /// <summary>Kiểu skill boss. Hành vi do <c>BossController</c>; số liệu ở <c>BossBalance</c>.</summary>
    public enum BossSkillKind
    {
        /// <summary>King_Slime: nhảy dậm tạo sóng.</summary>
        JumpSlamShockwave,
        /// <summary>King_Slime: đẻ slime con.</summary>
        SpawnMinions,
        /// <summary>Bat_King: lao xuống.</summary>
        DiveStrike,
        /// <summary>Bat_King: bắn đạn mưa.</summary>
        ProjectileRain,
        /// <summary>Lava_Golem: mưa thiên thạch.</summary>
        MeteorRain,
        /// <summary>Lava_Golem: cột lửa.</summary>
        FireColumn,
    }
}
