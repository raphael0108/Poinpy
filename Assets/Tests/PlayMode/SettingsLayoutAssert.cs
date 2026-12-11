using NUnit.Framework;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>Kiểm tra popup Cài đặt vừa mở (lần đầu): vùng cuộn có chiều cao thật, mọi hàng nhìn thấy được hoặc cuộn tới được.</summary>
    internal static class SettingsLayoutAssert
    {
        private const float MinViewport = 100f;

        public static void Check(ScrollablePopupFitter fitter, string tag)
        {
            Assert.IsNotNull(fitter, $"Thiếu ScrollablePopupFitter ({tag}).");
            Assert.IsTrue(fitter.gameObject.activeInHierarchy, $"Cài đặt chưa mở ({tag}).");
            var viewportRoot = (RectTransform)fitter.Scroll.transform;
            var viewport = viewportRoot.rect.height;
            var content = fitter.Content;
            var contentHeight = content.rect.height;
            Assert.Greater(viewport, MinViewport, $"Vùng cuộn bị co ({viewport:0}px) ở lần mở đầu ({tag}).");
            Assert.Greater(contentHeight, MinViewport, $"Nội dung đo sai ({contentHeight:0}px) ({tag}).");

            // Vùng nhìn phải bằng min(nội dung, chỗ còn lại của thẻ) – không nhỏ hơn.
            Assert.GreaterOrEqual(viewport + 0.5f, Mathf.Min(contentHeight, fitter.Last.ViewportHeight), $"Vùng nhìn nhỏ hơn đã tính ({tag}).");

            if (fitter.Last.Scrollable)
            {
                Assert.IsTrue(fitter.Scroll.vertical, $"Thiếu cuộn dọc ({tag}).");
                Assert.Greater(contentHeight, viewport, $"Báo cuộn được nhưng nội dung không dài hơn vùng nhìn ({tag}).");
                return;
            }

            // Không cuộn: mọi hàng đang hiện phải nằm gọn trong vùng nhìn.
            var viewportRect = ((RectTransform)fitter.Scroll.viewport).rect;
            var corners = new Vector3[4];
            foreach (RectTransform row in content)
            {
                if (!row.gameObject.activeSelf) continue;
                row.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var local = fitter.Scroll.viewport.InverseTransformPoint(corner);
                    Assert.GreaterOrEqual(local.y, viewportRect.yMin - 1f, $"Hàng '{row.name}' tràn dưới vùng nhìn ({tag}).");
                    Assert.LessOrEqual(local.y, viewportRect.yMax + 1f, $"Hàng '{row.name}' tràn trên vùng nhìn ({tag}).");
                }
            }
        }
    }
}
