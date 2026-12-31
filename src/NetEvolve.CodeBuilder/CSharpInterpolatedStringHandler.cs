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

    /// <summary>
    /// Initializes a new instance of the <see cref="CSharpInterpolatedStringHandler"/> struct for a conditional append.
    /// </summary>
    /// <param name="literalLength">The total length of all literal parts (hint for capacity).</param>
    /// <param name="formattedCount">The number of formatted holes in the interpolated string.</param>
    /// <param name="builder">The <see cref="CSharpCodeBuilder"/> to append to.</param>
    /// <param name="condition">The condition of the call.</param>
    /// <param name="shouldAppend">
    /// Receives <paramref name="condition"/>. If it is <see langword="false"/>, the compiler neither evaluates nor appends
    /// any part of the interpolated string.
    /// </param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpInterpolatedStringHandler(
        int literalLength,
        int formattedCount,
        CSharpCodeBuilder builder,
        bool condition,
        out bool shouldAppend
    )
    {
        _owner = builder;
        _indentEnsured = false;
        shouldAppend = condition;
        if (condition)
        {
            builder?.HandlerReserve(literalLength, formattedCount);
        }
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
        // The first check is constant per type; without it, .NET Framework would box every value type for the second one.
        if (default(T) is null && value is string text)
        {
            if (alignment == 0)
            {
                AppendLiteral(text);
            }
            else
            {
                AppendAligned(text, alignment);
            }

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

        if (UsesStackBuffer(value))
        {
            FormatOnStack(value, alignment, format);
            return;
        }
#else
        if (TryToInt64(value, format, out var number))
        {
            AppendPrimitive<T>(number, alignment);
            return;
        }
#endif

        FormatAsString(value, alignment, format);
    }

    // Evaluated once per value type; on .NET Framework, a type test of the value itself boxes it.
    private static class Formattable<T>
    {
        internal static readonly bool IsSupported = default(T) is IFormattable;
    }

#if NET6_0_OR_GREATER
    // Only these types may write directly into the buffer of the builder: their TryFormat never runs foreign code. Any
    // other type could use the same builder while it formats, and so return the array to the pool that it writes to.
    internal static class DirectFormat<T>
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

    private static class SpanFormattable<T>
    {
        internal static readonly bool IsSupported = default(T) is ISpanFormattable;
    }

    // Other values only have ToString(), which must not run a second time for a text that does not fit.
    internal static bool UsesStackBuffer<T>(T value) =>
        default(T) is null ? value is ISpanFormattable : SpanFormattable<T>.IsSupported;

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
#else
    // .NET Standard has no TryFormat. Integers, char and bool are written without a box and a temporary string. A cast
    // of the delegate only succeeds for its own type, so the value is never boxed.
    private static class Primitive<T>
    {
        internal static readonly Func<T, long>? ToInt64 = Create() as Func<T, long>;

        private static object? Create() =>
            typeof(T) == typeof(int) ? (Func<int, long>)(static value => value)
            : typeof(T) == typeof(long) ? (Func<long, long>)(static value => value)
            : typeof(T) == typeof(uint) ? (Func<uint, long>)(static value => value)
            : typeof(T) == typeof(ulong) ? (Func<ulong, long>)(static value => unchecked((long)value))
            : typeof(T) == typeof(short) ? (Func<short, long>)(static value => value)
            : typeof(T) == typeof(ushort) ? (Func<ushort, long>)(static value => value)
            : typeof(T) == typeof(byte) ? (Func<byte, long>)(static value => value)
            : typeof(T) == typeof(sbyte) ? (Func<sbyte, long>)(static value => value)
            : typeof(T) == typeof(char) ? (Func<char, long>)(static value => value)
            : typeof(T) == typeof(bool) ? (Func<bool, long>)(static value => value ? 1 : 0)
            : null;
    }

    // False for every other type and for an integer with a format; char and bool ignore the format.
    internal static bool TryToInt64<T>(T value, string? format, out long number)
    {
        var convert = Primitive<T>.ToInt64;
        if (
            convert is null
            || (!string.IsNullOrEmpty(format) && typeof(T) != typeof(char) && typeof(T) != typeof(bool))
        )
        {
            number = 0;
            return false;
        }

        number = convert(value);
        return true;
    }

    private unsafe void AppendPrimitive<T>(long number, int alignment)
    {
        if (typeof(T) == typeof(bool))
        {
            AppendAligned(number != 0 ? bool.TrueString : bool.FalseString, alignment);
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
            var letter = (char)number;
            AppendFormatted(new ReadOnlySpan<char>(&letter, 1));
        }
        else
        {
            EnsureIndented();
            _owner.HandlerRawAppend(number, isUnsigned);
        }

        if (alignment < 0)
        {
            AppendPadding(padding);
        }
    }
#endif

    private void AppendInteger<T>(T value, long number)
    {
        // An integer has at least one digit, so the indentation can be written first.
        EnsureIndented();
#if NET6_0_OR_GREATER
        // Faster than the digits below, but not possible if the buffer is full.
        if (_owner.HandlerTryFormat(value, null, ref _indentEnsured))
        {
            return;
        }
#endif

        _owner.HandlerRawAppend(number);
    }

    private void AppendAligned(string text, int alignment)
    {
        var padding = Math.Abs(alignment) - text.Length;
        if (alignment > 0)
        {
            AppendPadding(padding);
        }

        AppendLiteral(text);
        if (alignment < 0)
        {
            AppendPadding(padding);
        }
    }

    private void AppendPadding(int count)
    {
        if (count > 0)
        {
            EnsureIndented();
            _owner.HandlerRawAppend(' ', count);
        }
    }

    private void FormatAsString<T>(T value, int alignment, string? format) =>
        AppendAligned(ToText(value, format), alignment);

    // Casting the value itself avoids boxing on modern .NET; a pattern variable would box value types.
    internal static string ToText<T>(T value, string? format) =>
        (
            (default(T) is null ? value is IFormattable : Formattable<T>.IsSupported)
                ? ((IFormattable)value!).ToString(format, CultureInfo.InvariantCulture)
                : value?.ToString()
        ) ?? string.Empty;

    /// <summary>Appends a literal string part of the interpolated string.</summary>
    /// <param name="value">The literal string to append.</param>
    public void AppendLiteral(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        EnsureIndented();
        _owner.HandlerRawAppend(value!); // netstandard2.0 has no nullable annotation on IsNullOrEmpty
    }

    /// <summary>Appends a string from the interpolated string; <see langword="null"/> appends nothing.</summary>
    /// <param name="value">The string to append.</param>
    public void AppendFormatted(string? value) => AppendLiteral(value);

    /// <summary>Appends an integer from the interpolated string.</summary>
    /// <param name="value">The integer to append.</param>
    public void AppendFormatted(int value) => AppendInteger(value, value);

    /// <summary>Appends a 64-bit integer from the interpolated string.</summary>
    /// <param name="value">The integer to append.</param>
    public void AppendFormatted(long value) => AppendInteger(value, value);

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
    /// <param name="alignment">Minimum width; negative values left-align.</param>
    public void AppendFormatted<T>(T? value, int alignment)
        where T : struct => AppendFormatted(value, alignment, null);

    /// <summary>Appends a nullable value with alignment and format string from the interpolated string; <see langword="null"/> appends only the padding.</summary>
    /// <typeparam name="T">The underlying type of the value to format.</typeparam>
    /// <param name="value">The value to append.</param>
    /// <param name="alignment">Minimum width; negative values left-align.</param>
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
        if (value.IsEmpty)
        {
            return;
        }

        EnsureIndented();
        _owner.HandlerRawAppend(value);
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
