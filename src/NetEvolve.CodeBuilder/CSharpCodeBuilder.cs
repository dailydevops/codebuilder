namespace NetEvolve.CodeBuilder;

/// <summary>
/// Provides functionality for building C# code strings with proper indentation.
/// </summary>
public partial class CSharpCodeBuilder : CodeBuilderBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CSharpCodeBuilder"/> class.
    /// </summary>
    public CSharpCodeBuilder()
        : base() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="CSharpCodeBuilder"/> class with the specified initial capacity.
    /// </summary>
    /// <param name="initialCapacity">The minimum initial capacity of the internal buffer.</param>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when <paramref name="initialCapacity"/> is less than zero.</exception>
    public CSharpCodeBuilder(int initialCapacity)
        : base(initialCapacity) { }
}
