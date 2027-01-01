namespace NetEvolve.CodeBuilder;

using System;
using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;

// Unsafe code is intentional: netstandard2.0 has no fast copy between a string and an array.
// Every copy is preceded by a check that the target range lies within the buffer. The check and the copy use the same
// local array and length, and the check compares signed values. A builder that is used by several threads at once, which
// is not supported, therefore cannot make these copies write outside an array.
#pragma warning disable S6640
public partial class CodeBuilderBase
{
    // A new builder and the first growth skip the small sizes, each of which would cost a rent, a copy and a return.
    private const int MinGrowCapacity = 256;

    // The longest possible string; doubling beyond it has no use.
    private const int MaxDoubledCapacity = 0x3FFFFFDF;

    // One released array of 256 characters per thread, instead of the pool: ToString() keeps the array, and renting
    // from a pool that does not get its arrays back searches the part of every processor.
    [ThreadStatic]
    private static char[]? _spare;

    // Rented with Rent, or empty. Only ReplaceBuffer gives an array back, and only after the field refers to another
    // one, so that an array is given back at most once and is not used afterwards.
    private char[] _buffer;
    private protected int _length;

    private protected void AppendChar(char value)
    {
        var buffer = _buffer;
        var length = _length;
        if ((uint)length < (uint)buffer.Length)
        {
            buffer[length] = value;
            _length = length + 1;
        }
        else
        {
            AppendRepeated(value, 1);
        }
    }

    private protected unsafe void AppendRepeated(char value, int count)
    {
        var buffer = _buffer;
        var length = _length;
        // A negative count, which only a shared builder can produce here, ends in Fill, which rejects it.
        if (count > buffer.Length - length)
        {
            GrowAndRepeat(value, count);
            return;
        }

        if (count is >= 2 and <= 16)
        {
            // Typical indentation: two characters at a time; the last pair may overlap the one before.
            var pair = value * 0x0001_0001U;
            // Pinning an element needs fewer checks than pinning the array; count is at least 2 here.
            fixed (char* start = &buffer[length])
            {
                var target = start;
                var last = target + count - 2;
                for (; target < last; target += 2)
                {
                    *(uint*)target = pair;
                }

                *(uint*)last = pair;
            }
        }
        else if (count == 1)
        {
            buffer[length] = value;
        }
        else
        {
            Fill(buffer, length, count, value);
        }

        _length = length + count;
    }

