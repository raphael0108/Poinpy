using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Sinh AnimationClip từ manifest (fps/loop) cho mọi dải có fps, rồi tạo Animator Controller gốc
    /// cho Player / Enemy / Boss và AnimatorOverrideController cho từng skin / quái / boss.
    /// </summary>
    public static class AnimationGenerator
    {
        public const string ControllersDir = ArtPaths.AnimationsRoot + "/Controllers";
        public const string OverridesDir = ControllersDir + "/Overrides";

        /// <summary>Thư mục (tính từ gốc dải) dùng trên Canvas → clip điều khiển Image thay vì SpriteRenderer.</summary>
        private static readonly string[] UiGroups = { "HUD", "UI_Buttons", "Gacha_Shop", "Tutorial" };

        public class StateDef
        {
            public readonly string State;
            public readonly string Action;
            /// <summary>State tự chuyển tới khi clip chạy hết (null = đứng yên ở frame cuối / loop).</summary>
            public readonly string Next;

            public StateDef(string state, string action, string next = null)
            {
                State = state;
                Action = action;
                Next = next;
            }
        }

        public class CharacterGroup
        {
            /// <summary>Thư mục con trong Animation_Strips (Player / Enemies / Bosses).</summary>
            public readonly string Folder;
            public readonly string ControllerName;
            public readonly string BaseCharacter;
            public readonly StateDef[] States;

            public CharacterGroup(string folder, string controllerName, string baseCharacter, StateDef[] states)
            {
                Folder = folder;
                ControllerName = controllerName;
                BaseCharacter = baseCharacter;
                States = states;
            }

            public string ControllerPath => $"{ControllersDir}/{ControllerName}_Base.controller";
            public string OverridePath(string character) => $"{OverridesDir}/{ControllerName}_{character}.overrideController";
            public string[] StateNames => States.Select(s => s.State).ToArray();
        }

        // State Player: Aim = Crouch, Launch = Jump.
        public static readonly CharacterGroup Player = new CharacterGroup("Player", "Player", "Classic_Cat", new[]
        {
            new StateDef("Idle", "Idle"),
            new StateDef("Aim", "Crouch"),
            new StateDef("Launch", "Jump", "Fly"),
            new StateDef("Fly", "Fly"),
            new StateDef("Fall", "Fall"),
            new StateDef("Dive", "Fall"), // Dậm xuống dùng chung clip Fall
            new StateDef("Land", "Land", "Idle"),
            new StateDef("Hurt", "Hurt"),
            new StateDef("Die", "Die"),
            new StateDef("Win", "Win"),
            new StateDef("Hook", "Hook"),
        });

        public static readonly CharacterGroup Enemy = new CharacterGroup("Enemies", "Enemy", "Slime", new[]
        {
            new StateDef("Idle", "Idle"),
            new StateDef("Move", "Move"),
            new StateDef("Attack", "Attack", "Idle"),
            new StateDef("Hurt", "Hurt", "Idle"),
            new StateDef("Die", "Die"),
        });

        // Boss: Telegraph → Attack → Idle.
        public static readonly CharacterGroup Boss = new CharacterGroup("Bosses", "Boss", "King_Slime", new[]
        {
            new StateDef("Idle", "Idle"),
            new StateDef("Move", "Move"),
            new StateDef("Telegraph", "Telegraph", "Attack"),
            new StateDef("Attack", "Attack", "Idle"),
            new StateDef("Hurt", "Hurt", "Idle"),
            new StateDef("Die", "Die"),
        });

        public static readonly CharacterGroup[] Groups = { Player, Enemy, Boss };

        [MenuItem("Poinpy/Art/Generate Animations", priority = 12)]
        private static void Menu()
        {
            var summary = GenerateAll();
            Debug.Log($"[AnimationGenerator] {summary}");
        }

        public static string GenerateAll()
        {
            StripSlicer.SliceAll();

            var strips = StripManifest.LoadAll().Where(s => s.HasClip).ToList();
            // clips[group folder][character][action] = clip
            var clips = new Dictionary<string, Dictionary<string, Dictionary<string, AnimationClip>>>(StringComparer.OrdinalIgnoreCase);
            int created = 0, failed = 0;

            try
            {
                for (var i = 0; i < strips.Count; i++)
                {
                    var strip = strips[i];
                    EditorUtility.DisplayProgressBar("Poinpy – Generate Animations", strip.AssetPath, (float)i / strips.Count);

                    var clip = BuildClip(strip);
                    if (clip == null) { failed++; continue; }
                    created++;

                    var rel = StripRelativeDir(strip.AssetPath).Split('/');
                    if (rel.Length < 2) continue;
                    var group = rel[0];
                    var character = rel[1];
                    if (!clips.TryGetValue(group, out var byChar))
                        clips[group] = byChar = new Dictionary<string, Dictionary<string, AnimationClip>>(StringComparer.OrdinalIgnoreCase);
                    if (!byChar.TryGetValue(character, out var byAction))
                        byChar[character] = byAction = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
                    byAction[ActionName(clip.name)] = clip;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            var overrides = 0;
            foreach (var group in Groups)
            {
                if (!clips.TryGetValue(group.Folder, out var byChar) || !byChar.TryGetValue(group.BaseCharacter, out var baseClips))
                {
                    Debug.LogError($"[AnimationGenerator] Thiếu clip của {group.Folder}/{group.BaseCharacter} – không tạo được {group.ControllerName}_Base.");
                    continue;
                }

                var controller = BuildBaseController(group, baseClips);
                foreach (var pair in byChar)
                {
                    BuildOverride(group, controller, baseClips, pair.Key, pair.Value);
                    overrides++;
                }
            }

            AssetDatabase.SaveAssets();
            return $"{created} clip, {failed} lỗi, {Groups.Length} controller gốc, {overrides} override.";
        }

        /// <summary>"PLR_Classic_Cat_Idle_Strip_4f_144px" → "PLR_Classic_Cat_Idle".</summary>
        public static string ClipName(string fileName)
        {
            var idx = fileName.IndexOf("_Strip_", StringComparison.OrdinalIgnoreCase);
            return idx > 0 ? fileName.Substring(0, idx) : fileName;
        }

        /// <summary>"PLR_Classic_Cat_ShootFX" → "ShootFX".</summary>
        public static string ActionName(string clipName)
        {
            var idx = clipName.LastIndexOf('_');
            return idx >= 0 ? clipName.Substring(idx + 1) : clipName;
        }

        /// <summary>Thư mục của dải tính từ gốc dải: "Player/Classic_Cat", "Tutorial/Hand", "Gacha_Shop".</summary>
        public static string StripRelativeDir(string assetPath)
        {
            var dir = ArtPaths.Normalize(Path.GetDirectoryName(assetPath) ?? string.Empty);
            if (dir.StartsWith(ArtPaths.StripsRoot, StringComparison.OrdinalIgnoreCase))
                return dir.Substring(ArtPaths.StripsRoot.Length).Trim('/');
            if (dir.StartsWith(ArtPaths.TutorialStripsRoot, StringComparison.OrdinalIgnoreCase))
                return ("Tutorial/" + dir.Substring(ArtPaths.TutorialStripsRoot.Length).Trim('/')).Trim('/');
            return ArtPaths.RelativeToArtRoot(dir);
        }

        public static string ClipPath(StripEntry strip) =>
            $"{ArtPaths.AnimationsRoot}/{StripRelativeDir(strip.AssetPath)}/{ClipName(strip.FileName)}.anim";

        public static bool IsUiStrip(StripEntry strip)
        {
            var top = StripRelativeDir(strip.AssetPath).Split('/')[0];
            return UiGroups.Any(g => g.Equals(top, StringComparison.OrdinalIgnoreCase));
        }

        private static AnimationClip BuildClip(StripEntry strip) => BuildClipAt(strip, ClipPath(strip));

        /// <summary>Dựng clip từ một dải đã cắt, ghi vào <paramref name="path"/> (dải variant nằm ngoài Animation_Strips).</summary>
        public static AnimationClip BuildClipAt(StripEntry strip, string path)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(strip.AssetPath).OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);
            var frames = new Sprite[strip.Frames];
            for (var i = 0; i < strip.Frames; i++)
            {
                if (!sprites.TryGetValue(StripSlicer.FrameName(strip.FileName, i), out frames[i]))
                {
                    Debug.LogError($"[AnimationGenerator] {strip.AssetPath} thiếu frame {i} – chạy Poinpy/Art/Reapply Import Settings.");
                    return null;
                }
            }

            EnsureFolder(Path.GetDirectoryName(path));

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            var isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            clip.name = ClipName(strip.FileName);
            clip.frameRate = strip.Fps.Value;
            clip.ClearCurves();

            var binding = IsUiStrip(strip)
                ? EditorCurveBinding.PPtrCurve(string.Empty, typeof(Image), "m_Sprite")
                : EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");

            // Thêm 1 key cuối giữ frame cuối đủ 1/fps giây.
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (var i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / strip.Fps.Value, value = frames[i] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / strip.Fps.Value, value = frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = strip.Loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew) AssetDatabase.CreateAsset(clip, path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildBaseController(CharacterGroup group, Dictionary<string, AnimationClip> baseClips)
        {
            EnsureFolder(ControllersDir);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(group.ControllerPath)
                             ?? AnimatorController.CreateAnimatorControllerAtPath(group.ControllerPath);

            var sm = controller.layers[0].stateMachine;
            foreach (var child in sm.states.ToArray()) sm.RemoveState(child.state);
            foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);

            var states = new Dictionary<string, AnimatorState>();
            for (var i = 0; i < group.States.Length; i++)
            {
                var def = group.States[i];
                var state = sm.AddState(def.State, new Vector3(300f + (i % 3) * 220f, 60f * (i / 3) - 60f, 0f));
                if (baseClips.TryGetValue(def.Action, out var clip)) state.motion = clip;
                else Debug.LogWarning($"[AnimationGenerator] {group.BaseCharacter} thiếu clip {def.Action} cho state {def.State}.");
                states[def.State] = state;
            }

            foreach (var def in group.States.Where(d => d.Next != null))
            {
                var t = states[def.State].AddTransition(states[def.Next]);
                t.hasExitTime = true;
                t.exitTime = 1f;
                t.duration = 0f;
                t.hasFixedDuration = true;
            }

            sm.defaultState = states[group.States[0].State];
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildOverride(CharacterGroup group, AnimatorController controller,
            Dictionary<string, AnimationClip> baseClips, string character, Dictionary<string, AnimationClip> characterClips)
        {
            EnsureFolder(OverridesDir);
            var path = group.OverridePath(character);
            var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            var isNew = aoc == null;
            if (isNew) aoc = new AnimatorOverrideController(controller);
            else aoc.runtimeAnimatorController = controller;

            var list = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            var seen = new HashSet<AnimationClip>();
            foreach (var def in group.States)
            {
                if (!baseClips.TryGetValue(def.Action, out var original)) continue;
                if (!seen.Add(original)) continue; // nhiều state dùng chung 1 clip (Fall/Dive) → override 1 lần
                if (characterClips.TryGetValue(def.Action, out var replacement))
                    list.Add(new KeyValuePair<AnimationClip, AnimationClip>(original, replacement));
                else
                    Debug.LogWarning($"[AnimationGenerator] {character} thiếu clip {def.Action} – state {def.State} dùng clip của {group.BaseCharacter}.");
            }
            aoc.ApplyOverrides(list);

            if (isNew) AssetDatabase.CreateAsset(aoc, path);
            else EditorUtility.SetDirty(aoc);
        }

        public static void EnsureFolder(string folder)
        {
            folder = ArtPaths.Normalize(folder).TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = ArtPaths.Normalize(Path.GetDirectoryName(folder) ?? "Assets");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
