#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace Kelimeh.DomainTests
{
    /// <summary>Marks a public static, parameterless method as a test case.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute
    {
        public TestAttribute(string description) => Description = description;
        public string Description { get; }
    }

    /// <summary>Thrown by <see cref="Check"/> when an assertion fails.</summary>
    public sealed class CheckFailedException : Exception
    {
        public CheckFailedException(string message) : base(message) { }
    }

    /// <summary>Assertions. Deliberately dependency-free so CI needs no restore.</summary>
    public static class Check
    {
        public static void That(bool condition, string message)
        {
            if (!condition) throw new CheckFailedException(message);
        }

        public static void False(bool condition, string message) => That(!condition, message);

        /// <summary>Compares doubles within a tolerance, for values that go through floating-point maths.</summary>
        public static void Near(double expected, double actual, string message, double tolerance = 1e-9)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                throw new CheckFailedException(
                    message + Environment.NewLine +
                    "      expected: " + expected.ToString("R") + " (±" + tolerance.ToString("R") + ")" +
                    Environment.NewLine +
                    "        actual: " + actual.ToString("R"));
            }
        }

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new CheckFailedException(
                    message + Environment.NewLine +
                    "      expected: " + Describe(expected) + Environment.NewLine +
                    "        actual: " + Describe(actual));
            }
        }

        public static void SequenceEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual, string message)
        {
            List<T> e = expected.ToList();
            List<T> a = actual.ToList();
            if (!e.SequenceEqual(a))
            {
                throw new CheckFailedException(
                    message + Environment.NewLine +
                    "      expected: [" + string.Join(", ", e.Select(Describe)) + "]" + Environment.NewLine +
                    "        actual: [" + string.Join(", ", a.Select(Describe)) + "]");
            }
        }

        public static void Throws<TException>(Action action, string message) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }
            throw new CheckFailedException(message + " (expected " + typeof(TException).Name + ")");
        }

        private static string Describe<T>(T value)
        {
            if (value == null) return "<null>";
            if (value is string s) return "\"" + s + "\"";
            if (value is IEnumerable enumerable && !(value is string))
            {
                var parts = new List<string>();
                foreach (object? item in enumerable) parts.Add(item?.ToString() ?? "<null>");
                return "[" + string.Join(", ", parts) + "]";
            }
            return value.ToString() ?? "<null>";
        }
    }

    /// <summary>Discovers and runs every <see cref="TestAttribute"/> method in the assembly.</summary>
    public static class TestRunner
    {
        public static int RunAll()
        {
            List<MethodInfo> tests = Assembly.GetExecutingAssembly()
                .GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Where(m => m.GetCustomAttribute<TestAttribute>() != null)
                .OrderBy(m => m.DeclaringType!.Name, StringComparer.Ordinal)
                .ThenBy(m => m.Name, StringComparer.Ordinal)
                .ToList();

            var failures = new List<string>();
            string? currentGroup = null;
            var stopwatch = Stopwatch.StartNew();

            foreach (MethodInfo test in tests)
            {
                string group = test.DeclaringType!.Name;
                if (group != currentGroup)
                {
                    currentGroup = group;
                    Console.WriteLine();
                    Console.WriteLine("  " + group);
                }

                string description = test.GetCustomAttribute<TestAttribute>()!.Description;
                try
                {
                    test.Invoke(null, null);
                    Console.WriteLine("    PASS  " + description);
                }
                catch (TargetInvocationException ex)
                {
                    Exception inner = ex.InnerException ?? ex;
                    Console.WriteLine("    FAIL  " + description);
                    Console.WriteLine("          " + inner.Message.Replace(Environment.NewLine, Environment.NewLine + "          "));
                    failures.Add(group + "." + test.Name + ": " + description);
                }
            }

            stopwatch.Stop();
            Console.WriteLine();
            Console.WriteLine(new string('-', 68));
            Console.WriteLine(
                (failures.Count == 0 ? "ALL GREEN" : "FAILED") +
                "   " + (tests.Count - failures.Count) + "/" + tests.Count +
                " passed in " + stopwatch.ElapsedMilliseconds + " ms");

            if (failures.Count > 0)
            {
                Console.WriteLine();
                foreach (string failure in failures) Console.WriteLine("  x " + failure);
            }

            return failures.Count == 0 ? 0 : 1;
        }
    }
}