    /// <summary>
    /// Appends the space indentation, one block of four characters per level.
    /// </summary>
    /// <param name="count">The number of spaces; a multiple of four.</param>
    private protected unsafe void AppendSpaces(int count)
    {
        var buffer = _buffer;
        var length = _length;
        // A count that is not positive or does not fit is left to the general path, which grows or rejects it.
        if (count <= 0 || count > buffer.Length - length)
        {
            AppendRepeated(' ', count);
            return;
        }

        const uint pair = ' ' * 0x0001_0001U;
        fixed (char* start = &buffer[length])
        {
            var end = start + count;
            for (var target = start; target < end; target += 4)
            {
                *(uint*)target = pair;
                *(uint*)(target + 2) = pair;
            }
        }

        _length = length + count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void GrowAndRepeat(char value, int count)
    {
        Grow(count, "repeatCount"); // The name in Append(char, int), the only public method with a count that gets here
        var length = _length;
        Fill(_buffer, length, count, value);
        _length = length + count;
    }

    // Separate method: .NET Framework clears the memory of a span local on every call of the method that contains it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Fill(char[] buffer, int startIndex, int count, char value) =>
        buffer.AsSpan(startIndex, count).Fill(value);

    private protected void AppendNewLine()
    {
        var newLine = _newLine;
        if (_buffer.Length - _length < newLine.Length)
        {
            Grow(newLine.Length);
        }

        var buffer = _buffer;
        var length = _length;
        buffer[length++] = newLine[0];
        if (newLine.Length == 2)
        {
            buffer[length++] = newLine[1];
        }

        _length = length;
    }

    private protected unsafe void AppendChars(string value)
    {
        var count = value.Length;
        var buffer = _buffer;
        var length = _length;
        fixed (char* source = value)
        {
            if (count > buffer.Length - length)
            {
                GrowAndAppend(source, count);
                return;
            }

            // An element can only be pinned if there is something to copy: the buffer may be full.
            if (count != 0)
            {
                fixed (char* target = &buffer[length])
                {
                    Copy(source, target, count);
                }
            }
        }

        _length = length + count;
    }

    private protected unsafe void AppendChars(ReadOnlySpan<char> value)
    {
        fixed (char* source = value)
        {
            AppendChars(source, value.Length);
        }
    }

    /// <summary>
    /// Copies <paramref name="count"/> characters to the end of the buffer.
    /// </summary>
    /// <param name="source">The pinned or unmanaged source; at least <paramref name="count"/> characters long.</param>
    /// <param name="count">The number of characters; not negative.</param>
    private protected unsafe void AppendChars(char* source, int count)
    {
        var buffer = _buffer;
        var length = _length;
        if (count > buffer.Length - length)
        {
            GrowAndAppend(source, count);
            return;
        }

        if (count != 0)
        {
            fixed (char* target = &buffer[length])
            {
                Copy(source, target, count);
            }
        }

        _length = length + count;
    }

    private protected void AppendChars(System.Text.StringBuilder value)
    {
        var count = value.Length;
        if (count > _buffer.Length - _length)
        {
            Grow(count);
        }

        value.CopyTo(0, _buffer, _length, count);
        _length += count;
    }

    /// <summary>
    /// Moves the characters from <paramref name="index"/> on to the right and copies the text into the gap.
    /// </summary>
    /// <param name="index">The position of the text; not negative and not greater than the length.</param>
    /// <param name="value">The text to insert.</param>
    private protected void InsertChars(int index, string value)
    {
        var count = value.Length;
        var source = _buffer;
        var target = source;
        if (count > source.Length - _length)
        {
            target = Rent(GetCapacityFor(count));
            Array.Copy(source, target, index);
        }

        Array.Copy(source, index, target, index + count, _length - index); // Correct for overlapping ranges
        value.CopyTo(0, target, index, count);

        if (target != source)
        {
            ReplaceBuffer(target);
        }

        _length += count;
    }

    /// <summary>
    /// Makes room for an interpolated string, so that the buffer grows at most once for a typical one.
    /// </summary>
    /// <param name="literalLength">The total length of the literal parts.</param>
    /// <param name="formattedCount">The number of formatted parts.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] // The sum is a constant for the interpolated strings of the compiler.
    internal void HandlerReserve(int literalLength, int formattedCount)
    {
        // 11 characters per value, like the interpolation of the framework.
        var count = literalLength + (formattedCount * 11L);
        if (count > _buffer.Length - _length)
        {
            GrowForHint(count);
        }
    }

    // The lengths are only a hint: a sum that no string can have is ignored; the append that exceeds the limit throws.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void GrowForHint(long count)
    {
        if (count <= MaxDoubledCapacity - _length)
        {
            Grow((int)count);
        }
    }

    /// <summary>
    /// Makes room for a text whose lines are indented one by one, so that the buffer seldom grows more than once for it.
    /// </summary>
    /// <param name="length">The length of the text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private protected void ReserveLines(int length)
    {
        if (length > _buffer.Length - _length)
        {
            // An estimate, because counting the lines costs more than a rare second growth. A quarter per level is the
            // indentation of lines with 16 characters on average; at least a quarter, for longer line terminators.
            GrowForHint(length + (length / 4L * Math.Max(_indentLevel, 1)));
        }
    }

#if NET6_0_OR_GREATER
    /// <summary>
    /// Formats a value directly into the free part of the buffer.
    /// </summary>
    /// <typeparam name="T">A value type that implements <see cref="ISpanFormattable"/> and whose formatting does not run foreign code, which could replace the buffer.</typeparam>
    /// <param name="value">The value to format.</param>
    /// <param name="format">The format string.</param>
    /// <param name="indentEnsured">Whether the interpolated string has already written its indentation.</param>
    /// <returns>
    /// <see langword="false"/>, with the builder unchanged, if the value does not fit or indentation may be due.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)] // Unoptimized code would box the value for the cast.
    internal bool HandlerTryFormat<T>(T value, string? format, ref bool indentEnsured)
    {
        // An empty result must not trigger indentation, and the length is not known yet.
        if (_isNewline && !indentEnsured)
        {
            return false;
        }

        if (
            !((ISpanFormattable)value!).TryFormat(
                _buffer.AsSpan(_length),
                out var charsWritten,
                format,
                CultureInfo.InvariantCulture
            )
        )
        {
            return false;
        }

        if (charsWritten != 0)
        {
            _length += charsWritten;
            indentEnsured = true;
            TrackLineBreak();
        }

        return true;
    }
#endif

    /// <summary>
    /// Gives the memory of the cleared builder back. The builder rents new memory with the next append.
    /// </summary>
    private protected void ReleaseBuffer() => ReplaceBuffer([]);

    private protected void EnsureBufferCapacity(int capacity)
    {
        ThrowIfNegative(capacity, nameof(capacity));
        if (capacity > _buffer.Length)
        {
            // At least doubled: the pool of .NET Framework does not round up large sizes, so that repeated calls with
            // a slightly larger capacity would copy the whole text every time.
            var doubled = (int)Math.Min((uint)_buffer.Length * 2, MaxDoubledCapacity);
            ReplaceBuffer(RentCopy(Math.Max(capacity, doubled)));
        }
    }

    private static char[] RentInitial(int initialCapacity)
    {
        ThrowIfNegative(initialCapacity, nameof(initialCapacity));
        return Rent(initialCapacity == 0 ? MinGrowCapacity : initialCapacity);
    }

    private static char[] Rent(int capacity)
    {
        // The pool would answer these sizes with 256 characters as well.
        if (capacity is > MinGrowCapacity / 2 and <= MinGrowCapacity)
        {
            var spare = _spare ?? new char[MinGrowCapacity];
            _spare = null;
            return spare;
        }

        return ArrayPool<char>.Shared.Rent(capacity);
    }

#if NET8_0_OR_GREATER
    private protected static void ThrowIfNegative(int value, string paramName) =>
        ArgumentOutOfRangeException.ThrowIfNegative(value, paramName);
#else
    private protected static void ThrowIfNegative(int value, string paramName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(paramName);
        }
    }
#endif

