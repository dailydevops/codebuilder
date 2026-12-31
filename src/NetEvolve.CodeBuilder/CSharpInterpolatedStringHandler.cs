namespace NetEvolve.CodeBuilder;

using System;
using System.Globalization;
using System.Runtime.CompilerServices;

/// <summary>
/// Custom interpolated string handler for <see cref="CSharpCodeBuilder"/>.
/// </summary>
/// <remarks>
/// This handler is instantiated by the compiler when an interpolated string is passed to
/// <see cref="CSharpCodeBuilder.AppendInterpolated"/> or <see cref="CSharpCodeBuilder.AppendLineInterpolated"/>.
/// It appends each literal and formatted part directly to the builder, applying indentation before
/// the first non-empty part on a new line.
/// </remarks>
[InterpolatedStringHandler]
public ref struct CSharpInterpolatedStringHandler
{
    private readonly CSharpCodeBuilder _owner;
    private bool _indentEnsured;

    /// <summary>
    /// Initializes a new instance of the <see cref="CSharpInterpolatedStringHandler"/> struct.
    /// </summary>
    /// <param name="literalLength">The total length of all literal parts (hint for capacity).</param>
    /// <param name="formattedCount">The number of formatted holes in the interpolated string.</param>
    /// <param name="builder">The <see cref="CSharpCodeBuilder"/> to append to.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpInterpolatedStringHandler(int literalLength, int formattedCount, CSharpCodeBuilder builder)
    {
        _owner = builder;
        _indentEnsured = false;
        builder?.HandlerReserve(literalLength, formattedCount);
    }

    private void EnsureIndented()
    {
        if (!_indentEnsured)
        {
            _owner.HandlerEnsureIndented();
            _indentEnsured = true;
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
        if (
            alignment == 0
            && typeof(T).IsValueType
            && DirectFormat<T>.IsSupported
            && _owner.HandlerTryFormat(value, format, ref _indentEnsured)
        )
        {
            return;
        }

        FormatOnStack(value, alignment, format);
#else
        FormatAsString(value, alignment, format);
#endif
    }

#if NET6_0_OR_GREATER
    // Only these types may write directly into the buffer of the builder: their TryFormat never runs foreign code. Any
    // other type could use the same builder while it formats, and so return the array to the pool that it writes to.
    private static class DirectFormat<T>
    {
        // Evaluated once per type; the JIT compiler treats the value as a constant in optimized code.
        internal static readonly bool IsSupported =
            default(T) is ISpanFormattable
            && (
                typeof(T).IsPrimitive
                || typeof(T) == typeof(decimal)
                || typeof(T) == typeof(Guid)
                || typeof(T) == typeof(DateTime)
                || typeof(T) == typeof(DateTimeOffset)
                || typeof(T) == typeof(TimeSpan)
            );
    }

    // Separate method, so that the string path above does not pay for the stack buffer.
    [SkipLocalsInit] // Only the written part of the buffer is read.
    private void FormatOnStack<T>(T value, int alignment, string? format)
    {
        // Format on the stack first: empty results must not trigger indentation.
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, value, alignment, format, out var charsWritten))
        {
            AppendFormatted((ReadOnlySpan<char>)buffer.Slice(0, charsWritten));
            return;
        }

        // The value does not fit into the stack buffer.
        FormatAsString(value, alignment, format);
    }

    internal static bool TryFormat<T>(Span<char> buffer, T value, int alignment, string? format, out int charsWritten)
    {
        var handler = new MemoryExtensions.TryWriteInterpolatedStringHandler(
            0,
            1,
            buffer,
            CultureInfo.InvariantCulture,
            out _
        );
        charsWritten = 0;
        return handler.AppendFormatted(value, alignment, format)
            && buffer.TryWrite(CultureInfo.InvariantCulture, ref handler, out charsWritten);
    }
#endif

    private void FormatAsString<T>(T value, int alignment, string? format) =>
        AppendLiteral(ToText(value, alignment, format));

    internal static string ToText<T>(T value, int alignment, string? format)
    {
        // Casting the value itself avoids boxing on modern .NET; a pattern variable would box value types.
        var str = (
            value is IFormattable
                ? ((IFormattable)value).ToString(format, CultureInfo.InvariantCulture)
                : value?.ToString()
        ) ?? string.Empty;
        return alignment >= 0 ? str.PadLeft(alignment) : str.PadRight(-alignment);
    }

    /// <summary>Appends a literal string part of the interpolated string.</summary>
    /// <param name="value">The literal string to append.</param>
    public void AppendLiteral(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        EnsureIndented();
        _owner.HandlerRawAppend(value);
    }

    /// <summary>Appends a formatted value from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    public void AppendFormatted<T>(T value) => Format(value, 0, null);

    /// <summary>Appends a formatted value with a format string from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="format">The format string. Ignored if the value does not implement <see cref="System.IFormattable"/>.</param>
    public void AppendFormatted<T>(T value, string? format) => Format(value, 0, format);

    /// <summary>Appends a formatted value with alignment from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="alignment">Minimum width; negative values left-align.</param>
    public void AppendFormatted<T>(T value, int alignment) => Format(value, alignment, null);

    /// <summary>Appends a formatted value with alignment and format string from the interpolated string.</summary>
    /// <typeparam name="T">The type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="alignment">Minimum width; negative values left-align.</param>
    /// <param name="format">The format string. Ignored if the value does not implement <see cref="System.IFormattable"/>.</param>
    public void AppendFormatted<T>(T value, int alignment, string? format) => Format(value, alignment, format);

    /// <summary>Appends a <see cref="ReadOnlySpan{T}"/> value from the interpolated string.</summary>
    /// <param name="value">The span to append.</param>
    public void AppendFormatted(scoped ReadOnlySpan<char> value)
    {
        if (value.IsEmpty)
        {
            return;
        }

        EnsureIndented();
        _owner.HandlerRawAppend(value);
    }
}
