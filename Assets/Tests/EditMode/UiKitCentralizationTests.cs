using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>
    /// Chốt yêu cầu "mọi màn dùng UI kit qua một chỗ chung": builder không được tự đọc sprite kit/skin,
    /// chỉ <c>UiFactory</c> (và công cụ kit) được phép – để đổi kit chỉ phải sửa kit.
    /// </summary>
    public class UiKitCentralizationTests
    {
        private static readonly string[] Allowed = { "UiFactory.cs", "UiKitPreviewBuilder.cs", "UiRebuild.cs" };
        private static readonly string[] Banned = { "UiSkinBuilder", "UiSkin.", "UiSkinPainter", "Art/UI/", "Rounded.png" };

        [Test]
        public void ScreenBuilders_DoNotBypassUiFactory()
        {
            var folder = Path.Combine(Application.dataPath, "_Project/Scripts/Editor/Build");
            Assert.IsTrue(Directory.Exists(folder), folder);
            foreach (var file in Directory.GetFiles(folder, "*.cs"))
            {
                var name = Path.GetFileName(file);
                if (System.Array.IndexOf(Allowed, name) >= 0) continue;
                var text = File.ReadAllText(file);
                foreach (var token in Banned)
                    Assert.IsFalse(text.Contains(token), $"{name} dùng '{token}' trực tiếp – hãy đi qua UiFactory");
            }
        }

        [Test]
        public void UiFactory_ExposesEveryKitComponent()
        {
            var factory = typeof(Poinpy.Editor.Art.UiPaintCanvas).Assembly.GetType("Poinpy.Editor.Build.UiFactory");
            Assert.IsNotNull(factory, "UiFactory");
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var method in factory.GetMethods()) names.Add(method.Name);
            foreach (var name in new[] { "Popup", "CardFrame", "Pill", "Button", "ButtonBase", "PackButton", "Badge", "PopupText", "IconButton", "ProgressBar", "Slider", "Switch", "Skinned" })
                Assert.Contains(name, new System.Collections.Generic.List<string>(names), $"UiFactory.{name}");
        }
    }
}
