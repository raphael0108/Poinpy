using UnityEngine;

namespace Poinpy.Gameplay
{
    public class ShieldBubbleView : MonoBehaviour
    {
        private const int TextureSize = 128;
        private const float FitMargin = 1.1f;
        private const float PulseAmount = 0.04f;
        private const float AlphaPulseAmount = 0.1f;
        private const float CoreAlpha = 0.25f;
        private const float RimAlpha = 0.8f;
        private const float PulseHz = 1.6f;
        private const float BreakSeconds = 0.3f;
        private const float BreakScale = 1.6f;
        private const float BubbleAlpha = 1f;
        private static readonly Color BubbleColor = new Color(0.45f, 0.8f, 1f, 1f);

        private static Sprite sprite;

        private SpriteRenderer bubbleRenderer;
        private Collider2D body;
        private float baseScale = 1f;
        private bool active;
        private float breakTimer = -1f;

        public bool IsShown => active && breakTimer < 0f && bubbleRenderer != null && bubbleRenderer.enabled;

        public static ShieldBubbleView Create(Transform player)
        {
            var go = new GameObject("ShieldBubble");
            go.transform.SetParent(player, false);
            var view = go.AddComponent<ShieldBubbleView>();
            view.bubbleRenderer = go.AddComponent<SpriteRenderer>();
            view.bubbleRenderer.sprite = GetSprite();
            var body = player.GetComponentInChildren<SpriteRenderer>();
            if (body != null)
            {
                view.bubbleRenderer.sortingLayerID = body.sortingLayerID;
                view.bubbleRenderer.sortingOrder = body.sortingOrder + 1;
            }
            view.body = player.GetComponent<Collider2D>();
            view.Fit();
            view.Apply(BubbleAlpha, 1f);
            view.bubbleRenderer.enabled = false;
            return view;
        }

        public void SetActive(bool value)
        {
            active = value;
            if (value)
            {
                Fit();
                breakTimer = -1f;
                bubbleRenderer.enabled = true;
            }
            else if (breakTimer < 0f)
            {
                bubbleRenderer.enabled = false;
            }
        }

        public void PlayBreak()
        {
            breakTimer = 0f;
            bubbleRenderer.enabled = true;
        }

        private void Update()
        {
            if (breakTimer >= 0f)
            {
                breakTimer += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(breakTimer / BreakSeconds);
                Apply(BubbleAlpha * (1f - t), Mathf.Lerp(1f, BreakScale, t));
                if (t >= 1f)
                {
                    breakTimer = -1f;
                    bubbleRenderer.enabled = active;
                }
                return;
            }
            if (!active) return;
            var wave = Mathf.Sin(Time.unscaledTime * PulseHz * Mathf.PI * 2f);
            Apply(BubbleAlpha * (1f - AlphaPulseAmount * 0.5f * (1f - wave)), 1f + PulseAmount * wave);
        }

        private void Fit()
        {
            var parent = transform.parent;
            if (parent == null || body == null) return;
            var b = body.bounds;
            transform.localPosition = parent.InverseTransformPoint(b.center);
            var diameter = new Vector2(b.size.x, b.size.y).magnitude * FitMargin;
            var lossy = parent.lossyScale;
            var parentScale = Mathf.Max(0.0001f, Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y)));
            baseScale = diameter / parentScale;
        }

        private void Apply(float alpha, float scale)
        {
            var c = BubbleColor;
            c.a = alpha;
            bubbleRenderer.color = c;
            transform.localScale = Vector3.one * (baseScale * scale);
        }

        private static Sprite GetSprite()
        {
            if (sprite != null) return sprite;
            var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var half = TextureSize * 0.5f;
            var pixels = new Color32[TextureSize * TextureSize];
            for (var y = 0; y < TextureSize; y++)
            {
                for (var x = 0; x < TextureSize; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    var edge = Mathf.Clamp01((1f - d) * half / 2f);
                    var a = d < 1f ? Mathf.Lerp(CoreAlpha, RimAlpha, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.97f, d))) * edge : 0f;
                    pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            sprite = Sprite.Create(tex, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
            sprite.name = "ShieldBubble";
            return sprite;
        }
    }
}
