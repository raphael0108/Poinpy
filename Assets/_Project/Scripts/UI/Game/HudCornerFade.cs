using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.UI
{
    public class HudCornerFade : MonoBehaviour
    {
        [Tooltip("Các khung để so với vị trí mèo (BuffRow, EnergyBar, EnergyEmptyHint).")]
        [SerializeField] private RectTransform[] areas;
        [Tooltip("Nhóm mờ theo (BuffRow, EnergyEmptyHint).")]
        [SerializeField] private CanvasGroup[] groups;
        [SerializeField] private EnergyBarView energyBar;

        private Camera cam;
        private Collider2D playerBody;
        private Transform player;
        private bool faded;
        private float clearSince = float.NegativeInfinity;
        private float alpha = 1f;
        private readonly Vector3[] corners = new Vector3[4];

        public bool Faded => faded;
        public float Alpha => alpha;

        private void Awake()
        {
            foreach (var g in groups)
            {
                if (g == null) continue;
                g.blocksRaycasts = false;
                g.interactable = false;
            }
        }

        private void Update()
        {
            var feel = FeelConfig.Current;
            var covers = PlayerViewportRect(out var playerRect) && CoversAny(playerRect);
            if (covers)
            {
                faded = true;
                clearSince = float.PositiveInfinity;
            }
            else if (faded)
            {
                if (float.IsPositiveInfinity(clearSince)) clearSince = Time.unscaledTime;
                if (Time.unscaledTime - clearSince >= feel.hudCornerUnfadeDelay) faded = false;
            }

            var target = faded ? feel.hudCornerFadedAlpha : 1f;
            alpha = Mathf.Lerp(alpha, target, 1f - Mathf.Exp(-feel.hudCornerFadeRate * Time.unscaledDeltaTime));
            if (Mathf.Abs(alpha - target) < 0.005f) alpha = target;
            Apply(alpha);
        }

        private void Apply(float value)
        {
            foreach (var g in groups)
                if (g != null) g.alpha = value;
            if (energyBar != null) energyBar.SetFade(value);
        }

        private bool PlayerViewportRect(out Rect rect)
        {
            rect = default;
            if (cam == null) cam = Camera.main;
            if (player == null)
            {
                var life = FindObjectOfType<PlayerLife>();
                if (life == null) return false;
                player = life.transform;
                playerBody = life.GetComponent<Collider2D>();
            }
            if (cam == null) return false;
            var b = playerBody != null && playerBody.enabled ? playerBody.bounds : new Bounds(player.position, Vector3.one * 0.5f);
            var a = cam.WorldToViewportPoint(b.min);
            var c = cam.WorldToViewportPoint(b.max);
            rect = Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
            return true;
        }

        private bool CoversAny(Rect playerRect)
        {
            if (Screen.width <= 0 || Screen.height <= 0) return false;
            foreach (var area in areas)
            {
                if (area == null || !area.gameObject.activeInHierarchy) continue;
                area.GetWorldCorners(corners);
                var r = Rect.MinMaxRect(corners[0].x / Screen.width, corners[0].y / Screen.height,
                    corners[2].x / Screen.width, corners[2].y / Screen.height);
                if (TutorialPanelPlacement.OverlapArea(r, playerRect) > 0f) return true;
            }
            return false;
        }
    }
}
