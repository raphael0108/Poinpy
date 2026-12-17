using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests.PlayMode
{
    public static class DeathProbe
    {
        private static readonly List<string> Entries = new List<string>();
        private static bool subscribed;

        public static void Start()
        {
            Entries.Clear();
            if (subscribed) return;
            GameEvents.PlayerDied += OnDied;
            subscribed = true;
        }

        public static void Stop()
        {
            if (!subscribed) return;
            GameEvents.PlayerDied -= OnDied;
            subscribed = false;
        }

        private static void OnDied(DeathCause cause)
        {
            var director = Object.FindObjectOfType<RunDirector>();
            var life = Object.FindObjectOfType<PlayerLife>();
            var boss = Object.FindObjectOfType<BossController>();
            var cam = Camera.main;
            var run = director != null ? director.Run : null;
            var gap = boss != null && life != null ? $"{boss.BottomY - boss.PlayerHeadY:0.00}u" : "(không có boss)";
            Entries.Add(
                $"cause={cause} (LastCause={(life != null ? life.LastCause.ToString() : "?")}) | ải={(run != null ? run.StageIndex + 1 : -1)}/{(run != null ? run.StageCount : -1)}" +
                $" loại={(run != null ? run.CurrentStageType.ToString() : "?")} biome={(run != null ? run.BiomeIndex : -1)} runSeed={(run != null ? run.Seed : -1)}" +
                $" stageSeed={(run != null ? run.CurrentStageSeed : -1)} | Screen={Screen.width}x{Screen.height}" +
                $" ortho={(cam != null ? cam.orthographicSize.ToString("0.00") : "?")} | đáyBoss→đầuMèo={gap}" +
                $" | Transitioning={(director != null && director.Transitioning)} | playerY={(life != null ? life.transform.position.y.ToString("0.00") : "?")}" +
                $" camY={(cam != null ? cam.transform.position.y.ToString("0.00") : "?")} | frame={Time.frameCount} t={Time.time:0.00}");
        }

        public static string Report() =>
            Entries.Count == 0 ? "\n[DeathProbe] không có sự kiện chết nào." : "\n[DeathProbe]\n  " + string.Join("\n  ", Entries);
    }
}
