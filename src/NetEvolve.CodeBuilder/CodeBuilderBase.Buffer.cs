namespace NetEvolve.CodeBuilder;

using System;
using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;
#if !NET8_0_OR_GREATER
using System.Numerics;
#endif

// Unsafe code is intentional: netstandard2.0 has no fast copy between a string and an array.
// Every copy is preceded by a check that the target range lies within the buffer.
#pragma warning disable S6640
public partial class CodeBuilderBase
{
    // A new builder and the first growth skip the small sizes, each of which would cost a rent, a copy and a return.
    private const int MinGrowCapacity = 256;

    // The longest possible string; doubling beyond it has no use.
    private const int MaxDoubledCapacity = 0x3FFFFFDF;

    // Rented from ArrayPool<char>.Shared, or empty. Only ReplaceBuffer gives an array back, and only after the field
    // refers to another one, so that an array is returned at most once and is not used afterwards.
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
        if ((uint)count > (uint)(_buffer.Length - _length))
        {
            Grow(count);
        }

        if (count is >= 2 and <= 16)
        {
            // Typical indentation: two characters at a time; the last pair may overlap the one before.
            var pair = value * 0x0001_0001U;
            fixed (char* buffer = _buffer)
            {
                var target = buffer + _length;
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
            _buffer[_length] = value;
        }
        else
        {
            Fill(_buffer, _length, count, value);
        }

        _length += count;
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
        if (count > _buffer.Length - _length)
        {
            Grow(count);
        }

        fixed (char* source = value)
        fixed (char* buffer = _buffer)
        {
            Copy(source, buffer + _length, count);
        }

        _length += count;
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
        if ((uint)count > (uint)(buffer.Length - length))
        {
            GrowAndAppend(source, count);
            return;
        }

        fixed (char* target = buffer)
        {
            Copy(source, target + length, count);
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
            target = ArrayPool<char>.Shared.Rent(GetCapacityFor(count));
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
    /// Makes room for a text whose lines are indented one by one, so that the buffer grows at most once for it.
    /// </summary>
    /// <param name="text">The text; not empty.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private protected void ReserveLines(string text)
    {
        // Nothing to do if one ordinary growth, which doubles the buffer, is enough even if every character were a line
        // with spaces and "\r\n". Reading the actual settings makes short text slower.
        if ((text.Length + 1L) * ((_indentLevel * 4L) + 2) > (_buffer.Length * 2L) - _length)
        {
            ReserveCountedLines(text);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ReserveCountedLines(string text)
    {
        // Empty lines are not indented, so there are at most as many indented lines as other characters.
        var lineBreaks = CountLineBreaks(text);
        var indentedLines = Math.Min(lineBreaks + 1L, text.Length - lineBreaks);
        ReserveIndentedLines(text.Length + (lineBreaks * (_newLine.Length - 1L)), indentedLines);
    }

    /// <summary>
    /// Makes room for text and the indentation of its lines.
    /// </summary>
    /// <param name="textLength">The length of the text without the indentation.</param>
    /// <param name="indentedLines">The number of lines to indent.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ReserveIndentedLines(long textLength, long indentedLines)
    {
        var count = textLength + (indentedLines * (UseTabs ? _indentLevel : _indentLevel * 4L));
        if (count > _buffer.Length - _length)
        {
            GrowForHint(count);
        }
    }

#if NET8_0_OR_GREATER
    private static int CountLineBreaks(string text) => text.AsSpan().Count('\n');
#else
    private static unsafe int CountLineBreaks(string text)
    {
        var count = 0;
        var index = 0;
        fixed (char* source = text)
        {
            var lineFeed = new Vector<ushort>('\n');
            while (text.Length - index >= Vector<ushort>.Count)
            {
                // Each element counts its own matches and must not overflow.
                var blocks = Math.Min((text.Length - index) / Vector<ushort>.Count, ushort.MaxValue);
                var matches = Vector<ushort>.Zero;
                for (; blocks > 0; blocks--)
                {
                    matches -= Vector.Equals(*(Vector<ushort>*)(source + index), lineFeed); // A match is -1
                    index += Vector<ushort>.Count;
                }

                for (var i = 0; i < Vector<ushort>.Count; i++)
                {
                    count += matches[i];
                }
            }

            for (; index < text.Length; index++)
            {
                if (source[index] == '\n')
                {
                    count++;
                }
            }
        }

        return count;
    }
#endif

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
    /// Returns the memory to the pool. The builder rents new memory with the next append.
    /// </summary>
    private protected void ReleaseBuffer()
    {
        _length = 0;
        ReplaceBuffer([]);
    }

    private protected void EnsureBufferCapacity(int capacity)
    {
        ThrowIfNegative(capacity, nameof(capacity));
        if (capacity > _buffer.Length)
        {
            ReplaceBuffer(RentCopy(capacity));
        }
    }

    private static char[] RentInitial(int initialCapacity)
    {
        ThrowIfNegative(initialCapacity, nameof(initialCapacity));
        return ArrayPool<char>.Shared.Rent(initialCapacity == 0 ? MinGrowCapacity : initialCapacity);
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
    private void Grow(int count) => ReplaceBuffer(RentCopy(GetCapacityFor(count)));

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
        var buffer = ArrayPool<char>.Shared.Rent(GetCapacityFor(unchecked(position - _length + count)));
        Array.Copy(_buffer, buffer, Math.Min(position, _buffer.Length));
        ReplaceBuffer(buffer);
        return buffer;
    }

    // The previous buffer is returned after the copy, so the source may be a part of it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private unsafe void GrowAndAppend(char* source, int count)
    {
        var buffer = RentCopy(GetCapacityFor(count));
        fixed (char* target = buffer)
        {
            Copy(source, target + _length, count);
        }

        ReplaceBuffer(buffer);
        _length += count;
    }

    private int GetCapacityFor(int count)
    {
        if (count < 0 || count > int.MaxValue - _length)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "The text exceeds the maximum length of the builder.");
        }

        var doubled = (int)Math.Min((uint)_buffer.Length * 2, MaxDoubledCapacity);
        // Room for a line break as well: text that fits exactly would otherwise make the end of the line grow again.
        var required = (int)Math.Min((uint)(_length + count) + (uint)_newLine.Length, int.MaxValue);
        return Math.Max(required, Math.Max(doubled, MinGrowCapacity));
    }

    private char[] RentCopy(int capacity)
    {
        var buffer = ArrayPool<char>.Shared.Rent(capacity);
        Array.Copy(_buffer, buffer, _length);
        return buffer;
    }

    private void ReplaceBuffer(char[] buffer)
    {
        var previous = _buffer;
        _buffer = buffer;
        if (previous.Length != 0)
        {
            // Not cleared: the built string holds the same text in the same process, and no renter may rely on the
            // content of a rented array.
            ArrayPool<char>.Shared.Return(previous);
        }
    }

    // Short text is copied with two overlapping blocks, which avoids the call to the block copy.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void Copy(char* source, char* target, int count)
    {
        if (count > 16)
        {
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
    private unsafe struct Block8
    {
        public fixed char Values[8];
    }

    private unsafe struct Block4
    {
        public fixed char Values[4];
    }

    private unsafe struct Block2
    {
        public fixed char Values[2];
    }
}
#pragma warning restore S6640
