using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingHazard : MonoBehaviour
    {
        private Rigidbody2D rb;
        private Vector2 originLocal;
        private Vector2 travel;
        private float speed = 1.5f;
        private float phase;
        private float startTime;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var balance = GameContext.Balance;
            if (balance != null) speed = balance.movingHazardSpeed;
            originLocal = transform.localPosition;
        }

        public void Configure(Vector2 travelUnits, float phase01)
        {
            originLocal = transform.localPosition;
            travel = travelUnits;
            phase = phase01;
            startTime = Time.time;
        }

        private void FixedUpdate()
        {
            if (travel == Vector2.zero) return;
            var local = MovingHazardPath.Evaluate(originLocal, travel, speed, Time.time - startTime, phase);
            var parent = transform.parent;
            var world = parent != null ? parent.TransformPoint(local) : (Vector3)local;
            rb.MovePosition(world);
        }
    }
}
