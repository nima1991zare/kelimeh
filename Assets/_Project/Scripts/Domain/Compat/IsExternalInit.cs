// Polyfill enabling C# 9 `init` accessors and records on the netstandard2.1
// target that Unity compiles against. The BCL ships this type from .NET 5
// onward, so it is excluded when building the desktop test harness.
#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
#endif
