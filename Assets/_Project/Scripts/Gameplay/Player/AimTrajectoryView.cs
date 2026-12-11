using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Đường ngắm parabol (LineRenderer, công thức từ PlayerController cũ) + vòng giới hạn kéo quanh điểm chạm
    /// + điểm kéo hiện tại. Mờ đi khi độ kéo chưa đủ để phóng.
    /// </summary>
    public class AimTrajectoryView : MonoBehaviour
    {
        private const int CircleSegments = 40;

        [SerializeField] private LineRenderer trajectory;
        [SerializeField] private LineRenderer rangeCircle;
        [SerializeField] private LineRenderer dragLine;
        [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color invalidColor = new Color(1f, 1f, 1f, 0.3f);

        private Vector3[] points = new Vector3[0];

        private void Awake() => Hide();

        public void Show(Vector2 origin, Vector2 velocity, Vector2 gravity, Vector2 touchWorld, Vector2 dragWorld,
            float maxDrag, bool valid, int pointCount, float timeStep)
        {
            var color = valid ? validColor : invalidColor;

            if (trajectory != null)
            {
                pointCount = Mathf.Max(2, pointCount);
                if (points.Length != pointCount) points = new Vector3[pointCount];
                for (var i = 0; i < pointCount; i++)
                {
                    var t = i * timeStep;
                    points[i] = origin + velocity * t + 0.5f * gravity * t * t;
                }
                trajectory.positionCount = pointCount;
                trajectory.SetPositions(points);
                SetColor(trajectory, color, 0f);
                trajectory.enabled = true;
            }

            if (rangeCircle != null)
            {
                rangeCircle.positionCount = CircleSegments;
                rangeCircle.loop = true;
                for (var i = 0; i < CircleSegments; i++)
                {
                    var a = i * Mathf.PI * 2f / CircleSegments;
                    rangeCircle.SetPosition(i, touchWorld + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * maxDrag);
                }
                SetColor(rangeCircle, color * new Color(1f, 1f, 1f, 0.5f), color.a * 0.5f);
                rangeCircle.enabled = true;
            }

            if (dragLine != null)
            {
                dragLine.positionCount = 2;
                dragLine.SetPosition(0, touchWorld);
                dragLine.SetPosition(1, dragWorld);
                SetColor(dragLine, color, color.a);
                dragLine.enabled = true;
            }
        }

        public void Hide()
        {
            if (trajectory != null) trajectory.enabled = false;
            if (rangeCircle != null) rangeCircle.enabled = false;
            if (dragLine != null) dragLine.enabled = false;
        }

        private static void SetColor(LineRenderer line, Color start, float endAlpha)
        {
            line.startColor = start;
            var end = start;
            end.a = endAlpha;
            line.endColor = end;
        }
    }
}
