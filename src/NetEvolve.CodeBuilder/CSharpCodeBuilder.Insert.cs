namespace NetEvolve.CodeBuilder;

using System;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Inserts a string at the specified position of the current builder.
    /// </summary>
    /// <param name="index">The position in the content; zero inserts in front, <see cref="CodeBuilderBase.Length"/> at the end.</param>
    /// <param name="value">The string to insert.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// <para>The text is inserted unchanged: no indentation is added, and braces, line breaks and <c>'\0'</c> are not handled
    /// like in <see cref="Append(string)"/>. The indentation level does not change. If the string is null or empty, nothing
    /// is inserted.</para>
    /// <para>Text in front of existing content does not affect the next append. Text at the end, also in an empty builder,
    /// does: the next append is indented only if the text ends with a line break.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="index"/> is less than zero or greater than <see cref="CodeBuilderBase.Length"/>, even if
    /// <paramref name="value"/> is null or empty, or when the content would exceed the maximum length. The builder is not
    /// changed.
    /// </exception>
    public CSharpCodeBuilder Insert(int index, string? value)
    {
        if (index < 0 || index > _length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        if (string.IsNullOrEmpty(value))
        {
            return this;
        }

        var isAtEnd = index == _length;
        InsertChars(index, value!); // netstandard2.0 has no nullable annotation on IsNullOrEmpty
        if (isAtEnd)
        {
            TrackLineBreak();
        }

        return this;
    }
}
