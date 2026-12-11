using System.IO;
using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Setup;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Apply Tutorial Balance</c>: ghi các trường <c>tutorial*</c> của <see cref="GameBalance"/> VÀO file
    /// <c>GameBalance.asset</c> (quy tắc 5 – số liệu nằm trong asset, không chạy ngầm bằng mặc định trong code).
    /// Chỉ ghi trường CHƯA có trong asset nên chạy lại không đè giá trị đã chỉnh tay; trường mới thêm sau này tự được bổ sung.
    /// Batchmode: <c>-executeMethod Poinpy.Editor.Build.TutorialBalanceSync.ApplyBatch</c>.
    /// </summary>
    public static class TutorialBalanceSync
    {
        public static readonly string[] FieldPrefixes = { "tutorial", "stageGoal" };

        [MenuItem("Poinpy/Build/Apply Tutorial Balance", priority = 25)]
        private static void Menu()
        {
            var written = Apply();
            Debug.Log(written == 0
                ? "[Poinpy] GameBalance.asset đã có đủ các trường tutorial*."
                : $"[Poinpy] Đã ghi {written} trường tutorial* vào {GameBalance.AssetPath}.");
        }

        public static void ApplyBatch() => Apply();

        /// <summary>Số trường đã ghi mới vào asset.</summary>
        public static int Apply()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath) ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var present = MissingFields(File.ReadAllText(GameBalance.AssetPath));

            var defaults = ScriptableObject.CreateInstance<GameBalance>();
            var source = new SerializedObject(defaults);
            var target = new SerializedObject(balance);
            var written = 0;
            for (var it = source.GetIterator(); it.NextVisible(true);)
            {
                if (!HasPrefix(it.name) || !present.Contains(it.name)) continue;
                var destination = target.FindProperty(it.name);
                if (destination == null || destination.propertyType != it.propertyType) continue;
                switch (it.propertyType)
                {
                    case SerializedPropertyType.Float: destination.floatValue = it.floatValue; break;
                    case SerializedPropertyType.Integer: destination.intValue = it.intValue; break;
                    case SerializedPropertyType.Boolean: destination.boolValue = it.boolValue; break;
                    default: continue;
                }
                written++;
            }
            Object.DestroyImmediate(defaults);

            if (written > 0)
            {
                target.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(balance);
                AssetDatabase.SaveAssets();
            }
            return written;
        }

        /// <summary>Tên các trường <c>tutorial*</c> của GameBalance chưa xuất hiện trong YAML của asset.</summary>
        public static System.Collections.Generic.HashSet<string> MissingFields(string assetYaml) =>
            new System.Collections.Generic.HashSet<string>(
                typeof(GameBalance).GetFields().Select(f => f.Name)
                    .Where(n => HasPrefix(n) && !assetYaml.Contains($"\n  {n}:")));

        private static bool HasPrefix(string name) => System.Array.Exists(FieldPrefixes, p => name.StartsWith(p));
    }
}
