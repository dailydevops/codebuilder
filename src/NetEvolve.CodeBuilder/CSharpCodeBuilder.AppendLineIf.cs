namespace NetEvolve.CodeBuilder;

using System;
using System.Runtime.CompilerServices;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Appends a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the line terminator.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition) => condition ? AppendLine() : this;

    /// <summary>
    /// Appends a string followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The string to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the condition is <see langword="true"/> and the string is null or empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, string? value) => condition ? AppendLine(value) : this;

    /// <summary>
    /// Appends a subset of a string followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The string to append.</param>
    /// <param name="startIndex">The starting position in the string.</param>
    /// <param name="charCount">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="condition"/> is <see langword="true"/> and <paramref name="startIndex"/> or <paramref name="charCount"/> is outside the range of the
    /// non-null <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>
    /// If the condition is <see langword="true"/> and the string is null or empty, only the line terminator is appended.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, string? value, int startIndex, int charCount) =>
        condition ? AppendLine(value, startIndex, charCount) : this;

    /// <summary>
    /// Appends a read-only memory of characters followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The read-only memory containing the characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the condition is <see langword="true"/> and the memory is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, ReadOnlyMemory<char> value) =>
        condition ? AppendLine(value) : this;

    /// <summary>
    /// Appends a subset of a read-only memory of characters followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The read-only memory containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the memory.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="condition"/> is <see langword="true"/> and <paramref name="startIndex"/> or <paramref name="count"/> is outside the range of the
    /// <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the condition is <see langword="true"/> and the memory is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, ReadOnlyMemory<char> value, int startIndex, int count) =>
        condition ? AppendLine(value, startIndex, count) : this;

    /// <summary>
    /// Appends a read-only span of characters followed by a line terminator to the current builder if the specified condition is <see langword="true"/>.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The read-only span containing the characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the span is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, ReadOnlySpan<char> value) =>
        condition ? AppendLine(value) : this;

    /// <summary>
    /// Appends a subset of a read-only span of characters followed by a line terminator to the current builder if the specified condition is <see langword="true"/>.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The read-only span containing the characters to append.</param>
    /// <param name="startIndex">The starting position in the span.</param>
    /// <param name="count">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="condition"/> is <see langword="true"/> and <paramref name="startIndex"/> or <paramref name="count"/> is outside the range of the
    /// <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the span is empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, ReadOnlySpan<char> value, int startIndex, int count) =>
        condition ? AppendLine(value, startIndex, count) : this;

    /// <summary>
    /// Appends an array of characters followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The character array to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the condition is <see langword="true"/> and the array is null or empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, char[]? value) => condition ? AppendLine(value) : this;

    /// <summary>
    /// Appends a subset of an array of characters followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The character array to append.</param>
    /// <param name="startIndex">The starting position in the character array.</param>
    /// <param name="charCount">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="condition"/> is <see langword="true"/> and <paramref name="startIndex"/> or <paramref name="charCount"/> is outside the range of the
    /// non-null <paramref name="value"/>, even if it is empty.
    /// </exception>
    /// <remarks>If the condition is <see langword="true"/> and the array is null or empty, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, char[]? value, int startIndex, int charCount) =>
        condition ? AppendLine(value, startIndex, charCount) : this;

    /// <summary>
    /// Appends characters from a pointer followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">A pointer to a character array.</param>
    /// <param name="length">The number of characters to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the condition is <see langword="true"/> and the pointer is null or the length is zero or negative, only the line terminator is appended.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
#pragma warning disable S6640 // Unsafe code is intentional to support pointer-based, high-performance overloads
    public unsafe CSharpCodeBuilder AppendLineIf(bool condition, char* value, int length) =>
        condition ? AppendLine(value, length) : this;
#pragma warning restore S6640 // Unsafe code is intentional to support pointer-based, high-performance overloads

    /// <summary>
    /// Appends a character followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The character to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, char value) => condition ? AppendLine(value) : this;

    /// <summary>
    /// Appends a character repeated a specified number of times followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The character to append.</param>
    /// <param name="repeatCount">The number of times to repeat the character.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="repeatCount"/> is less than zero.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, char value, int repeatCount) =>
        condition ? AppendLine(value, repeatCount) : this;

    /// <summary>
    /// Appends a boolean value followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The boolean value to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>Appends either <see langword="true"/> or <see langword="false"/> based on the value if the condition is <see langword="true"/>.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, bool value) => condition ? AppendLine(value) : this;

    /// <summary>
    /// Appends an integer followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The integer to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>The decimal digits are written independent of the culture; see <see cref="Append(int)"/>.</remarks>
    [OverloadResolutionPriority(-1)] // A value with conversions to string and int binds to string.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, int value) => condition ? AppendLine(value) : this;

    /// <summary>
    /// Appends a 64-bit integer followed by a line terminator to the current builder if the specified condition is true.
    /// </summary>
    /// <param name="condition">The condition that determines whether to append the value.</param>
    /// <param name="value">The integer to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>The decimal digits are written independent of the culture; see <see cref="Append(long)"/>.</remarks>
    [OverloadResolutionPriority(-1)] // A value with conversions to string and int binds to string.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendLineIf(bool condition, long value) => condition ? AppendLine(value) : this;
}
