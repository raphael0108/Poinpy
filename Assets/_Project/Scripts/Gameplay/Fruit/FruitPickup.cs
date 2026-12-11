using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Quả (trigger): chỉ cộng điểm, KHÔNG hồi lượt phóng, qua <see cref="GameEvents.FruitCollected"/>, nhấp nhô nhẹ.</summary>
    public class FruitPickup : MonoBehaviour, IMagnetic
    {
        [SerializeField] private FruitType type;
        [SerializeField] private float bobAmplitude = 0.1f;
        [SerializeField] private float bobSpeed = 2f;

        private Vector3 basePosition;
        private float phase;
        private bool collected;

        public Vector3 Position => transform.position;

        /// <summary>Bị nam châm hút: dời cả điểm gốc để dao động nhấp nhô đi theo.</summary>
        public void PullTo(Vector3 position)
        {
            basePosition += position - transform.position;
            transform.position = position;
        }

        private void OnEnable() => MagnetRegistry.Register(this);

        private void OnDisable() => MagnetRegistry.Unregister(this);

        private void Start()
        {
            basePosition = transform.position;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobAmplitude);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;

            collected = true;
            GameEvents.RaiseFruitCollected(type, transform.position);
            Destroy(gameObject);
        }
    }
}
