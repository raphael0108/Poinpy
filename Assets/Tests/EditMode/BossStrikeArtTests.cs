using NUnit.Framework;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    public class BossStrikeArtTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        private Transform NewParent(Vector2 size)
        {
            root = new GameObject("Root");
            var go = new GameObject("Strike");
            go.transform.SetParent(root.transform, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            return go.transform;
        }

        [Test]
        public void Get_BuildsEachSpriteOnce_AndReusesIt()
        {
            foreach (BossStrikeArtKind kind in System.Enum.GetValues(typeof(BossStrikeArtKind)))
            {
                var first = BossStrikeArt.Get(kind);
                Assert.NotNull(first, kind.ToString());
                Assert.AreSame(first, BossStrikeArt.Get(kind), kind.ToString());
                Assert.AreEqual(FilterMode.Point, first.texture.filterMode, kind.ToString());
            }
        }

        [Test]
        public void Attach_LeavesParentTransformUntouched()
        {
            var size = new Vector2(1.2f, 1.2f);
            var parent = NewParent(size);
            parent.position = new Vector3(3f, 4f, 0f);

            BossStrikeArt.Attach(parent, BossStrikeArtKind.Meteor, size, 20, 33f);

            Assert.AreEqual(new Vector3(1.2f, 1.2f, 1f), parent.localScale);
            Assert.AreEqual(Quaternion.identity, parent.rotation);
            Assert.AreEqual(new Vector3(3f, 4f, 0f), parent.position);
        }

        [Test]
        public void Attach_RotatesOnlyTheChild()
        {
            var parent = NewParent(new Vector2(1.2f, 1.2f));
            var child = BossStrikeArt.Attach(parent, BossStrikeArtKind.Meteor, new Vector2(1.2f, 1.2f), 20, 45f);
            Assert.AreEqual(45f, child.localEulerAngles.z, 1e-3f);
            Assert.AreEqual(0f, parent.eulerAngles.z, 1e-3f);
        }

        [Test]
        public void ArtRotation_PointsHeadAlongVelocity()
        {
            Assert.AreEqual(0f, BossStrike.ArtRotation(new Vector2(0f, -3f)), 1e-3f);   // thẳng xuống = hình gốc
            Assert.AreEqual(0f, BossStrike.ArtRotation(Vector2.zero), 1e-3f);
            Assert.AreEqual(-45f, BossStrike.ArtRotation(new Vector2(-1f, -1f)), 1e-3f); // xuống-trái
            Assert.AreEqual(45f, BossStrike.ArtRotation(new Vector2(1f, -1f)), 1e-3f);   // xuống-phải
        }

        [TestCase(BossStrikeArtKind.Dive, 1.8f, 1.6f)]
        [TestCase(BossStrikeArtKind.FireColumn, 1.8f, 80f)]
        public void TiledArt_RepeatsAtOneUnitPerTile_NotStretched(BossStrikeArtKind kind, float w, float h)
        {
            var size = new Vector2(w, h);
            var parent = NewParent(size);
            var child = BossStrikeArt.Attach(parent, kind, size, 20);
            var sr = child.GetComponent<SpriteRenderer>();

            Assert.AreEqual(SpriteDrawMode.Tiled, sr.drawMode);
            Assert.AreEqual(size, sr.size);
            // Scale thế giới của con = 1 → mỗi ô sprite 16px luôn rộng 1u bất kể scale của cha.
            Assert.AreEqual(1f, child.lossyScale.x, 1e-4f);
            Assert.AreEqual(1f, child.lossyScale.y, 1e-4f);
        }

        [Test]
        public void ShockwaveMirror_FlipsOnlyChild()
        {
            var size = new Vector2(1f, 1.2f);
            var parent = NewParent(size);
            var child = BossStrikeArt.Attach(parent, BossStrikeArtKind.Shockwave, size, 20, 0f, mirrorX: true);
            Assert.Less(child.localScale.x, 0f);
            Assert.Greater(parent.localScale.x, 0f);
            // Kích thước thế giới của hình khớp hộp va chạm.
            var sprite = BossStrikeArt.Get(BossStrikeArtKind.Shockwave);
            Assert.AreEqual(size.x, Mathf.Abs(child.lossyScale.x) * sprite.bounds.size.x, 1e-3f);
            Assert.AreEqual(size.y, child.lossyScale.y * sprite.bounds.size.y, 1e-3f);
        }

        [Test]
        public void Spawn_KeepsHitboxObjectSizeAndSpeed_WhenArtIsAdded()
        {
            root = new GameObject("Root");
            var size = new Vector2(1.2f, 1.2f);
            var velocity = new Vector2(2.5f, -5f);
            var strike = BossStrike.Spawn(root.transform, new Vector2(1f, 2f), velocity, size, 30f, null, null, Color.white, BossStrikeArtKind.Meteor);

            Assert.AreEqual(new Vector3(size.x, size.y, 1f), strike.transform.localScale);
            Assert.AreEqual(Quaternion.identity, strike.transform.rotation);
            Assert.AreEqual(new Vector3(1f, 2f, 0f), strike.transform.position);
            Assert.IsFalse(strike.GetComponent<SpriteRenderer>().enabled, "khối màu của cha phải tắt để hình con thay thế");
            Assert.IsNotNull(strike.transform.Find("Art"));
        }

        [Test]
        public void SlimeWaveColors_ContrastWithSkyAndGrass()
        {
            // Hồng đậm khác xa xanh lá (cỏ) và xanh dương (trời) theo kênh: đỏ cao, xanh lá thấp hơn đỏ rõ rệt.
            var px = ReadPixelsViaRenderTexture(BossStrikeArt.Get(BossStrikeArtKind.Shockwave).texture);
            var mid = new Color32(255, 51, 140, 255);
            Assert.Contains(mid, px);
            Assert.Greater(mid.r - mid.g, 150);
        }

        /// <summary>Texture của chiêu boss không bật Read/Write → chép qua RenderTexture rồi đọc lại.</summary>
        private static Color32[] ReadPixelsViaRenderTexture(Texture2D tex)
        {
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prevActive = RenderTexture.active;
            var prevFilter = tex.filterMode;
            Texture2D copy = null;
            try
            {
                tex.filterMode = FilterMode.Point;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                copy.Apply(false, false);
                return copy.GetPixels32();
            }
            finally
            {
                tex.filterMode = prevFilter;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                if (copy != null) Object.DestroyImmediate(copy);
            }
        }
    }
}
