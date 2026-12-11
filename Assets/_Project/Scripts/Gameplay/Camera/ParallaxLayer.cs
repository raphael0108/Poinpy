using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Lớp nền parallax: <c>pos = start + (cam − camStart) × factor</c> (far ≈ 0.8, near ≈ 0.4).</summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float factor = 0.5f;

        private Transform cam;
        private Vector3 startPosition;
        private Vector3 camStart;

        public void SetFactor(float value) => factor = value;

        private void Start()
        {
            if (Camera.main == null) return;
            cam = Camera.main.transform;
            startPosition = transform.position;
            camStart = cam.position;
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            var delta = cam.position - camStart;
            transform.position = new Vector3(startPosition.x + delta.x * factor, startPosition.y + delta.y * factor, startPosition.z);
        }
    }
}
