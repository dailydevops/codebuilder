namespace NetEvolve.CodeBuilder;

using System;

public partial class CodeBuilderBase
{
    /// <summary>
    /// Returns the string that has been built by this <see cref="CSharpCodeBuilder"/>.
    /// </summary>
    /// <returns>The string representation of the current instance.</returns>
    /// <remarks>
    /// The content of the builder is not changed.
    /// </remarks>
    public sealed override string ToString() => new string(_buffer, 0, _length);

    /// <summary>
    /// Returns a part of the string that has been built by this <see cref="CSharpCodeBuilder"/>.
    /// </summary>
    /// <param name="startIndex">The position of the first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The specified part of the content.</returns>
    /// <remarks>
    /// <para>The content of the builder is not changed. Use this method to leave out a trailing line break without a copy
    /// of the whole content.</para>
    /// <para>To give the memory back afterwards, call <see cref="CSharpCodeBuilder.Clear"/> and then
    /// <see cref="CSharpCodeBuilder.ToStringAndClear"/>, which does not create a string when the builder is empty.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="startIndex"/> or <paramref name="length"/> is outside the range of the content.
    /// </exception>
    public string ToString(int startIndex, int length)
    {
        ThrowIfInvalidRange(_length, startIndex, length, nameof(length));

        return new string(_buffer, startIndex, length);
    }

    /// <summary>
    /// Copies the content to the beginning of <paramref name="destination"/> without creating a string.
    /// </summary>
    /// <param name="destination">The array that receives the content. It may be longer than <see cref="Length"/>.</param>
    /// <remarks>
    /// The content of the builder is not changed. Characters of <paramref name="destination"/> after the first
    /// <see cref="Length"/> ones are not changed either.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="destination"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="destination"/> is shorter than <see cref="Length"/>. Nothing is copied.
    /// </exception>
    public void CopyTo(char[] destination)
    {
        // A throw expression, because an if statement raises CA1510 on .NET 8 and later,
        // and ArgumentNullException.ThrowIfNull does not exist on netstandard.
        var length = (destination ?? throw new ArgumentNullException(nameof(destination))).Length;
        if (length < _length)
        {
            throw new ArgumentException("The array is too small for the content.", nameof(destination));
        }

        Array.Copy(_buffer, destination, _length);
    }
}
