using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    [Explicit("Chẩn đoán chạy lặp; gọi đích danh bằng -testFilter.")]
    public class TutorialFullRunStress
    {
        private const string Target = nameof(TutorialFlowPlayTests.Ftue_FullRun_ByBot);

        private static int Iterations => int.TryParse(Environment.GetEnvironmentVariable("POINPY_STRESS_N"), out var n) && n > 0 ? n : 20;

        private static string Mode => Environment.GetEnvironmentVariable("POINPY_STRESS_MODE") ?? "prefix";

        [UnityTest, Timeout(int.MaxValue)]
        public IEnumerator FullRun_AfterOtherTutorialTests_Repeated()
        {
            var cases = Cases();
            var before = cases.TakeWhile(c => c.Name != Target).ToList();
            var target = cases.First(c => c.Name == Target);
            if (Mode == "pair") before = before.Skip(Math.Max(0, before.Count - 1)).ToList();
            else if (Mode == "alone") before.Clear();
            Debug.Log($"[Stress] mode={Mode} n={Iterations} trước Target: {string.Join(", ", before.Select(c => c.Label))}");

            var summary = new List<string>();
            var failures = 0;
            for (var i = 1; i <= Iterations; i++)
            {
                foreach (var c in before)
                {
                    string err = null;
                    yield return RunCase(c, e => err = e);
                    if (err != null) Debug.Log($"[Stress] lần {i}: test trước {c.Label} hỏng: {First(err)}");
                }
                string targetErr = null;
                var t0 = Time.realtimeSinceStartup;
                yield return RunCase(target, e => targetErr = e);
                var line = $"lần {i}: {(targetErr == null ? "QUA" : "HỎNG")} ({Time.realtimeSinceStartup - t0:0.0}s)";
                if (targetErr != null)
                {
                    failures++;
                    Debug.Log($"[Stress] {line}\n{targetErr}");
                }
                else Debug.Log($"[Stress] {line}");
                summary.Add(line);
            }
            Debug.Log($"[Stress] TỔNG {Iterations - failures}/{Iterations} qua\n  " + string.Join("\n  ", summary));
            Assert.AreEqual(0, failures, "Có lần Ftue_FullRun_ByBot hỏng:\n" + string.Join("\n", summary));
        }

        private static string First(string s)
        {
            var i = s.IndexOf('\n');
            return i < 0 ? s : s.Substring(0, i);
        }

        private sealed class Case
        {
            public string Name;
            public string Label;
            public MethodInfo Method;
            public object[] Args;
        }

        private static List<Case> Cases()
        {
            var type = typeof(TutorialFlowPlayTests);
            var list = new List<Case>();
            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.GetCustomAttribute<UnityTestAttribute>() == null) continue;
                var ps = m.GetParameters();
                if (ps.Length == 0)
                {
                    list.Add(new Case { Name = m.Name, Label = m.Name, Method = m, Args = new object[0] });
                    continue;
                }
                var source = ps[0].GetCustomAttribute<ValueSourceAttribute>();
                var member = type.GetField(source.SourceName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                foreach (var v in (IEnumerable)member.GetValue(null))
                    list.Add(new Case { Name = m.Name, Label = $"{m.Name}({v})", Method = m, Args = new[] { v } });
            }
            return list.OrderBy(c => c.Name, StringComparer.Ordinal).ToList();
        }

        private static IEnumerator RunCase(Case c, Action<string> onError)
        {
            var fixture = new TutorialFlowPlayTests();
            string err = null;
            try { fixture.SetUp(); }
            catch (Exception e) { err = "SetUp: " + e; }
            if (err == null) yield return Drive((IEnumerator)c.Method.Invoke(fixture, c.Args), e => err = e.Message + "\n" + e.StackTrace);
            string tearErr = null;
            yield return Drive(fixture.TearDown(), e => tearErr = e.Message);
            if (tearErr != null) err = (err ?? "") + "\nTearDown: " + tearErr;
            if (err != null) onError(err);
        }

        private static IEnumerator Drive(IEnumerator root, Action<Exception> onError)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                bool moved;
                try { moved = stack.Peek().MoveNext(); }
                catch (Exception e)
                {
                    onError(e is TargetInvocationException t && t.InnerException != null ? t.InnerException : e);
                    yield break;
                }
                if (!moved)
                {
                    stack.Pop();
                    continue;
                }
                if (stack.Peek().Current is IEnumerator nested)
                {
                    stack.Push(nested);
                    continue;
                }
                yield return stack.Peek().Current;
            }
        }
    }
}
