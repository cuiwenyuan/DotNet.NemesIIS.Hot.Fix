using System;
using System.Collections.Generic;

namespace DotNet.NemesIIS.Hot.Fix.Tests
{
    /// <summary>零依赖迷你测试框架（不引 xUnit/NUnit）。</summary>
    public static class TestRunner
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> _failures = new List<string>();

        public static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("  [PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                string msg = "  [FAIL] " + name + " -> " + ex.Message;
                _failures.Add(msg);
                Console.WriteLine(msg);
            }
        }

        public static void Equal<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception((message ?? "断言相等失败") + " 期望=" + expected + " 实际=" + actual);
        }

        public static void True(bool condition, string message = "断言为真失败")
        {
            if (!condition) throw new Exception(message);
        }

        public static void False(bool condition, string message = "断言为假失败")
        {
            if (condition) throw new Exception(message);
        }

        public static void IsNull(object obj, string message = "断言为 null 失败")
        {
            if (obj != null) throw new Exception(message + " 实际=" + obj);
        }

        public static void NotNull(object obj, string message = "断言非 null 失败")
        {
            if (obj == null) throw new Exception(message);
        }

        public static void Throws<T>(Action action, string message = "断言抛出异常失败") where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            catch (Exception ex) { throw new Exception(message + " 实际抛出 " + ex.GetType().Name); }
            throw new Exception(message + " 未抛出异常");
        }

        public static int Summary()
        {
            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("测试完成: 通过 " + _passed + " / 失败 " + _failed);
            if (_failed > 0)
            {
                Console.WriteLine("失败项:");
                foreach (var f in _failures) Console.WriteLine(f);
            }
            Console.WriteLine("========================================");
            return _failed;
        }
    }
}