    // Validate before EnsureIndented, so a rejected call leaves the builder unmodified.
    private protected static void ThrowIfInvalidRange(int length, int startIndex, int count, string countName)
    {
        if (startIndex < 0 || startIndex > length)
        {
            throw new ArgumentOutOfRangeException(nameof(startIndex));
        }

        if (count < 0 || count > length - startIndex)
        {
            throw new ArgumentOutOfRangeException(countName);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Grow(int count, string paramName = "count") =>
        ReplaceBuffer(RentCopy(GetCapacityFor(count, paramName)));

    /// <summary>
    /// Grows for text that is written behind the content, and keeps the part of it that is already in the buffer.
    /// </summary>
    /// <param name="position">The end of the text so far; it may lie beyond the buffer if indentation is due.</param>
    /// <param name="count">The number of characters to make room for.</param>
    /// <returns>The new buffer.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private char[] GrowBehindContent(int position, int count)
    {
        // A sum beyond the limit becomes negative, which is rejected.
        var buffer = Rent(GetCapacityFor(unchecked(position - _length + count)));
        Array.Copy(_buffer, buffer, Math.Min(position, _buffer.Length));
        ReplaceBuffer(buffer);
        return buffer;
    }

    // The previous buffer is returned after the copy, so the source may be a part of it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private unsafe void GrowAndAppend(char* source, int count)
    {
        var buffer = RentCopy(GetCapacityFor(count));
        var length = _length;
        // Only fails for a shared builder, whose length may have changed since the capacity was computed.
        ThrowIfInvalidRange(buffer.Length, length, count, nameof(count));
        fixed (char* target = buffer)
        {
            Copy(source, target + length, count);
        }

        ReplaceBuffer(buffer);
        _length = length + count;
    }

    private int GetCapacityFor(int count, string paramName = "count")
    {
        if (count < 0 || count > int.MaxValue - _length)
        {
            // Without indentation to write, the caller has already marked the line as started.
            _isNewline = _length == 0 || _buffer[_length - 1] is '\r' or '\n';
            throw new ArgumentOutOfRangeException(paramName, "The text exceeds the maximum length of the builder.");
        }

        var doubled = (int)Math.Min((uint)_buffer.Length * 2, MaxDoubledCapacity);
        // Room for a line break as well: text that fits exactly would otherwise make the end of the line grow again.
        var required = (int)Math.Min((uint)(_length + count) + (uint)_newLine.Length, int.MaxValue);
        return Math.Max(required, Math.Max(doubled, MinGrowCapacity));
    }

    private char[] RentCopy(int capacity)
    {
        var buffer = Rent(capacity);
        Array.Copy(_buffer, buffer, _length);
        return buffer;
    }

    private void ReplaceBuffer(char[] buffer)
    {
        var previous = _buffer;
        _buffer = buffer;
        // Not cleared: the built string holds the same text in the same process, and no renter may rely on the content
        // of a rented array.
        if (previous.Length == MinGrowCapacity)
        {
            _spare = previous;
        }
        else if (previous.Length != 0)
        {
            ArrayPool<char>.Shared.Return(previous);
        }
    }

    // Short text is copied with two overlapping blocks, which avoids the call to the block copy.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void Copy(char* source, char* target, int count)
    {
        if (count > 16)
        {
#if !NET // .NET copies this length with the block copy as fast; .NET Framework does not.
            if (count <= 32)
            {
                *(Block16*)target = *(Block16*)source;
                *(Block16*)(target + count - 16) = *(Block16*)(source + count - 16);
                return;
            }
#endif

            var bytes = (long)count * sizeof(char);
            Buffer.MemoryCopy(source, target, bytes, bytes);
        }
        else if (count > 8)
        {
            *(Block8*)target = *(Block8*)source;
            *(Block8*)(target + count - 8) = *(Block8*)(source + count - 8);
        }
        else if (count >= 4)
        {
            *(Block4*)target = *(Block4*)source;
            *(Block4*)(target + count - 4) = *(Block4*)(source + count - 4);
        }
        else if (count >= 2)
        {
            *(Block2*)target = *(Block2*)source;
            *(Block2*)(target + count - 2) = *(Block2*)(source + count - 2);
        }
        else if (count == 1)
        {
            *target = *source;
        }
    }

    // Fixed buffers have the alignment of a character, so these copies are valid at every position.
#if !NET
    private unsafe struct Block16
    {
        public fixed char _values[16];
    }
#endif

    private unsafe struct Block8
    {
        public fixed char _values[8];
    }

    private unsafe struct Block4
    {
        public fixed char _values[4];
    }

    private unsafe struct Block2
    {
        public fixed char _values[2];
    }
}
#pragma warning restore S6640
