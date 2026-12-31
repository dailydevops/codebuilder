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
    /// <remarks>The parts are written while the string is evaluated. If a value throws an exception, the parts before it
    /// remain in the builder.</remarks>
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
    /// <remarks>The parts are written while the string is evaluated. If a value throws an exception, the parts before it
    /// remain in the builder, and no line terminator is written.</remarks>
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

    /// <summary>
    /// Appends an interpolated string to the current builder if the condition is <see langword="true"/>.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="handler">The interpolated string handler built by the compiler.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// Values are formatted like in <see cref="AppendInterpolated"/>. If the condition is <see langword="false"/>, the
    /// expressions in the interpolated string are not evaluated, unlike with <see cref="AppendIf(bool, string?)"/>.
    /// </remarks>
    /// <example>
    /// <code>
    /// builder.AppendInterpolatedIf(baseName is not null, $" : {baseName}");
    /// </code>
    /// </example>
    public CSharpCodeBuilder AppendInterpolatedIf(
#pragma warning disable IDE0060 // Remove unused parameter
        bool condition,
        [InterpolatedStringHandlerArgument("", nameof(condition))] ref CSharpInterpolatedStringHandler handler
#pragma warning restore IDE0060 // Remove unused parameter
    ) => this;

    /// <summary>
    /// Appends an interpolated string followed by a line terminator if the condition is <see langword="true"/>.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="handler">The interpolated string handler built by the compiler.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// Values are formatted like in <see cref="AppendLineInterpolated"/>. If the condition is <see langword="false"/>,
    /// nothing is appended and the expressions in the interpolated string are not evaluated, unlike with
    /// <see cref="AppendLineIf(bool, string?)"/>.
    /// </remarks>
    /// <example>
    /// <code>
    /// builder.AppendLineInterpolatedIf(isSealed, $"sealed partial class {className}");
    /// </code>
    /// </example>
    public CSharpCodeBuilder AppendLineInterpolatedIf(
#pragma warning disable IDE0060 // Remove unused parameter
        bool condition,
        [InterpolatedStringHandlerArgument("", nameof(condition))] ref CSharpInterpolatedStringHandler handler
#pragma warning restore IDE0060 // Remove unused parameter
    ) => condition ? AppendLine() : this;

    internal void HandlerEnsureIndented() => EnsureIndented();

    // The value must not be empty.
    internal void HandlerRawAppend(string value)
    {
        AppendChars(value);
        TrackLineBreak(value[value.Length - 1]);
    }

    // The handler has already written the indentation; a line break within the interpolated string must not add another one.
    internal void HandlerRawAppend(long value)
    {
        _isNewline = false;
        AppendInteger(value);
    }

#if !NET6_0_OR_GREATER
    // An unsigned value beyond long.MaxValue arrives as a negative number; its last digit is written separately.
    internal static int HandlerIntegerLength(long number, bool isUnsigned) =>
        isUnsigned && number < 0
            ? GetIntegerLength((long)(unchecked((ulong)number) / 10)) + 1
            : GetIntegerLength(number);

    internal void HandlerRawAppend(long number, bool isUnsigned)
    {
        if (isUnsigned && number < 0)
        {
            var value = unchecked((ulong)number);
            HandlerRawAppend((long)(value / 10));
            number = (long)(value % 10);
        }

        HandlerRawAppend(number);
    }
#endif

    internal void HandlerRawAppend(char value, int repeatCount)
    {
        _isNewline = false;
        AppendRepeated(value, repeatCount);
    }

    // The value must not be empty.
    internal void HandlerRawAppend(ReadOnlySpan<char> value)
    {
        AppendChars(value);
        TrackLineBreak();
    }
}
