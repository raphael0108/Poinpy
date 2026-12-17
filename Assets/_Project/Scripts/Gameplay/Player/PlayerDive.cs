using System;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerGroundSensor), typeof(PlayerLife))]
    public class PlayerDive : MonoBehaviour
    {
        private readonly DiveState state = new DiveState();
        private Rigidbody2D rb;
        private PlayerGroundSensor ground;
        private PlayerLife life;

        public bool IsDiving => state.IsDiving;
        public event Action DiveStarted;
        public event Action Impacted;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ground = GetComponent<PlayerGroundSensor>();
            life = GetComponent<PlayerLife>();
        }

        private void OnEnable()
        {
            ground.Landed += OnGroundLanded;
            life.Died += OnDied;
            life.Respawned += EndDive;
        }

        private void OnDisable()
        {
            ground.Landed -= OnGroundLanded;
            life.Died -= OnDied;
            life.Respawned -= EndDive;
            EndDive();
        }

        private void OnDied(DeathCause cause) => EndDive();

        private void OnGroundLanded()
        {
            if (state.IsDiving) Impacted?.Invoke();
            EndDive();
        }

        public bool TryDive()
        {
            if (!state.TryStart(ground.IsGrounded, life.IsDead)) return false;
            rb.velocity = DiveState.Velocity(Speed);
            DiveStarted?.Invoke();
            GameEvents.RaiseDiveStarted();
            return true;
        }

        public void EndDive() => state.End();

        private static float Speed
        {
            get
            {
                var balance = GameContext.Balance;
                return balance != null ? balance.diveSpeed : 25f;
            }
        }

        private void FixedUpdate()
        {
            if (state.IsDiving && rb.simulated) rb.velocity = DiveState.Velocity(Speed);
        }
    }
}
