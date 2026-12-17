using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Skill "làn dọc/xiên" của Bat_King (DiveStrike, ProjectileRain) và Lava_Golem (MeteorRain, FireColumn).
    /// Cùng khung Telegraph → Attack với King_Slime; luôn chừa ≥ <see cref="MinFreeLanes"/> làn trống (BossLanes).
    /// </summary>
    public partial class BossController
    {
        private const int MinFreeLanes = 2;
        private const int RainDropsPerLane = 3;
        private const float RainDropGap = 2.5f;
        private const float RainSize = 0.9f;
        private const float DiveHeight = 1.6f;
        private const float MeteorSize = 1.2f;
        private const float MeteorSideSpeed = 2.5f;
        private const float MeteorLineThickness = 0.35f;
        private const float ColumnHeight = 80f;
        private const float StrikeLifetime = 30f;
        private const float WarnBelowCamera = 1f;

        private enum StrikeShape { Lane, MeteorLine }

        private sealed class StrikeWarning
        {
            public SpriteRenderer Block;
            public StrikeShape Shape;
            public BossSkillKind Skill;
            public float X;
            public float Y;
            public float Vx;
            public float Width;
            public bool TracksPlayerX;
            public bool TracksPlayerY;
            public bool Locked;
        }

        private readonly List<StrikeWarning> strikeWarnings = new List<StrikeWarning>();
        private readonly List<BossStrike> strikes = new List<BossStrike>();

        private static bool IsStrikeSkill(BossSkillKind skill) =>
            skill == BossSkillKind.DiveStrike || skill == BossSkillKind.ProjectileRain
            || skill == BossSkillKind.MeteorRain || skill == BossSkillKind.FireColumn;

        private float InnerWidth => balance.chunkWidthCells;
        private float TopOfFall => BottomY - 0.2f;

        private void BeginStrikeTelegraph(BossSkillKind skill)
        {
            var centerX = cam.transform.position.x;
            var slots = BossLanes.SlotCount(InnerWidth, balance.bossLaneWidth);
            switch (skill)
            {
                case BossSkillKind.DiveStrike:
                    AddLane(skill, PlayerX(), balance.bossLaneWidth, new Color(0.7f, 0.3f, 1f, 0.3f), tracks: true);
                    break;
                case BossSkillKind.ProjectileRain:
                    foreach (var slot in PickLanes(Scaled(data.projectileCount, balance.bossMaxProjectiles), slots))
                        AddLane(skill, BossLanes.SlotCenterX(centerX, InnerWidth, balance.bossLaneWidth, slot), RainSize + 0.3f,
                            new Color(0.7f, 0.3f, 1f, 0.3f), tracks: false);
                    break;
                case BossSkillKind.FireColumn:
                    foreach (var slot in PickLanes(Scaled(data.columnCount, balance.bossMaxColumns), slots))
                        AddLane(skill, BossLanes.SlotCenterX(centerX, InnerWidth, balance.bossLaneWidth, slot), balance.bossLaneWidth,
                            new Color(1f, 0.45f, 0.1f, 0.3f), tracks: false);
                    break;
                case BossSkillKind.MeteorRain:
                    foreach (var slot in PickLanes(Scaled(data.projectileCount, balance.bossMaxProjectiles), slots))
                    {
                        var block = BossWarning.CreateBlock("StrikeWarning", transform.parent, new Color(1f, 0.35f, 0.1f, 0.3f), 18);
                        warnings.Add(block.gameObject);
                        strikeWarnings.Add(new StrikeWarning
                        {
                            Block = block, Shape = StrikeShape.MeteorLine, Skill = skill,
                            X = BossLanes.SlotCenterX(centerX, InnerWidth, balance.bossLaneWidth, slot),
                            Y = PlayerBandY(), Vx = Random.value < 0.5f ? -MeteorSideSpeed : MeteorSideSpeed, TracksPlayerY = true,
                        });
                    }
                    break;
            }
            UpdateStrikeWarnings();
        }

        private int Scaled(int baseCount, int cap) => BossLayout.Scale(baseCount, Progress, balance.bossIntensityBonus, cap);

        private static int[] PickLanes(int wanted, int slots) =>
            BossLanes.PickSlots(slots, BossLanes.PickCount(wanted, slots, MinFreeLanes), n => Random.Range(0, n));

        private float PlayerX() => playerCollider != null ? playerCollider.bounds.center.x : life.transform.position.x;

        private void AddLane(BossSkillKind skill, float x, float width, Color color, bool tracks)
        {
            var block = BossWarning.CreateBlock("StrikeWarning", transform.parent, color, 18);
            warnings.Add(block.gameObject);
            strikeWarnings.Add(new StrikeWarning
            {
                Block = block, Shape = StrikeShape.Lane, Skill = skill,
                X = BossLanes.ClampLaneX(x, cam.transform.position.x, InnerWidth, width), Width = width, TracksPlayerX = tracks,
            });
        }

        private void UpdateStrikeWarnings()
        {
            if (strikeWarnings.Count == 0) return;
            var camPos = cam.transform.position;
            var floorY = camPos.y - cam.orthographicSize - WarnBelowCamera;
            var topY = TopOfFall;
            foreach (var w in strikeWarnings)
            {
                if (w.Block == null) continue;
                if (!w.Locked)
                {
                    if (w.TracksPlayerX) w.X = BossLanes.ClampLaneX(PlayerX(), camPos.x, InnerWidth, w.Width);
                    if (w.TracksPlayerY) w.Y = PlayerBandY();
                    if (Brain.PhaseProgress >= StripLockProgress) w.Locked = true;
                }
                var t = w.Block.transform;
                if (w.Shape == StrikeShape.Lane)
                {
                    t.rotation = Quaternion.identity;
                    t.position = new Vector3(w.X, (topY + floorY) * 0.5f, 0f);
                    t.localScale = new Vector3(w.Width, Mathf.Max(0.1f, topY - floorY), 1f);
                }
                else
                {
                    var vy = Mathf.Max(0.1f, data.projectileSpeed);
                    var startX = BossLanes.MeteorStartX(w.X, w.Vx, vy, topY, w.Y);
                    var dir = new Vector2(w.Vx, -vy).normalized;
                    var length = (topY - floorY) / Mathf.Max(0.01f, -dir.y);
                    var start = new Vector2(startX, topY);
                    t.position = start + dir * (length * 0.5f);
                    t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    t.localScale = new Vector3(length, MeteorLineThickness, 1f);
                }
                var c = w.Block.color;
                c.a = w.Locked ? BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.45f, 0.8f)
                               : BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.2f, 0.4f);
                w.Block.color = c;
            }
        }

        private void StrikeAttack(BossSkillKind skill)
        {
            strikes.RemoveAll(s => s == null);
            var top = TopOfFall;
            foreach (var w in strikeWarnings.Where(w => w.Skill == skill).ToList())
            {
                switch (skill)
                {
                    case BossSkillKind.DiveStrike:
                        AddStrike(new Vector2(w.X, top - 0.5f), new Vector2(0f, -balance.bossDiveSpeed),
                            new Vector2(w.Width * 0.9f, DiveHeight), StrikeLifetime, new Color(0.75f, 0.35f, 1f, 0.95f), BossStrikeArtKind.Dive);
                        break;
                    case BossSkillKind.ProjectileRain:
                        for (var i = 0; i < RainDropsPerLane; i++)
                            AddStrike(new Vector2(w.X, top - 0.3f - i * RainDropGap), new Vector2(0f, -data.projectileSpeed),
                                new Vector2(RainSize, RainSize), StrikeLifetime, new Color(0.75f, 0.35f, 1f, 0.95f), BossStrikeArtKind.Rain);
                        break;
                    case BossSkillKind.FireColumn:
                        AddStrike(new Vector2(w.X, cam.transform.position.y), Vector2.zero,
                            new Vector2(w.Width * 0.9f, ColumnHeight), data.attackSeconds, new Color(1f, 0.5f, 0.1f, 0.9f), BossStrikeArtKind.FireColumn);
                        break;
                    case BossSkillKind.MeteorRain:
                        var vy = Mathf.Max(0.1f, data.projectileSpeed);
                        AddStrike(new Vector2(BossLanes.MeteorStartX(w.X, w.Vx, vy, top, w.Y), top - 0.3f), new Vector2(w.Vx, -vy),
                            new Vector2(MeteorSize, MeteorSize), StrikeLifetime, new Color(1f, 0.3f, 0.05f, 0.95f), BossStrikeArtKind.Meteor);
                        break;
                }
            }
        }

        private void AddStrike(Vector2 position, Vector2 velocity, Vector2 size, float lifetime, Color color, BossStrikeArtKind art) =>
            strikes.Add(BossStrike.Spawn(transform.parent, position, velocity, size, lifetime, cam, life, color, art));

        private void ClearStrikes()
        {
            foreach (var s in strikes) if (s != null) Destroy(s.gameObject);
            strikes.Clear();
        }
    }
}
