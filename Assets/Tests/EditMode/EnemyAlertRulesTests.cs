using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class EnemyAlertRulesTests
    {
        private static readonly Rect View = new Rect(-6f, 0f, 12f, 20f);

        [Test]
        public void EnterView_AlertsOnlyOnce_PerEnemy()
        {
            var tracker = new EnemyAlertTracker();
            Assert.IsFalse(tracker.TryEnter(1, new Vector2(0.5f, 1.2f), 0.05f), "Ngoài khung chưa báo.");
            Assert.IsFalse(tracker.TryEnter(1, new Vector2(0.5f, 0.97f), 0.05f), "Mới chạm mép (trong lề) chưa tính là vào khung.");
            Assert.IsTrue(tracker.TryEnter(1, new Vector2(0.5f, 0.9f), 0.05f), "Vào khung lần đầu thì báo.");
            Assert.IsFalse(tracker.TryEnter(1, new Vector2(0.5f, 0.5f), 0.05f), "Mỗi con chỉ một lần.");
            Assert.IsFalse(tracker.TryEnter(1, new Vector2(0.5f, 0.9f), 0.05f), "Ra rồi vào lại cũng không báo nữa.");
            Assert.IsTrue(tracker.TryEnter(2, new Vector2(0.3f, 0.4f), 0.05f), "Con khác vẫn báo.");
            Assert.AreEqual(2, tracker.Count);
            Assert.IsTrue(tracker.HasAlerted(1));
            Assert.IsFalse(tracker.HasAlerted(3));
        }

        [Test]
        public void Arrow_OnlyForFlyer_OutsideView_WithinLookAhead_NotBelow()
        {
            var above = new Vector2(0f, 24f);
            Assert.IsTrue(EnemyAlertRules.WantsArrow(EnemyBehavior.Flyer, View, above, 6f));
            Assert.IsFalse(EnemyAlertRules.WantsArrow(EnemyBehavior.Patrol, View, above, 6f), "Quái đi bộ không có mũi tên.");
            Assert.IsFalse(EnemyAlertRules.WantsArrow(EnemyBehavior.Stationary, View, above, 6f), "Quái đứng yên không có mũi tên.");
            Assert.IsFalse(EnemyAlertRules.WantsArrow(EnemyBehavior.Flyer, View, new Vector2(0f, 10f), 6f), "Đã trong khung thì tắt mũi tên.");
            Assert.IsFalse(EnemyAlertRules.WantsArrow(EnemyBehavior.Flyer, View, new Vector2(0f, 26.5f), 6f), "Xa hơn lookAhead thì chưa hiện.");
            Assert.IsTrue(EnemyAlertRules.WantsArrow(EnemyBehavior.Flyer, View, new Vector2(0f, 26f), 6f), "Đúng lookAhead vẫn hiện.");
            Assert.IsFalse(EnemyAlertRules.WantsArrow(EnemyBehavior.Flyer, View, new Vector2(0f, -2f), 6f), "Quái đã bị bỏ lại phía dưới thì không cần mũi tên.");
            Assert.IsTrue(EnemyAlertRules.WantsArrow(EnemyBehavior.Flyer, View, new Vector2(8f, 10f), 6f), "Ngoài cạnh bên (trong lookAhead) vẫn hiện.");
            Assert.AreEqual(5f, EnemyAlertRules.DistanceOutside(View, new Vector2(-9f, 24f)), 1e-4f);
            Assert.AreEqual(0f, EnemyAlertRules.DistanceOutside(View, new Vector2(1f, 1f)));
        }

        [Test]
        public void ArrowPosition_ClampedInsideSafeArea_PointsTowardEnemy()
        {
            var safe = new Rect(0.08f, 0.1f, 0.84f, 0.68f);
            var cases = new[]
            {
                new Vector2(0.5f, 1.3f), new Vector2(-0.2f, 1.1f), new Vector2(1.4f, 1.05f),
                new Vector2(1.2f, 0.5f), new Vector2(-3f, 0.3f), new Vector2(0.95f, 2.5f),
            };
            foreach (var enemy in cases)
            {
                var p = EnemyAlertRules.ArrowPosition(enemy, safe);
                Assert.GreaterOrEqual(p.x, safe.xMin - 1e-5f, $"{enemy}");
                Assert.LessOrEqual(p.x, safe.xMax + 1e-5f, $"{enemy}");
                Assert.GreaterOrEqual(p.y, safe.yMin - 1e-5f, $"{enemy}");
                Assert.LessOrEqual(p.y, safe.yMax + 1e-5f, $"{enemy}");
                var onEdge = Mathf.Abs(p.x - safe.xMin) < 1e-4f || Mathf.Abs(p.x - safe.xMax) < 1e-4f
                             || Mathf.Abs(p.y - safe.yMin) < 1e-4f || Mathf.Abs(p.y - safe.yMax) < 1e-4f;
                Assert.IsTrue(onEdge, $"Mũi tên phải nằm ở mép vùng an toàn: {enemy} → {p}");

                var angle = EnemyAlertRules.ArrowAngle(p, enemy) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Assert.Greater(Vector2.Dot(dir, (enemy - p).normalized), 0.999f, $"Mũi tên phải chỉ về quái: {enemy}");
            }

            var straightUp = EnemyAlertRules.ArrowPosition(new Vector2(0.5f, 1.5f), safe);
            Assert.AreEqual(0.5f, straightUp.x, 1e-4f);
            Assert.AreEqual(safe.yMax, straightUp.y, 1e-4f);
            Assert.AreEqual(90f, EnemyAlertRules.ArrowAngle(straightUp, new Vector2(0.5f, 1.5f)), 1e-3f);
        }

        [Test]
        public void ToViewport_MapsViewRect()
        {
            Assert.AreEqual(new Vector2(0.5f, 0.5f), EnemyAlertRules.ToViewport(View, new Vector2(0f, 10f)));
            Assert.AreEqual(new Vector2(0f, 1.5f), EnemyAlertRules.ToViewport(View, new Vector2(-6f, 30f)));
        }

        [Test]
        public void FirstSighting_NewKindOnly_AndNeverInTutorial()
        {
            var seen = new List<string> { "Slime" };
            Assert.IsTrue(EnemyAlertRules.IsFirstSighting("Bat", seen, true));
            Assert.IsFalse(EnemyAlertRules.IsFirstSighting("Slime", seen, true), "Đã gặp thì không hiện lại.");
            Assert.IsFalse(EnemyAlertRules.IsFirstSighting("Bat", seen, false), "Tutorial không hiện dòng.");
            Assert.IsFalse(EnemyAlertRules.IsFirstSighting("", seen, true));
            Assert.IsTrue(EnemyAlertRules.IsFirstSighting("Bat", null, true), "Không có save vẫn hiện.");
            Assert.AreEqual("enemy.first.slime", EnemyAlertRules.FirstLineKey("Slime"));
        }

        [Test]
        public void FirstLine_IgnoresShowStageGoalSetting()
        {
            var data = SaveData.CreateDefault();
            data.settings.showStageGoal = false;
            Assert.IsTrue(EnemyAlertRules.IsFirstSighting("Bat", data.seenEnemyKinds, true));
        }

        [Test]
        public void EveryEnemyPrefab_HasUniqueKindId_MatchingName_WithLocalizedLine()
        {
            var strings = LocalizationTable.Parse(File.ReadAllText("Assets/_Project/Data/Resources/Localization/strings.csv"));
            var ids = new List<string>();
            foreach (var spec in GameplayPrefabBuilder.Enemies)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
                Assert.IsNotNull(prefab, spec.PrefabPath);
                var enemy = prefab.GetComponent<EnemyBase>();
                Assert.IsNotNull(enemy, spec.PrefabPath);
                Assert.AreEqual(spec.Name, enemy.KindId, $"{spec.Name}: kindId chưa gán – chạy Poinpy/Build/Apply Enemy Kind Ids.");
                ids.Add(enemy.KindId);
                var key = EnemyAlertRules.FirstLineKey(enemy.KindId);
                Assert.IsTrue(strings.TryGet("vi", key, out var vi) && !string.IsNullOrEmpty(vi), $"Thiếu chữ vi {key}");
                Assert.IsTrue(strings.TryGet("en", key, out var en) && !string.IsNullOrEmpty(en), $"Thiếu chữ en {key}");
            }
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "kindId bị trùng.");
        }

        [Test]
        public void FeelConfig_HasAlertNumbers()
        {
            var feel = AssetDatabase.LoadAssetAtPath<FeelConfig>(FeelConfig.AssetPath);
            Assert.IsNotNull(feel);
            Assert.AreEqual(0.8f, feel.enemyAlertSeconds, 1e-4f);
            Assert.AreEqual(1.4f, feel.enemyAlertPopScale, 1e-4f);
            Assert.AreEqual(0.05f, feel.enemyAlertViewportMargin, 1e-4f);
            Assert.AreEqual(6f, feel.enemyArrowLookAhead, 1e-4f);
            Assert.AreEqual(3, feel.enemyArrowMax);
            Assert.AreEqual(3f, feel.enemyArrowBlinkHz, 1e-4f);
            Assert.AreEqual(2.5f, feel.enemyFirstLineSeconds, 1e-4f);
        }

        [Test]
        public void SaveV3_MigratesToV4_KeepsData_EmptySeenKinds()
        {
            var data = JsonUtility.FromJson<SaveData>("{\"version\":3,\"coins\":42,\"ftueCompleted\":true,\"ownedSkins\":[\"Classic_Cat\",\"Sakura_Cat\"],\"equippedSkin\":\"Sakura_Cat\",\"achievementsUnlocked\":[\"stomp_50\"]}");
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(4, data.version);
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual(42, data.coins);
            Assert.IsTrue(data.ftueCompleted);
            Assert.AreEqual("Sakura_Cat", data.equippedSkin);
            CollectionAssert.AreEqual(new[] { "stomp_50" }, data.achievementsUnlocked);
            Assert.IsNotNull(data.seenEnemyKinds);
            Assert.IsEmpty(data.seenEnemyKinds);
        }

        [Test]
        public void Migrate_RepairsSeenKinds_NullDuplicatesAndBlanks()
        {
            var data = SaveData.CreateDefault();
            data.seenEnemyKinds = null;
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.IsNotNull(data.seenEnemyKinds);

            data.seenEnemyKinds = new List<string> { "Bat", "Bat", "", "Slime" };
            Assert.IsTrue(SaveMigrator.Migrate(data));
            CollectionAssert.AreEqual(new[] { "Bat", "Slime" }, data.seenEnemyKinds);
            Assert.IsFalse(SaveMigrator.Migrate(data));
        }

        [Test]
        public void SeenKinds_SurviveJsonRoundTrip()
        {
            var data = SaveData.CreateDefault();
            data.seenEnemyKinds.Add("Ghost");
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            CollectionAssert.AreEqual(new[] { "Ghost" }, back.seenEnemyKinds);
            Assert.IsFalse(SaveMigrator.Migrate(back));
        }
    }
}
