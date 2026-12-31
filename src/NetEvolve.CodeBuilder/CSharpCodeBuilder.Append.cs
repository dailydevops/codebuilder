namespace NetEvolve.CodeBuilder;

using System;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Appends a boolean value to the current builder.
    /// </summary>
    /// <param name="value">The boolean value to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>Appends either <see langword="true"/> or <see langword="false"/> based on the value.</remarks>
    public CSharpCodeBuilder Append(bool value)
    {
        EnsureIndented();
        _ = _builder.Append(value ? "true" : "false");
        return this;
    }

    /// <summary>
    /// Appends a character repeated a specified number of times to the current builder.
    /// </summary>
    /// <param name="value">The character to append.</param>
    /// <param name="repeatCount">The number of times to repeat the character.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="repeatCount"/> is less than zero.</exception>
    public CSharpCodeBuilder Append(char value, int repeatCount)
    {
#if NET8_0_OR_GREATER
        ArgumentOutOfRangeException.ThrowIfNegative(repeatCount);
#else
        if (repeatCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(repeatCount));
        }
#endif

        if (repeatCount == 0)
        {
            return this;
        }

        EnsureIndented();
        _ = _builder.Append(value, repeatCount);
        return this;
    }

    /// <summary>
    /// Appends a character to the current builder.
    /// </summary>
    /// <param name="value">The character to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// The following characters receive special treatment:
    /// <list type="bullet">
    /// <item><description><c>'\0'</c> — ignored; the method returns without appending.</description></item>
    /// <item><description><c>'\n'</c> or <c>'\r'</c> — treated as a line terminator; equivalent to calling <see cref="AppendLine()"/>.</description></item>
    /// <item><description><c>'{'</c> or <c>'['</c> — appended with the current indentation, then the indentation level is incremented and a line terminator is added.</description></item>
    /// <item><description><c>'}'</c> or <c>']'</c> — the indentation level is decremented first; if the current position is mid-line, a line terminator is inserted before the character. The character is then appended with the new indentation level, followed by a line terminator.</description></item>
    /// </list>
    /// All other characters are appended after applying the current indentation at the start of a new line.
    /// </remarks>
    public CSharpCodeBuilder Append(char value)
    {
        if (value is '\0')
        {
            return this; // No need to append null character
        }

        if (value is '\n' or '\r')
        {
            return AppendLine(); // Handle new line characters
        }

        if (value is '}' or ']')
        {
            DecrementIndent();
            if (!_isNewline)
            {
                _ = AppendLine(); // Ensure we start a new line before the closing brace
            }
        }

        EnsureIndented();
        _ = _builder.Append(value);

        if (value is '{' or '[')
        {
            IncrementIndent();
            return AppendLine();
        }
        else if (value is '}' or ']')
        {
            return AppendLine();
        }

        return this;
    }

    /// <summary>
    /// Appends an integer to the current builder.
    /// </summary>
    /// <param name="value">The integer to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// The decimal digits are written independent of the culture, with <c>'-'</c> as the negative sign.
    /// Arithmetic on characters has the type <see cref="int"/>: <c>Append('a' + 1)</c> appends <c>98</c>. Cast the
    /// result to <see cref="char"/> to append the character.
    /// </remarks>
    public CSharpCodeBuilder Append(int value) => Append((long)value);

    /// <summary>
    /// Appends a 64-bit integer to the current builder.
    /// </summary>
    /// <param name="value">The integer to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>The decimal digits are written independent of the culture, with <c>'-'</c> as the negative sign.</remarks>
    public CSharpCodeBuilder Append(long value)
    {
        Span<char> buffer = stackalloc char[20]; // Length of long.MinValue
        var position = buffer.Length;
        var remaining = unchecked((ulong)(value < 0 ? -value : value)); // Also correct for long.MinValue

        do
        {
            var quotient = remaining / 10;
            buffer[--position] = (char)('0' + (int)(remaining - (quotient * 10)));
            remaining = quotient;
        } while (remaining != 0);

        if (value < 0)
        {
            buffer[--position] = '-';
        }

        EnsureIndented();
        AppendChars(buffer.Slice(position));
        return this;
    }

    /// <summary>
    /// Appends a subset of an array of characters to the current builder.
    /// </summary>
    /// <param name="value">The character array to append.</param>
    /// <param name="startIndex">The starting position in the character array.</param>
    /// <param name="charCount">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="charCount"/> is outside the range of the
    /// non-null <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the array is null or <paramref name="charCount"/> is zero, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(char[]? value, int startIndex, int charCount)
    {
        if (value is null)
        {
            return this;
        }

        ThrowIfInvalidRange(value.Length, startIndex, charCount, nameof(charCount));
        if (charCount == 0)
        {
            return this;
        }

        EnsureIndented();
        _ = _builder.Append(value, startIndex, charCount);
        TrackLineBreak();
        return this;
    }

    /// <summary>
    /// Appends an array of characters to the current builder.
    /// </summary>
    /// <param name="value">The character array to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the array is null or empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(char[]? value)
    {
        if (value is null || value.Length == 0)
        {
            return this;
        }

        EnsureIndented();
        _ = _builder.Append(value);
        TrackLineBreak();
        return this;
    }

    /// <summary>
    /// Appends characters from a pointer to the current builder.
    /// </summary>
    /// <param name="value">A pointer to a character array.</param>
    /// <param name="length">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the pointer is null or length is zero or negative, the method returns without appending anything.</remarks>
