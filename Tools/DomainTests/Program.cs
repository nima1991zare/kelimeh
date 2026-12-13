#nullable enable
using System;
using System.Text;

namespace Kelimeh.DomainTests
{
    /// <summary>
    /// Entry point for the domain test suite. Exits non-zero on any failure so
    /// the GitHub Actions quality gate can depend on it.
    /// </summary>
    public static class Program
    {
        public static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("Kelimeh — domain test suite");
            LexiconReport.Print();
            return TestRunner.RunAll();
        }
    }
}
