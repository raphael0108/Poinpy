using System;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>WebGL: chuyển save từ thư mục theo hash URL sang thư mục cố định (giả lập cấu trúc /idbfs bằng thư mục tạm).</summary>
    public class WebGLSaveMigrationTests
    {
        private const string HashA = "0123456789abcdef0123456789abcdef";
        private const string HashB = "fedcba9876543210fedcba9876543210";
        private const string HashC = "aaaabbbbccccddddeeeeffff00001111";

        private string root;
        private string target;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "poinpy_idbfs_" + Path.GetRandomFileName());
            Directory.CreateDirectory(root);
            target = Path.Combine(root, SavePaths.WebGLFolderName);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        private string WriteOld(string hash, SaveData data, string fileName = SaveStore.FileName)
        {
            var dir = Path.Combine(root, hash);
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, fileName);
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            return path;
        }

        private static SaveData Progress(int runs, int biomes = 1, int coins = 0, bool ftue = false, params string[] extraSkins)
        {
            var d = SaveData.CreateDefault();
            d.stats.runsPlayed = runs;
            d.unlockedBiomeCount = biomes;
            d.coins = coins;
            d.ftueCompleted = ftue;
            d.ownedSkins.AddRange(extraSkins);
            return d;
        }

        private SaveData LoadTarget() => new SaveStore(target, null).Load();

        [Test]
        public void NoFixedSave_OldSaveInHashFolder_IsCopied()
        {
            var src = WriteOld(HashA, Progress(7, 2, 321, true, "Golden_King"));

            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out var from));

            Assert.AreEqual(src, from);
            Assert.AreEqual(File.ReadAllText(src), File.ReadAllText(Path.Combine(target, SaveStore.FileName)));
            var loaded = LoadTarget();
            Assert.AreEqual(321, loaded.coins);
            Assert.AreEqual(7, loaded.stats.runsPlayed);
            Assert.IsTrue(loaded.ftueCompleted, "FTUE nằm trong JSON nên phải theo sang");
            Assert.Contains("Golden_King", loaded.ownedSkins);
        }

        [Test]
        public void OldSave_IsKept_AndNoTempFileLeft()
        {
            var src = WriteOld(HashA, Progress(3));
            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out _));

            Assert.IsTrue(File.Exists(src), "không xoá save cũ");
            Assert.IsFalse(File.Exists(Path.Combine(target, SaveStore.FileName + WebGLSaveMigration.MigratingSuffix)));
        }

        [Test]
        public void FixedSaveExists_DoesNothing()
        {
            WriteOld(HashA, Progress(9, coins: 999));
            Directory.CreateDirectory(target);
            var fixedFile = Path.Combine(target, SaveStore.FileName);
            File.WriteAllText(fixedFile, JsonUtility.ToJson(Progress(1, coins: 5)));
            var before = File.ReadAllText(fixedFile);

            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, root, out var from));

            Assert.IsNull(from);
            Assert.AreEqual(before, File.ReadAllText(fixedFile));
        }

        [Test]
        public void OnlyFixedBackupExists_DoesNothing()
        {
            WriteOld(HashA, Progress(9));
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, SaveStore.FileName + SaveStore.BackupSuffix), JsonUtility.ToJson(Progress(1)));

            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, root, out _));
            Assert.IsFalse(File.Exists(Path.Combine(target, SaveStore.FileName)));
        }

        [Test]
        public void SecondRun_AfterMigrating_DoesNotCopyAgain()
        {
            WriteOld(HashA, Progress(4));
            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out _));
            WriteOld(HashB, Progress(50));

            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, root, out _));
            Assert.AreEqual(4, LoadTarget().stats.runsPlayed);
        }

        [Test]
        public void MultipleSaves_PicksMostProgress_EvenIfEmptyOneIsNewer()
        {
            var rich = WriteOld(HashA, Progress(runs: 12, biomes: 3, coins: 10));
            File.SetLastWriteTimeUtc(rich, DateTime.UtcNow.AddDays(-30));
            var empty = WriteOld(HashB, Progress(runs: 0, coins: 99999));
            File.SetLastWriteTimeUtc(empty, DateTime.UtcNow);

            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out var from));

            Assert.AreEqual(rich, from);
            Assert.AreEqual(12, LoadTarget().stats.runsPlayed);
        }

        [Test]
        public void SameProgress_PicksNewerFile()
        {
            var older = WriteOld(HashA, Progress(runs: 5, coins: 1));
            File.SetLastWriteTimeUtc(older, DateTime.UtcNow.AddDays(-2));
            var newer = WriteOld(HashB, Progress(runs: 5, coins: 2));
            File.SetLastWriteTimeUtc(newer, DateTime.UtcNow);

            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out var from));
            Assert.AreEqual(newer, from);
        }

        [Test]
        public void TieOnRuns_BiomeThenSkinsThenFtueDecide()
        {
            var a = WriteOld(HashA, Progress(runs: 2, biomes: 1, ftue: true));
            var b = WriteOld(HashB, Progress(runs: 2, biomes: 3));
            var c = WriteOld(HashC, Progress(2, 3, 0, false, "Golden_King"));
            File.SetLastWriteTimeUtc(a, DateTime.UtcNow);
            File.SetLastWriteTimeUtc(b, DateTime.UtcNow);

            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out var from));
            Assert.AreEqual(c, from, "cùng số run và biome → nhiều skin hơn thắng");
        }

        [Test]
        public void CorruptSaveJson_FallsBackToBak()
        {
            var dir = Path.Combine(root, HashA);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, SaveStore.FileName), "{ not json");
            var bak = WriteOld(HashA, Progress(runs: 6, coins: 77), SaveStore.FileName + SaveStore.BackupSuffix);

            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out var from));

            Assert.AreEqual(bak, from);
            Assert.AreEqual(77, LoadTarget().coins);
        }

        [Test]
        public void OtherGameSaveJson_IsIgnored()
        {
            var dir = Path.Combine(root, HashA);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, SaveStore.FileName), "{\"score\":123,\"level\":4}");

            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, root, out _));
            Assert.IsFalse(Directory.Exists(target));
        }

        [Test]
        public void NonHashFolder_IsIgnored()
        {
            WriteOld("not_a_hash_folder", Progress(10));
            WriteOld("0123456789abcdef0123456789abcde", Progress(10)); // 31 ký tự
            WriteOld("0123456789abcdef0123456789abcdeg", Progress(10)); // có ký tự không phải hex

            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, root, out _));
        }

        [Test]
        public void NothingFound_ReturnsFalse_AndCreatesNothing()
        {
            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, root, out var from));
            Assert.IsNull(from);
            Assert.IsFalse(Directory.Exists(target));
        }

        [Test]
        public void MissingSearchRoot_ReturnsFalse()
        {
            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, Path.Combine(root, "khong_ton_tai"), out _));
            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, null, out _));
            Assert.IsFalse(WebGLSaveMigration.TryMigrate(null, root, out _));
        }

        [Test]
        public void OldSave_WithoutUnlockedBiomeCount_IsStillRecognized()
        {
            // Save từ bản cũ: chỉ có ownedSkins + equippedSkin (+ vài trường), thiếu unlockedBiomeCount và phần còn lại.
            var dir = Path.Combine(root, HashA);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, SaveStore.FileName),
                "{\"coins\":150,\"ownedSkins\":[\"Classic_Cat\",\"Golden_King\"],\"equippedSkin\":\"Golden_King\"}");

            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out _));

            var loaded = LoadTarget();
            Assert.AreEqual(150, loaded.coins);
            Assert.AreEqual("Golden_King", loaded.equippedSkin);
            Assert.GreaterOrEqual(loaded.unlockedBiomeCount, 1);
            Assert.AreEqual(SaveData.CurrentVersion, loaded.version, "SaveMigrator vẫn nâng version khi Load");
        }

        [Test]
        public void LooksLikePoinpySave_RequiresOnlyOwnedSkinsAndEquippedSkin()
        {
            Assert.IsTrue(WebGLSaveMigration.LooksLikePoinpySave("{\"ownedSkins\":[],\"equippedSkin\":\"x\"}"));
            Assert.IsFalse(WebGLSaveMigration.LooksLikePoinpySave("{\"ownedSkins\":[]}"));
            Assert.IsFalse(WebGLSaveMigration.LooksLikePoinpySave("{\"equippedSkin\":\"x\"}"));
            Assert.IsFalse(WebGLSaveMigration.LooksLikePoinpySave(""));
            Assert.IsFalse(WebGLSaveMigration.LooksLikePoinpySave(null));
        }

        [Test]
        public void CopyFailure_DoesNotThrow_ReturnsFalse()
        {
            WriteOld(HashA, Progress(5));
            // Đích nằm "dưới" một file → CreateDirectory ném lỗi; phải nuốt và trả false.
            var blocker = Path.Combine(root, "blocker");
            File.WriteAllText(blocker, "x");
            var badTarget = Path.Combine(blocker, SavePaths.WebGLFolderName);

            var ok = true;
            Assert.DoesNotThrow(() => ok = WebGLSaveMigration.TryMigrate(badTarget, root, out _));
            Assert.IsFalse(ok);
        }

        [Test]
        public void StaleMigratingFile_IsNotTreatedAsSave_AndIsOverwritten()
        {
            WriteOld(HashA, Progress(8, coins: 42));
            Directory.CreateDirectory(target);
            var stale = Path.Combine(target, SaveStore.FileName + WebGLSaveMigration.MigratingSuffix);
            File.WriteAllText(stale, "chép dở");

            Assert.IsTrue(WebGLSaveMigration.TryMigrate(target, root, out _));

            Assert.IsFalse(File.Exists(stale));
            Assert.AreEqual(42, LoadTarget().coins);
        }

        [Test]
        public void TargetFolder_IsNeverUsedAsSource()
        {
            // Thư mục cố định có tên không phải hash nên không bao giờ bị quét; vẫn kiểm tra không chép từ chính nó.
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, SaveStore.FileName + ".other"), JsonUtility.ToJson(Progress(3)));
            Assert.IsFalse(WebGLSaveMigration.TryMigrate(target, root, out _));
        }

        [Test]
        public void IsHashName_Accepts32HexOnly()
        {
            Assert.IsTrue(WebGLSaveMigration.IsHashName(HashA));
            Assert.IsTrue(WebGLSaveMigration.IsHashName(HashA.ToUpperInvariant()));
            Assert.IsFalse(WebGLSaveMigration.IsHashName(SavePaths.WebGLFolderName));
            Assert.IsFalse(WebGLSaveMigration.IsHashName(null));
            Assert.IsFalse(WebGLSaveMigration.IsHashName(""));
        }
    }
}
