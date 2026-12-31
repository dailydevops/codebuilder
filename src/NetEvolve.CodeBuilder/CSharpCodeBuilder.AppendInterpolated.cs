namespace NetEvolve.CodeBuilder;

using System;
using System.Runtime.CompilerServices;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Appends an interpolated string to the current builder.
    /// </summary>
    /// <param name="handler">The interpolated string handler built by the compiler.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <example>
    /// <code>
    /// builder.AppendInterpolated($"public {typeName} {memberName}");
    /// </code>
    /// </example>
    public CSharpCodeBuilder AppendInterpolated(
#pragma warning disable IDE0060 // Remove unused parameter
        [InterpolatedStringHandlerArgument("")] ref CSharpInterpolatedStringHandler handler
#pragma warning restore IDE0060 // Remove unused parameter
    ) => this;

    /// <summary>
    /// Appends an interpolated string followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="handler">The interpolated string handler built by the compiler.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <example>
    /// <code>
    /// builder.AppendLineInterpolated($"public class {className}");
    /// </code>
    /// </example>
    public CSharpCodeBuilder AppendLineInterpolated(
#pragma warning disable IDE0060 // Remove unused parameter
        [InterpolatedStringHandlerArgument("")] ref CSharpInterpolatedStringHandler handler
#pragma warning restore IDE0060 // Remove unused parameter
    ) => AppendLine();

    internal void HandlerEnsureIndented() => EnsureIndented();

    internal void HandlerRawAppend(string? value)
    {
        if (value is not null && value.Length != 0)
        {
            AppendChars(value);
            TrackLineBreak(value[value.Length - 1]);
        }
    }

    // The handler has already written the indentation; a line break within the interpolated string must not add another one.
    internal void HandlerRawAppend(long value)
    {
        _isNewline = false;
        _ = Append(value);
    }

    internal void HandlerRawAppend(char value, int repeatCount)
    {
        _isNewline = false;
        AppendRepeated(value, repeatCount);
    }

    internal void HandlerRawAppend(ReadOnlySpan<char> value)
    {
        if (!value.IsEmpty)
        {
            AppendChars(value);
            TrackLineBreak();
        }
    }
}
