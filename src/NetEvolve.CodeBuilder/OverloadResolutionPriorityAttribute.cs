#if !NET9_0_OR_GREATER
#pragma warning disable NE0002 // The compiler finds the attribute by its full name, an internal definition is enough.
namespace System.Runtime.CompilerServices;

#pragma warning restore NE0002

[AttributeUsage(
    AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Property,
    AllowMultiple = false,
    Inherited = false
)]
internal sealed class OverloadResolutionPriorityAttribute(int priority) : Attribute
{
    public int Priority { get; } = priority;
}
#endif
