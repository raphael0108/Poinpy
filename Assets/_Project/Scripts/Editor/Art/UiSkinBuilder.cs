using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Poinpy.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Menu <c>Poinpy/Art/Build UI Skin</c>: vẽ toàn bộ mảnh UI kit bằng <see cref="UiSkinPainter"/>, ghi PNG vào
    /// <c>Assets/_Project/Art/UI/Kit/</c> (9-slice đặt sẵn) và gán vào asset <see cref="UiSkin"/> (Resources/UiSkin.asset).
    /// Chạy lại an toàn: PNG không đổi thì không import lại; GUID asset và sprite giữ nguyên nên scene không mất reference.
    /// </summary>
    public static class UiSkinBuilder
    {
        public const string KitFolder = "Assets/_Project/Art/UI/Kit";
        public const string FlatSpritePath = "Assets/_Project/Art/UI/Rounded.png"; // giữ tên cũ để scene/prefab hiện có không mất reference

        [MenuItem("Poinpy/Art/Build UI Skin", priority = 14)]
        private static void Menu()
        {
            var skin = Build();
            Selection.activeObject = skin;
        }

        /// <summary>Dùng được từ batchmode (<c>-executeMethod Poinpy.Editor.Art.UiSkinBuilder.BuildBatch</c>).</summary>
        public static void BuildBatch() => Build();

        /// <summary>Skin đầy đủ nếu đã có, ngược lại dựng mới.</summary>
        public static UiSkin EnsureBuilt()
        {
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(UiSkin.AssetPath);
            return skin != null && skin.MissingEntries().Count == 0 ? skin : Build();
        }

        public static UiSkin Build()
        {
            AnimationGenerator.EnsureFolder(KitFolder);
            AnimationGenerator.EnsureFolder(Path.GetDirectoryName(UiSkin.AssetPath).Replace('\\', '/'));

            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(UiSkin.AssetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<UiSkin>();
                AssetDatabase.CreateAsset(skin, UiSkin.AssetPath);
            }

            WriteAll();

            Assign(skin);
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();

            var missing = skin.MissingEntries();
            if (missing.Count > 0) Debug.LogError($"[UiSkinBuilder] UiSkin còn thiếu: {string.Join(", ", missing)}");
            else Debug.Log($"[Poinpy] Đã dựng UI kit: {UiSkin.AssetPath} + PNG trong {KitFolder}.");
            return skin;
        }

        private static void WriteAll()
        {
            EnsureFlat();
            Write("Popup", UiSkinPainter.Popup());
            Write("Card", UiSkinPainter.Card());
            Write("Pill", UiSkinPainter.Pill());
            Write("Bar", UiSkinPainter.Track(48));
            Write("BarFill", UiSkinPainter.Fill(40, UiSkinPainter.BaseColor(UiButtonStyle.Orange)));
            Write("SliderTrack", UiSkinPainter.Track(32));
            Write("SliderFill", UiSkinPainter.Fill(32, UiSkinPainter.BaseColor(UiButtonStyle.Orange)));
            Write("SliderKnob", UiSkinPainter.Knob(64));
            Write("SwitchOn", UiSkinPainter.Switch(true));
            Write("SwitchOff", UiSkinPainter.Switch(false));
            Write("SwitchKnob", UiSkinPainter.Knob(56));
            Write("IconTick", UiSkinPainter.Tick());
            Write("IconCross", UiSkinPainter.Cross());
            Write("Ring", UiSkinPainter.Ring());

            foreach (UiButtonShape shape in Enum.GetValues(typeof(UiButtonShape)))
            foreach (UiButtonStyle style in Enum.GetValues(typeof(UiButtonStyle)))
            foreach (UiButtonState state in Enum.GetValues(typeof(UiButtonState)))
                Write(ButtonName(shape, style, state), UiSkinPainter.Button(shape, style, state));
        }

        public static string ButtonName(UiButtonShape shape, UiButtonStyle style, UiButtonState state) =>
            $"Btn{shape}_{style}_{state}";

        private static void Assign(UiSkin skin)
        {
            skin.Set(UiSkinSlot.Flat, Load(FlatSpritePath));
            skin.Set(UiSkinSlot.Popup, Load("Popup"));
            skin.Set(UiSkinSlot.Card, Load("Card"));
            skin.Set(UiSkinSlot.Pill, Load("Pill"));
            skin.Set(UiSkinSlot.Bar, Load("Bar"));
            skin.Set(UiSkinSlot.BarFill, Load("BarFill"));
            skin.Set(UiSkinSlot.SliderTrack, Load("SliderTrack"));
            skin.Set(UiSkinSlot.SliderFill, Load("SliderFill"));
            skin.Set(UiSkinSlot.SliderKnob, Load("SliderKnob"));
            skin.Set(UiSkinSlot.SwitchOn, Load("SwitchOn"));
            skin.Set(UiSkinSlot.SwitchOff, Load("SwitchOff"));
            skin.Set(UiSkinSlot.SwitchKnob, Load("SwitchKnob"));
            skin.Set(UiSkinSlot.IconTick, Load("IconTick"));
            skin.Set(UiSkinSlot.IconCross, Load("IconCross"));
            skin.Set(UiSkinSlot.Ring, Load("Ring"));

            foreach (UiButtonShape shape in Enum.GetValues(typeof(UiButtonShape)))
            foreach (UiButtonStyle style in Enum.GetValues(typeof(UiButtonStyle)))
                skin.SetButtons(style, shape, new UiButtonSprites
                {
                    normal = Load(ButtonName(shape, style, UiButtonState.Normal)),
                    pressed = Load(ButtonName(shape, style, UiButtonState.Pressed)),
                    disabled = Load(ButtonName(shape, style, UiButtonState.Disabled)),
                });
        }

        private static Sprite Load(string nameOrPath)
        {
            var path = nameOrPath.EndsWith(".png") ? nameOrPath : $"{KitFolder}/{nameOrPath}.png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Sprite bo góc trắng 9-slice (tô màu bằng Image.color) cho khung/ô nền đổi màu lúc chạy.</summary>
        private static void EnsureFlat()
        {
            if (File.Exists(FlatSpritePath)) return;
            AnimationGenerator.EnsureFolder(Path.GetDirectoryName(FlatSpritePath).Replace('\\', '/'));
            const int size = 64;
            var canvas = new UiPaintCanvas(size, size, new Vector4(24f, 24f, 24f, 24f));
            canvas.FillRoundRect(0f, 0f, size, size, 22f, UiPaintCanvas.Solid(Color.white));
            WriteFile(FlatSpritePath, canvas);
        }

        private static void Write(string name, UiPaintCanvas canvas) => WriteFile($"{KitFolder}/{name}.png", canvas);

        private static void WriteFile(string path, UiPaintCanvas canvas)
        {
            var texture = new Texture2D(canvas.Width, canvas.Height, TextureFormat.RGBA32, false);
            texture.SetPixels(canvas.Pixels);
            texture.Apply();
            var bytes = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            var changed = !File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes);
            if (changed) File.WriteAllBytes(path, bytes);
            if (changed) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            if (ApplyImportSettings(importer, canvas.Border) || changed) importer.SaveAndReimport();
        }

        /// <summary>Trả true nếu có thay đổi cần import lại.</summary>
        private static bool ApplyImportSettings(TextureImporter importer, Vector4 border)
        {
            var dirty = false;
            void Set<T>(T current, T wanted, Action apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted)) return;
                apply();
                dirty = true;
            }

            Set(importer.textureType, TextureImporterType.Sprite, () => importer.textureType = TextureImporterType.Sprite);
            Set(importer.spriteImportMode, SpriteImportMode.Single, () => importer.spriteImportMode = SpriteImportMode.Single);
            Set(importer.spriteBorder, border, () => importer.spriteBorder = border);
            Set(importer.spritePixelsPerUnit, 100f, () => importer.spritePixelsPerUnit = 100f);
            Set(importer.filterMode, FilterMode.Bilinear, () => importer.filterMode = FilterMode.Bilinear);
            Set(importer.mipmapEnabled, false, () => importer.mipmapEnabled = false);
            Set(importer.alphaIsTransparency, true, () => importer.alphaIsTransparency = true);
            Set(importer.textureCompression, TextureImporterCompression.Uncompressed, () => importer.textureCompression = TextureImporterCompression.Uncompressed);
            Set(importer.wrapMode, TextureWrapMode.Clamp, () => importer.wrapMode = TextureWrapMode.Clamp);
            Set(importer.npotScale, TextureImporterNPOTScale.None, () => importer.npotScale = TextureImporterNPOTScale.None);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                dirty = true;
            }
            return dirty;
        }
    }
}
