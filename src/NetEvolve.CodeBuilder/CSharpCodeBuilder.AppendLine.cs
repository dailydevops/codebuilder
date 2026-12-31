namespace NetEvolve.CodeBuilder;

using System;
using System.Runtime.CompilerServices;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Appends a line terminator to the current builder.
    /// </summary>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// This method appends <see cref="CodeBuilderBase.NewLine"/> and sets the internal state
    /// to indicate that the next character will be at the beginning of a new line.
    /// </remarks>
    public CSharpCodeBuilder AppendLine()
    {
        AppendNewLine();
        _isNewline = true;
        return this;
    }

    /// <summary>
    /// Appends a string followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The string to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// If the string is null or empty, only the line terminator is appended.
    /// For <c>"{"</c>, <c>"}"</c>, <c>"["</c> and <c>"]"</c> no second line terminator is added, because
    /// <see cref="Append(string?)"/> already ends the line.
    /// </remarks>
    [MethodImpl(MethodImplOptions.NoInlining)] // The checks would otherwise be copied into every caller.
    public CSharpCodeBuilder AppendLine(string? value)
    {
        // Text of this length has no special meaning, and the line terminator decides about the next indentation.
        if (value is { Length: > 2 })
        {
            EnsureIndented(value.Length);
            AppendChars(value);
            return AppendLine();
        }

        return value is { Length: 1 } ? AppendLine(value[0]) : Append(value).AppendLine();
    }

    /// <summary>
    /// Appends a subset of a string followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The string to append.</param>
    /// <param name="startIndex">The starting position in the string.</param>
    /// <param name="charCount">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="charCount"/> is outside the range of the
    /// non-null <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the string is null or empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(string? value, int startIndex, int charCount) =>
        Append(value, startIndex, charCount).AppendLine();

    /// <summary>
    /// Appends a read-only memory of characters followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The read-only memory containing the characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the memory is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(ReadOnlyMemory<char> value) => Append(value).AppendLine();

    /// <summary>
    /// Appends a subset of a read-only memory of characters followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The read-only memory containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the memory.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="count"/> is outside the range of the
    /// <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the memory is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(ReadOnlyMemory<char> value, int startIndex, int count) =>
        Append(value, startIndex, count).AppendLine();

    /// <summary>
    /// Appends a read-only span of characters followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The read-only span containing the characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the span is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(ReadOnlySpan<char> value) => Append(value).AppendLine();

    /// <summary>
    /// Appends a subset of a read-only span of characters followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The read-only span containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the span.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="count"/> is outside the range of the
    /// <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the span is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(ReadOnlySpan<char> value, int startIndex, int count) =>
        Append(value, startIndex, count).AppendLine();

    /// <summary>
    /// Appends an array of characters followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The character array to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the array is null or empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(char[]? value) => Append(value).AppendLine();

    /// <summary>
    /// Appends a subset of an array of characters followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The character array to append.</param>
    /// <param name="startIndex">The starting position in the character array.</param>
    /// <param name="charCount">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="charCount"/> is outside the range of the
    /// non-null <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the array is null or empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(char[]? value, int startIndex, int charCount) =>
        Append(value, startIndex, charCount).AppendLine();

    /// <summary>
    /// Appends characters from a pointer followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">A pointer to a character array.</param>
    /// <param name="length">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the pointer is null or length is negative, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
#pragma warning disable S6640 // Unsafe code is intentional to support pointer-based, high-performance overloads
    public unsafe CSharpCodeBuilder AppendLine(char* value, int length) => Append(value, length).AppendLine();
#pragma warning restore S6640 // Unsafe code is intentional to support pointer-based, high-performance overloads

    /// <summary>
    /// Appends a character followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The character to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// For <c>'{'</c>, <c>'}'</c>, <c>'['</c> and <c>']'</c> no second line terminator is added, because
    /// <see cref="Append(char)"/> already ends the line.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(char value) =>
        value is '{' or '}' or '[' or ']' ? Append(value) : Append(value).AppendLine();

    /// <summary>
    /// Appends a character repeated a specified number of times followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The character to append.</param>
    /// <param name="repeatCount">The number of times to repeat the character.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="repeatCount"/> is less than zero.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(char value, int repeatCount) => Append(value, repeatCount).AppendLine();

    /// <summary>
    /// Appends a boolean value followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The boolean value to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>Appends either <see langword="true"/> or <see langword="false"/> based on the value, followed by a line terminator.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(bool value) => Append(value).AppendLine();

    /// <summary>
    /// Appends an integer followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The integer to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>The decimal digits are written independent of the culture; see <see cref="Append(int)"/>.</remarks>
    [OverloadResolutionPriority(-1)] // A value with conversions to string and int binds to string.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(int value) => Append(value).AppendLine();

    /// <summary>
    /// Appends a 64-bit integer followed by a line terminator to the current builder.
    /// </summary>
    /// <param name="value">The integer to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>The decimal digits are written independent of the culture; see <see cref="Append(long)"/>.</remarks>
    [OverloadResolutionPriority(-1)] // A value with conversions to string and int binds to string.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLine(long value) => Append(value).AppendLine();
}
