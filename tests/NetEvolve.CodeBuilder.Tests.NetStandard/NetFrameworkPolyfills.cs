#if NETFRAMEWORK
#pragma warning disable NE0002 // The namespace of the tests, so that they find these members.
namespace NetEvolve.CodeBuilder.Tests.Unit;

#pragma warning restore NE0002

using System;

/// <summary>
/// The members of modern .NET that the linked unit tests use.
/// </summary>
internal static class NetFrameworkPolyfills
{
    // The overload without a comparison is ordinal.
    public static string Replace(
        this string value,
        string oldValue,
        string? newValue,
        StringComparison comparisonType
    ) =>
        comparisonType == StringComparison.Ordinal
            ? value.Replace(oldValue, newValue)
            : throw new NotSupportedException();

    extension(ArgumentNullException)
    {
        public static void ThrowIfNull(object? argument)
        {
            if (argument is null)
            {
                throw new ArgumentNullException(nameof(argument));
            }
        }
    }
}
#endif
