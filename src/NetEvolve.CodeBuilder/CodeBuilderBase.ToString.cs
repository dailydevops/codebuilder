namespace NetEvolve.CodeBuilder;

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
}
