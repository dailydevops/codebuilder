namespace NetEvolve.CodeBuilder;

using System;
using System.Runtime.CompilerServices;

/// <summary>
/// Custom interpolated string handler for multi-line text in <see cref="CSharpCodeBuilder"/>.
/// </summary>
/// <remarks>
/// This handler is instantiated by the compiler when an interpolated string is passed to
/// <see cref="CSharpCodeBuilder.AppendLines(ref CSharpLinesInterpolatedStringHandler)"/> or
/// <see cref="CSharpCodeBuilder.AppendText"/>.
/// It appends each literal and formatted part directly to the builder. Every line, also inside a value, starts with the
/// current indentation; empty lines stay empty.
/// </remarks>
[InterpolatedStringHandler]
public ref struct CSharpLinesInterpolatedStringHandler
{
    private readonly CSharpCodeBuilder _owner;
    private bool _pendingCarriageReturn;

    /// <summary>
    /// Initializes a new instance of the <see cref="CSharpLinesInterpolatedStringHandler"/> struct.
    /// </summary>
    /// <param name="literalLength">The total length of all literal parts (hint for capacity).</param>
    /// <param name="formattedCount">The number of formatted holes in the interpolated string.</param>
    /// <param name="builder">The <see cref="CSharpCodeBuilder"/> to append to.</param>
    public CSharpLinesInterpolatedStringHandler(int literalLength, int formattedCount, CSharpCodeBuilder builder)
    {
        _owner = builder;
        _pendingCarriageReturn = false;
        builder?.HandlerReserve(literalLength, formattedCount);
    }

    // A '\r' at the end of the last part is not followed by '\n', so it is text.
    internal void Complete()
    {
        if (_pendingCarriageReturn)
        {
            _pendingCarriageReturn = false;
            _owner.HandlerAppendCarriageReturn();
        }
    }

    private void Format<T>(T value, int alignment, string? format)
    {
        // Strings need no formatting; appending them directly avoids a second copy.
        if (alignment == 0 && value is string text)
        {
            AppendLiteral(text);
            return;
        }

#if NET6_0_OR_GREATER
        FormatOnStack(value, alignment, format);
#else
        AppendLiteral(CSharpInterpolatedStringHandler.ToText(value, alignment, format));
#endif
    }

#if NET6_0_OR_GREATER
    // Separate method, so that the string path above does not pay for the stack buffer.
    [SkipLocalsInit] // Only the written part of the buffer is read.
    private void FormatOnStack<T>(T value, int alignment, string? format)
    {
        Span<char> buffer = stackalloc char[256];
        if (CSharpInterpolatedStringHandler.TryFormat(buffer, value, alignment, format, out var charsWritten))
        {
            AppendFormatted((ReadOnlySpan<char>)buffer.Slice(0, charsWritten));
            return;
        }

        AppendLiteral(CSharpInterpolatedStringHandler.ToText(value, alignment, format));
    }
#endif

    /// <summary>Appends a literal string part of the interpolated string.</summary>
    /// <param name="value">The literal string to append.</param>
    public void AppendLiteral(string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _pendingCarriageReturn = _owner.HandlerAppendLines(value!, _pendingCarriageReturn);
        }
    }

    /// <summary>Appends a formatted value from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    public void AppendFormatted<T>(T value) => Format(value, 0, null);

    /// <summary>Appends a formatted value with a format string from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="format">The format string. Ignored if the value does not implement <see cref="IFormattable"/>.</param>
    public void AppendFormatted<T>(T value, string? format) => Format(value, 0, format);

    /// <summary>Appends a formatted value with alignment from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="alignment">Minimum width of the whole value; negative values left-align.</param>
    public void AppendFormatted<T>(T value, int alignment) => Format(value, alignment, null);

    /// <summary>Appends a formatted value with alignment and format string from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="alignment">Minimum width of the whole value; negative values left-align.</param>
    /// <param name="format">The format string. Ignored if the value does not implement <see cref="IFormattable"/>.</param>
    public void AppendFormatted<T>(T value, int alignment, string? format) => Format(value, alignment, format);

    /// <summary>Appends a <see cref="ReadOnlySpan{T}"/> value from the interpolated string.</summary>
    /// <param name="value">The span to append.</param>
    public void AppendFormatted(scoped ReadOnlySpan<char> value)
    {
        if (!value.IsEmpty)
        {
            _pendingCarriageReturn = _owner.HandlerAppendLines(value, _pendingCarriageReturn);
        }
    }
}
