using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests.PlayMode
{
    public sealed class TutorialResetProbe
    {
        private const int HistorySize = 12;

        private readonly TutorialDirector director;
        private readonly PlayerLife life;
        private readonly Rigidbody2D rb;
        private readonly Collider2D body;
        private readonly PlayerGroundSensor sensor;
        private readonly List<string> entries = new List<string>();
        private readonly Queue<string> history = new Queue<string>();
        private int seenResets;
        private int guardFrame = -1;
        private string guardTrace;

        public TutorialResetProbe(TutorialDirector director)
        {
            this.director = director;
            life = director.Life;
            rb = life.GetComponent<Rigidbody2D>();
            body = life.GetComponent<Collider2D>();
            sensor = life.GetComponent<PlayerGroundSensor>();
            seenResets = director.Safety.ResetCount;
            life.DeathGuard = new Guard(this, director.Safety);
            GameEvents.PlayerLanded += OnLanded;
            GameEvents.PlayerLaunched += OnLaunched;
            Initial = State();
        }

        public string Initial { get; }
        public IReadOnlyList<string> Entries => entries;

        public void Stop()
        {
            GameEvents.PlayerLanded -= OnLanded;
            GameEvents.PlayerLaunched -= OnLaunched;
            if (life != null && life.DeathGuard is Guard) life.DeathGuard = director.Safety;
        }

        public IEnumerator Watch()
        {
            while (director != null && !director.Finished)
            {
                Poll();
                yield return null;
            }
        }

        public void Poll()
        {
            var count = director.Safety.ResetCount;
            if (count == seenResets) return;
            seenResets = count;
            var source = guardFrame == Time.frameCount ? "PlayerLife.Die → guard\n" + guardTrace : "OnLanded (FellBelowStep) hoặc gọi thẳng Safety.TryBlock";
            entries.Add($"#{count} cause={director.Safety.LastCause} nguồn={source}\n  {State()}\n  gần đây:\n    {string.Join("\n    ", history)}");
        }

        private string State()
        {
            var cam = Camera.main;
            var step = director.Flow != null ? director.Flow.Current : null;
            var feet = body != null ? new Vector2(body.bounds.center.x, body.bounds.min.y) : (Vector2)life.transform.position;
            var start = TutorialZone.Find(TutorialChunkLibrary.ZoneStart);
            var baseY = start != null ? start.transform.position.y : 0f;
            return $"frame={Time.frameCount} t={Time.time:0.000} unscaled={Time.unscaledTime:0.000} bước={(step != null ? step.id.ToString() : "?")}({director.Flow?.Index}) " +
                   $"feet=({feet.x:0.000},{feet.y:0.000}) h={feet.y - baseY:0.000} pos={life.transform.position} v={(rb != null ? rb.velocity.ToString("0.00") : "?")} " +
                   $"sim={(rb != null && rb.simulated)} grounded={(sensor != null && sensor.IsGrounded)} invul={life.IsInvulnerable} " +
                   $"timeScale={Time.timeScale:0.###} fixedDt={Time.fixedDeltaTime:0.#####} capture={Time.captureFramerate} slowMo={TimeScaleService.SlowMo:0.###} " +
                   $"held={TimeScaleService.Held} paused={TimeScaleService.Paused} prompt={TimeScaleService.PromptActive} hitStop={TimeScaleService.HitStopActive} " +
                   $"freeze={director.AirFreezeActive} respawning={director.Respawning} resets={director.Safety.ResetCount} respawns={director.RespawnCount} " +
                   $"screen={Screen.width}x{Screen.height} cam={(cam != null ? cam.transform.position.ToString("0.00") + " ortho=" + cam.orthographicSize.ToString("0.00") : "null")} " +
                   $"aspectOverride={TutorialDirector.AspectOverride} gravity={Physics2D.gravity.y:0.00}";
        }

        private void Remember(string line)
        {
            history.Enqueue(line);
            while (history.Count > HistorySize) history.Dequeue();
        }

        private void OnLanded()
        {
            Poll();
            var feet = new Vector2(body.bounds.center.x, body.bounds.min.y);
            var step = director.Flow != null ? director.Flow.Current : null;
            Remember($"f{Time.frameCount} đáp {step?.id} feet=({feet.x:0.000},{feet.y:0.000}) v={rb.velocity:0.00}");
        }

        private void OnLaunched(bool fromGround)
        {
            Poll();
            var feet = new Vector2(body.bounds.center.x, body.bounds.min.y);
            var step = director.Flow != null ? director.Flow.Current : null;
            Remember($"f{Time.frameCount} phóng {(fromGround ? "đất" : "không")} {step?.id} feet=({feet.x:0.000},{feet.y:0.000}) v={rb.velocity:0.00} timeScale={Time.timeScale:0.###}");
        }

        public string Report() =>
            $"\n[ResetProbe] đầu test: {Initial}\n" +
            (entries.Count == 0 ? "[ResetProbe] không đặt lại lần nào." : "[ResetProbe]\n" + string.Join("\n", entries));

        private sealed class Guard : IDeathGuard
        {
            private readonly TutorialResetProbe probe;
            private readonly IDeathGuard inner;

            public Guard(TutorialResetProbe probe, IDeathGuard inner)
            {
                this.probe = probe;
                this.inner = inner;
            }

            public bool TryBlock(DeathCause cause)
            {
                probe.guardFrame = Time.frameCount;
                probe.guardTrace = System.Environment.StackTrace;
                var blocked = inner.TryBlock(cause);
                probe.Poll();
                return blocked;
            }
        }
    }
}
