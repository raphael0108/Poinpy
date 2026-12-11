using System;
using System.Reflection;
using Poinpy.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Poinpy.Editor.Audio
{
    /// <summary>
    /// Dựng <c>Audio/Poinpy.mixer</c>: Master → Music, SFX; tham số expose <see cref="AudioManager.MusicParam"/> / <see cref="AudioManager.SfxParam"/>.
    /// Unity không có API công khai tạo AudioMixer nên dùng reflection lên <c>UnityEditor.Audio.AudioMixerController</c> (API nội bộ,
    /// đã kiểm trên 2022.3.62f3 – nếu đổi bản Unity mà lỗi, tạo tay mixer theo cấu trúc trên rồi chạy lại menu Build Audio Library).
    /// Mixer đã tồn tại thì giữ nguyên (không ghi đè chỉnh tay).
    /// </summary>
    public static class AudioMixerBuilder
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public static AudioMixer EnsureBuilt()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioPaths.MixerPath);
            if (existing != null && IsComplete(existing)) return existing;
            if (existing != null) AssetDatabase.DeleteAsset(AudioPaths.MixerPath); // dở dang → dựng lại

            var asm = typeof(EditorApplication).Assembly;
            var controllerType = Need(asm, "UnityEditor.Audio.AudioMixerController");
            var groupType = Need(asm, "UnityEditor.Audio.AudioMixerGroupController");
            var exposedType = Need(asm, "UnityEditor.Audio.ExposedAudioParameter");

            System.IO.Directory.CreateDirectory(AudioPaths.Root);
            var controller = controllerType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { AudioPaths.MixerPath });
            var master = controllerType.GetProperty("masterGroup", Any).GetValue(controller);

            var music = NewGroup(controllerType, controller, master, "Music");
            var sfx = NewGroup(controllerType, controller, master, "SFX");

            var exposed = Array.CreateInstance(exposedType, 2);
            exposed.SetValue(Exposed(exposedType, groupType, music, AudioManager.MusicParam), 0);
            exposed.SetValue(Exposed(exposedType, groupType, sfx, AudioManager.SfxParam), 1);
            controllerType.GetProperty("exposedParameters", Any).SetValue(controller, exposed);

            var mixer = (AudioMixer)controller;
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AudioPaths.MixerPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioPaths.MixerPath);
        }

        /// <summary>Có đủ nhóm Master/Music, Master/SFX và 2 tham số expose.</summary>
        public static bool IsComplete(AudioMixer mixer)
        {
            if (mixer == null) return false;
            if (mixer.FindMatchingGroups(AudioManager.MusicGroupPath).Length != 1) return false;
            if (mixer.FindMatchingGroups(AudioManager.SfxGroupPath).Length != 1) return false;
            return mixer.GetFloat(AudioManager.MusicParam, out _) && mixer.GetFloat(AudioManager.SfxParam, out _);
        }

        private static Type Need(Assembly asm, string name) =>
            asm.GetType(name) ?? throw new InvalidOperationException($"[AudioMixerBuilder] Không tìm thấy {name} – Unity đã đổi API nội bộ.");

        private static object NewGroup(Type controllerType, object controller, object parent, string name)
        {
            var group = controllerType.GetMethod("CreateNewGroup", Any).Invoke(controller, new object[] { name, false });
            controllerType.GetMethod("AddChildToParent", Any).Invoke(controller, new[] { group, parent });
            return group;
        }

        private static object Exposed(Type exposedType, Type groupType, object group, string name)
        {
            var boxed = Activator.CreateInstance(exposedType);
            exposedType.GetField("guid", Any).SetValue(boxed, groupType.GetMethod("GetGUIDForVolume", Any).Invoke(group, null));
            exposedType.GetField("name", Any).SetValue(boxed, name);
            return boxed;
        }
    }
}
