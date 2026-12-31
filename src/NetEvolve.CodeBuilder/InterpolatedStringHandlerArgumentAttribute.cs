#if !NET6_0_OR_GREATER
#pragma warning disable NE0002 // The compiler finds the attribute by its full name, an internal definition is enough.
namespace System.Runtime.CompilerServices;

#pragma warning restore NE0002

[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
internal sealed class InterpolatedStringHandlerArgumentAttribute(params string[] arguments) : Attribute
{
    public string[] Arguments { get; } = arguments;
}
#endif
