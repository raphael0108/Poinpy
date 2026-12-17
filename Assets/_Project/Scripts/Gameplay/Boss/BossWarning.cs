using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class BossWarning
    {
        private static Sprite whiteSprite;

        public static Sprite White
        {
            get
            {
                if (whiteSprite == null)
                {
                    var tex = Texture2D.whiteTexture;
                    whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
                }
                return whiteSprite;
            }
        }

        public static SpriteRenderer CreateBlock(string name, Transform parent, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = White;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        public static float BlinkAlpha(float time, float progress, float low, float high)
        {
            var speed = Mathf.Lerp(8f, 20f, Mathf.Clamp01(progress));
            return Mathf.Lerp(low, high, 0.5f + 0.5f * Mathf.Sin(time * speed));
        }
    }
}
