#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class RunSmokeTests
    {
        private static GameObject LoadEnemyPrefab(string name)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Gameplay/{name}.prefab");
            Assert.IsNotNull(prefab, $"Thiếu prefab {name} – chạy Poinpy/Build/Gameplay Prefabs rồi Run Data.");
            return prefab;
        }

        [UnityTest]
        public IEnumerator Biomes_UseFlowerInGarden_AndBirdInIce()
        {
            yield return EnterGameReady();
            var biomes = UnityEditor.AssetDatabase.LoadAssetAtPath<Poinpy.Run.BiomeCatalog>(Poinpy.Run.BiomeCatalog.AssetPath);
            var garden = biomes.Get(0).EnemyBehaviors();
            var ice = biomes.Get(1).EnemyBehaviors();
            CollectionAssert.Contains(garden, EnemyBehavior.Stationary, "Khu Vườn có Flower.");
            Assert.AreEqual(3, ice.Length, "Băng Tuyết: Bat + Ghost + Bird.");
            CollectionAssert.DoesNotContain(ice, EnemyBehavior.Stationary);
            var names = System.Array.ConvertAll(biomes.Get(1).enemyPrefabs, p => p.name);
            CollectionAssert.Contains(names, "Bird");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Bird_FliesFasterThanBat_AndTouchKillsPlayer()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var balance = Bootstrap.Balance;
            var bird = Object.Instantiate(LoadEnemyPrefab("Bird"), life.transform.position + new Vector3(0f, 8f, 0f), Quaternion.identity);
            Assert.AreEqual(EnemyBehavior.Flyer, bird.GetComponent<EnemyBase>().Behavior);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            var x0 = bird.transform.position.x;
            const int steps = 20;
            for (var i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
            var travelled = Mathf.Abs(bird.transform.position.x - x0);
            Assert.AreEqual(balance.birdSpeed * Time.fixedDeltaTime * steps, travelled, 0.15f, "Bird phải bay đúng birdSpeed.");
            Assert.Greater(travelled, balance.flyerSpeed * Time.fixedDeltaTime * steps, "Bird nhanh hơn Bat.");

            bird.transform.position = life.transform.position + Vector3.up * 0.8f;
            yield return WaitUntil(() => life.IsDead, "Bird chạm player mà player không chết.");
            Assert.AreEqual(DeathCause.Enemy, life.LastCause);
            Object.Destroy(bird);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Flower_BobsItsVisual_NotTheRootOrCollider_AndStopsWhenDead()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var flowerGo = Object.Instantiate(LoadEnemyPrefab("Flower"), life.transform.position + new Vector3(3f, 0f, 0f), Quaternion.identity);
            var flower = flowerGo.GetComponent<EnemyBase>();
            var visual = flowerGo.GetComponentInChildren<SpriteRenderer>().transform;
            var collider = flowerGo.GetComponent<CapsuleCollider2D>();
            var size = collider.size;
            float min = float.MaxValue, max = float.MinValue;
            var feel = FeelConfig.Current;
            var frames = Mathf.CeilToInt(feel.stationaryBobSeconds * 2f / Mathf.Max(0.005f, Time.unscaledDeltaTime)) + 30;
            for (var i = 0; i < frames; i++)
            {
                yield return null;
                min = Mathf.Min(min, visual.localScale.y);
                max = Mathf.Max(max, visual.localScale.y);
            }
            Assert.Greater(max - min, feel.stationaryBobAmount * 1.2f, $"Flower phải nhún rõ (cao {min:0.00}..{max:0.00}).");
            Assert.AreEqual(Vector3.one, flowerGo.transform.localScale, "Scale root (vật lý) không được đổi.");
            Assert.AreEqual(size, collider.size, "Collider không được đổi.");

            flower.Kill();
            yield return null;
            yield return null;
            if (visual != null) Assert.AreEqual(Vector3.one, visual.localScale, "Chết rồi thì về scale gốc, thôi nhún (clip Hurt/Die không bị méo).");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Flower_StaysPut_AndStompKillsIt()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var body = life.GetComponent<Rigidbody2D>();
            var spot = life.transform.position + new Vector3(2f, 0f, 0f);
            var flowerGo = Object.Instantiate(LoadEnemyPrefab("Flower"), spot, Quaternion.identity);
            var flower = flowerGo.GetComponent<EnemyBase>();
            Assert.AreEqual(EnemyBehavior.Stationary, flower.Behavior);
            for (var i = 0; i < 100; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(spot.x, flowerGo.transform.position.x, 0.001f, "Flower không được đi.");
            Assert.AreEqual(spot.y, flowerGo.transform.position.y, 0.001f, "Flower không được rơi/bay.");
            Assert.IsFalse(life.IsDead);

            body.position = (Vector2)spot + new Vector2(0f, 2.5f);
            body.velocity = new Vector2(0f, -8f);
            yield return WaitUntil(() => flower == null || flower.IsDead || life.IsDead, "Player thả xuống đầu Flower mà không có gì xảy ra.");
            Assert.IsFalse(life.IsDead, "Dẫm Flower từ trên không được làm chết player.");
            Assert.IsTrue(flower != null && flower.IsDead || flower == null, "Flower phải chết khi bị dẫm.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Stomp_DropsCoinPerStomp_IntoRunCoins()
        {
            yield return EnterGameReady();
            var balance = GameContext.Balance;
            Assert.Greater(balance.coinPerStomp, 0);
            var life = Object.FindObjectOfType<PlayerLife>();
            var session = Object.FindObjectOfType<Poinpy.Run.StageSession>();
            var body = life.GetComponent<Rigidbody2D>();
            var spot = life.transform.position + new Vector3(2f, 0f, 0f);
            var flower = Object.Instantiate(LoadEnemyPrefab("Flower"), spot, Quaternion.identity).GetComponent<EnemyBase>();
            for (var i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            var before = session.Coins;
            var drops = 0;
            void Count(Vector3 _) => drops++;
            GameEvents.CoinCollected += Count;
            try
            {
                body.position = (Vector2)spot + new Vector2(0f, 2.5f);
                body.velocity = new Vector2(0f, -8f);
                yield return WaitUntil(() => flower == null || flower.IsDead || life.IsDead, "Player thả xuống đầu Flower mà không có gì xảy ra.");
            }
            finally
            {
                GameEvents.CoinCollected -= Count;
            }
            Assert.IsFalse(life.IsDead);
            Assert.AreEqual(balance.coinPerStomp, drops, "mỗi lần dậm rơi đúng coinPerStomp coin");
            Assert.AreEqual(before + balance.coinPerStomp, session.Coins, "coin dậm quái tự cộng vào coin trong ải");
            AssertNoErrors();
        }
    }
}
#endif