#pragma warning disable S6640 // Unsafe code is intentional to support pointer-based, high-performance overloads
    public unsafe CSharpCodeBuilder Append(char* value, int length)
    {
        if (value == null || length <= 0)
        {
            return this;
        }

        EnsureIndented();
        _ = _builder.Append(value, length);
        TrackLineBreak();
        return this;
    }
#pragma warning restore S6640 // Unsafe code is intentional to support pointer-based, high-performance overloads

    /// <summary>
    /// Appends a read-only memory of characters to the current builder.
    /// </summary>
    /// <param name="value">The read-only memory containing the characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the memory is empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(ReadOnlyMemory<char> value)
    {
        if (value.IsEmpty)
        {
            return this;
        }

        EnsureIndented();
        AppendChars(value.Span);
        TrackLineBreak();
        return this;
    }

    /// <summary>
    /// Appends a subset of a read-only memory of characters to the current builder.
    /// </summary>
    /// <param name="value">The read-only memory containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the memory.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="count"/> is outside the range of the
    /// <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If <paramref name="count"/> is zero, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(ReadOnlyMemory<char> value, int startIndex, int count)
    {
        var slice = value.Slice(startIndex, count); // Validates the range, even for empty memory
        if (slice.IsEmpty)
        {
            return this;
        }

        EnsureIndented();
        AppendChars(slice.Span);
        TrackLineBreak();
        return this;
    }

    /// <summary>
    /// Appends a read-only span of characters to the current builder.
    /// </summary>
    /// <param name="value">The read-only span containing the characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the span is empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(ReadOnlySpan<char> value)
    {
        if (value.IsEmpty)
        {
            return this;
        }

        EnsureIndented();
        AppendChars(value);
        TrackLineBreak();
        return this;
    }

    /// <summary>
    /// Appends a subset of a read-only span of characters to the current builder.
    /// </summary>
    /// <param name="value">The read-only span containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the span.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="count"/> is outside the range of the
    /// <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the span is empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(ReadOnlySpan<char> value, int startIndex, int count)
    {
        var slice = value.Slice(startIndex, count);
        if (slice.IsEmpty)
        {
            return this;
        }

        EnsureIndented();
        AppendChars(slice);
        TrackLineBreak();
        return this;
    }

    /// <summary>
    /// Appends a subset of a string to the current builder.
    /// </summary>
    /// <param name="value">The string to append.</param>
    /// <param name="startIndex">The starting position in the string.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="count"/> is outside the range of the
    /// non-null <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the string is null or <paramref name="count"/> is zero, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(string? value, int startIndex, int count)
    {
        if (value is null)
        {
            return this;
        }

        ThrowIfInvalidRange(value.Length, startIndex, count, nameof(count));
        if (count == 0)
        {
            return this;
        }

        EnsureIndented();
        _ = _builder.Append(value, startIndex, count);
        TrackLineBreak();
        return this;
    }

    /// <summary>
    /// Appends a string to the current builder.
    /// </summary>
    /// <param name="value">The string to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// <see langword="null"/>, an empty string, or <c>"\0"</c> are ignored; the method returns without appending.
    /// The following single-character strings receive special treatment:
    /// <list type="bullet">
    /// <item><description><c>"\n"</c>, <c>"\r"</c>, or <c>"\r\n"</c> — treated as a line terminator; equivalent to calling <see cref="AppendLine()"/>.</description></item>
    /// <item><description><c>"{"</c> or <c>"["</c> — appended with the current indentation, then the indentation level is incremented and a line terminator is added.</description></item>
    /// <item><description><c>"}"</c> or <c>"]"</c> — the indentation level is decremented first; if the current position is mid-line, a line terminator is inserted before the character. The character is then appended with the new indentation level, followed by a line terminator. This behavior is consistent with <see cref="Append(char)"/>.</description></item>
    /// </list>
    /// All other strings are appended after applying the current indentation at the start of a new line.
    /// The text is appended unchanged; embedded lines are not indented. If it ends with a line break, the next append
    /// is indented. The other text, format and interpolation overloads behave the same way.
    /// </remarks>
    public CSharpCodeBuilder Append(string? value)
    {
        if (string.IsNullOrEmpty(value) || value is "\0")
        {
            return this;
        }

        if (value is "\n" or "\r" or "\r\n")
        {
            return AppendLine(); // Handle new line characters
        }

        if (value is "}" or "]")
        {
            DecrementIndent();
            if (!_isNewline)
            {
                _ = AppendLine(); // Ensure we start a new line before the closing brace
            }
        }

        EnsureIndented();
        _ = _builder.Append(value);
        TrackLineBreak();

        if (value is "{" or "[")
        {
            IncrementIndent();
            _ = AppendLine();
        }
        else if (value is "}" or "]")
        {
            _ = AppendLine(); // Newline after closing brace, consistent with char overload
        }

        return this;
    }

    // netstandard2.0 has no span overload on StringBuilder; the pointer overload avoids a temporary string.
#if NETSTANDARD2_0
#pragma warning disable S6640 // Unsafe code is intentional to avoid allocations
    private unsafe void AppendChars(ReadOnlySpan<char> value)
    {
        fixed (char* pointer = value)
        {
            _ = _builder.Append(pointer, value.Length);
        }
    }
#pragma warning restore S6640 // Unsafe code is intentional to avoid allocations
#else
    private void AppendChars(ReadOnlySpan<char> value) => _ = _builder.Append(value);
#endif

    // Validate before EnsureIndented, so a rejected call leaves the builder unmodified.
    private static void ThrowIfInvalidRange(int length, int startIndex, int count, string countName)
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
}
