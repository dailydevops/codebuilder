namespace NetEvolve.CodeBuilder;

using System;
using System.Runtime.CompilerServices;

/// <summary>
/// Custom interpolated string handler for multi-line text in <see cref="CSharpCodeBuilder"/>.
/// </summary>
/// <remarks>
/// This handler is instantiated by the compiler when an interpolated string is passed to
/// <see cref="CSharpCodeBuilder.AppendLines(ref CSharpLinesInterpolatedStringHandler)"/> or
/// <see cref="CSharpCodeBuilder.AppendText(ref CSharpLinesInterpolatedStringHandler)"/>.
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
        // The type check is constant per type; without it, .NET Framework would box every value type for the string check.
        if (alignment == 0 && default(T) is null && value is string text)
        {
            AppendLiteral(text);
            return;
        }

#if NET6_0_OR_GREATER
        // Written directly into the buffer. Without a format, these values are never empty and have no line break;
        // char can be a line break.
        if (
            alignment == 0
            && typeof(T).IsValueType
            && typeof(T) != typeof(char)
            && CSharpInterpolatedStringHandler.DirectFormat<T>.IsSupported
            && string.IsNullOrEmpty(format)
        )
        {
            BeginText();
            var indentEnsured = true;
            if (_owner.HandlerTryFormat(value, null, ref indentEnsured))
            {
                return;
            }
        }

        if (CSharpInterpolatedStringHandler.UsesStackBuffer(value))
        {
            FormatOnStack(value, alignment, format);
            return;
        }
#else
        if (CSharpInterpolatedStringHandler.TryToInt64(value, format, out var number))
        {
            AppendPrimitive<T>(number, alignment);
            return;
        }
#endif

        AppendFormatted(CSharpInterpolatedStringHandler.ToText(value, format), alignment);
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

        AppendFormatted(CSharpInterpolatedStringHandler.ToText(value, format), alignment);
    }
#else
    private unsafe void AppendPrimitive<T>(long number, int alignment)
    {
        if (typeof(T) == typeof(bool))
        {
            AppendFormatted(number != 0 ? bool.TrueString : bool.FalseString, alignment);
            return;
        }

        var isUnsigned = typeof(T) == typeof(ulong);
        var padding =
            alignment == 0 ? 0
            : typeof(T) == typeof(char) ? Math.Abs(alignment) - 1
            : Math.Abs(alignment) - CSharpCodeBuilder.HandlerIntegerLength(number, isUnsigned);
        if (alignment > 0)
        {
            AppendPadding(padding);
        }

        if (typeof(T) == typeof(char))
        {
            // A line break character starts a new line, like in a string.
            var letter = (char)number;
            AppendFormatted(new ReadOnlySpan<char>(&letter, 1));
        }
        else
        {
            BeginText();
            _owner.HandlerRawAppend(number, isUnsigned);
        }

        if (alignment < 0)
        {
            AppendPadding(padding);
        }
    }
#endif

    private void AppendPadding(int count)
    {
        if (count > 0)
        {
            BeginText();
            _owner.HandlerRawAppend(' ', count);
        }
    }

    // For text without line breaks: a pending '\r' is then text inside the line, so nothing after it is indented.
    private void BeginText()
    {
        _owner.HandlerEnsureIndented();
        if (_pendingCarriageReturn)
        {
            _pendingCarriageReturn = false;
            _owner.HandlerRawAppend('\r', 1);
        }
    }

    /// <summary>Appends a literal string part of the interpolated string.</summary>
    /// <param name="value">The literal string to append.</param>
    public void AppendLiteral(string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _pendingCarriageReturn = _owner.HandlerAppendLines(value!, _pendingCarriageReturn);
        }
    }

    /// <summary>Appends an integer from the interpolated string.</summary>
    /// <param name="value">The integer to append.</param>
    public void AppendFormatted(int value) => AppendFormatted((long)value);

    /// <summary>Appends a 64-bit integer from the interpolated string.</summary>
    /// <param name="value">The integer to append.</param>
    public void AppendFormatted(long value)
    {
        BeginText();
        _owner.HandlerRawAppend(value);
    }

    /// <summary>Appends a string with alignment from the interpolated string.</summary>
    /// <param name="value">The string to append.</param>
    /// <param name="alignment">Minimum width of the whole string; negative values left-align.</param>
    public void AppendFormatted(string? value, int alignment)
    {
        var padding = Math.Abs(alignment) - (value?.Length ?? 0);
        if (alignment > 0)
        {
            AppendPadding(padding);
        }

        AppendLiteral(value);
        if (alignment < 0)
        {
            AppendPadding(padding);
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

    /// <summary>Appends a nullable value from the interpolated string; <see langword="null"/> appends nothing.</summary>
    /// <typeparam name="T">The underlying type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    public void AppendFormatted<T>(T? value)
        where T : struct => AppendFormatted(value, 0, null);

    /// <summary>Appends a nullable value with a format string from the interpolated string; <see langword="null"/> appends nothing.</summary>
    /// <typeparam name="T">The underlying type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="format">The format string. Ignored if the value does not implement <see cref="IFormattable"/>.</param>
    public void AppendFormatted<T>(T? value, string? format)
        where T : struct => AppendFormatted(value, 0, format);

    /// <summary>Appends a nullable value with alignment from the interpolated string; <see langword="null"/> appends only the padding.</summary>
    /// <typeparam name="T">The underlying type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="alignment">Minimum width of the whole value; negative values left-align.</param>
    public void AppendFormatted<T>(T? value, int alignment)
        where T : struct => AppendFormatted(value, alignment, null);

    /// <summary>Appends a nullable value with alignment and format string from the interpolated string; <see langword="null"/> appends only the padding.</summary>
    /// <typeparam name="T">The underlying type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="alignment">Minimum width of the whole value; negative values left-align.</param>
    /// <param name="format">The format string. Ignored if the value does not implement <see cref="IFormattable"/>.</param>
    public void AppendFormatted<T>(T? value, int alignment, string? format)
        where T : struct
    {
        // Formatting the nullable value itself would box it.
        if (value.HasValue)
        {
            Format(value.GetValueOrDefault(), alignment, format);
        }
        else
        {
            AppendPadding(Math.Abs(alignment));
        }
    }

    /// <summary>Appends a <see cref="ReadOnlySpan{T}"/> value from the interpolated string.</summary>
    /// <param name="value">The span to append.</param>
    public void AppendFormatted(scoped ReadOnlySpan<char> value)
    {
        if (!value.IsEmpty)
        {
            _pendingCarriageReturn = _owner.HandlerAppendLines(value, _pendingCarriageReturn);
        }
    }

    /// <summary>Appends a <see cref="ReadOnlySpan{T}"/> value with alignment from the interpolated string.</summary>
    /// <param name="value">The span to append.</param>
    /// <param name="alignment">Minimum width; negative values left-align.</param>
    public void AppendFormatted(scoped ReadOnlySpan<char> value, int alignment)
    {
        var padding = Math.Abs(alignment) - value.Length;
        if (alignment > 0)
        {
            AppendPadding(padding);
        }

        AppendFormatted(value);
        if (alignment < 0)
        {
            AppendPadding(padding);
        }
    }
}
