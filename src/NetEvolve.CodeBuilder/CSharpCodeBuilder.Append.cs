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
    /// <item><description><c>'}'</c> or <c>']'</c> — the indentation level is decremented first, then the character is appended with the new indentation level, followed by a line terminator.</description></item>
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
        }

        EnsureIndented();
        var start = _builder.Length;
        _ = _builder.Append(value);
        IndentAppendedLines(start);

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
    /// Appends a subset of an array of characters to the current builder.
    /// </summary>
    /// <param name="value">The character array to append.</param>
    /// <param name="startIndex">The starting position in the character array.</param>
    /// <param name="charCount">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the array is null or empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(char[]? value, int startIndex, int charCount)
    {
        if (value is null || value.Length == 0)
        {
            return this;
        }

        EnsureIndented();
        var start = _builder.Length;
        _ = _builder.Append(value, startIndex, charCount);
        IndentAppendedLines(start);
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
        var start = _builder.Length;
        _ = _builder.Append(value);
        IndentAppendedLines(start);
        return this;
    }

    /// <summary>
    /// Appends characters from a pointer to the current builder.
    /// </summary>
    /// <param name="value">A pointer to a character array.</param>
    /// <param name="length">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the pointer is null or length is negative, the method returns without appending anything.</remarks>
#pragma warning disable S6640 // Unsafe code is intentional to support pointer-based, high-performance overloads
    public unsafe CSharpCodeBuilder Append(char* value, int length)
    {
        if (value == null || length < 0)
        {
            return this;
        }

        EnsureIndented();
        var start = _builder.Length;
        _ = _builder.Append(value, length);
        IndentAppendedLines(start);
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
        var start = _builder.Length;
        _ = _builder.Append(value);
        IndentAppendedLines(start);
        return this;
    }

    /// <summary>
    /// Appends a subset of a read-only memory of characters to the current builder.
    /// </summary>
    /// <param name="value">The read-only memory containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the memory.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the memory is empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(ReadOnlyMemory<char> value, int startIndex, int count)
    {
        if (value.IsEmpty)
        {
            return this;
        }

        EnsureIndented();
        var start = _builder.Length;
        _ = _builder.Append(value.Slice(startIndex, count));
        IndentAppendedLines(start);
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
        var start = _builder.Length;
#if NETSTANDARD2_0
        _ = _builder.Append(value.ToString());
#else
        _ = _builder.Append(value);
#endif
        IndentAppendedLines(start);
        return this;
    }

    /// <summary>
    /// Appends a subset of a read-only span of characters to the current builder.
    /// </summary>
    /// <param name="value">The read-only span containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the span.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the span is empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(ReadOnlySpan<char> value, int startIndex, int count)
    {
        var slice = value.Slice(startIndex, count);
        if (slice.IsEmpty)
        {
            return this;
        }

        EnsureIndented();
        var start = _builder.Length;
#if NETSTANDARD2_0
        _ = _builder.Append(slice.ToString());
#else
        _ = _builder.Append(slice);
#endif
        IndentAppendedLines(start);
        return this;
    }

    /// <summary>
    /// Appends a subset of a string to the current builder.
    /// </summary>
    /// <param name="value">The string to append.</param>
    /// <param name="startIndex">The starting position in the string.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the string is null or empty, the method returns without appending anything.</remarks>
    public CSharpCodeBuilder Append(string? value, int startIndex, int count)
    {
        if (string.IsNullOrEmpty(value))
        {
            return this;
        }

        EnsureIndented();
        var start = _builder.Length;
        _ = _builder.Append(value, startIndex, count);
        IndentAppendedLines(start);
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
    /// Line breaks inside the text are tracked: every following non-empty line is indented with the current indentation
    /// level, and a trailing line break causes the next append to be indented. The other text, format and interpolation
    /// overloads behave the same way. This also applies to line breaks inside string literals contained in the text.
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
        var start = _builder.Length;
        _ = _builder.Append(value);
        IndentAppendedLines(start);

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
}
