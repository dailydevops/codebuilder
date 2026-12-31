namespace NetEvolve.CodeBuilder;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Ensures that the capacity of the internal buffer is at least the specified value.
    /// </summary>
    /// <param name="capacity">The minimum capacity to ensure.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// If the current capacity is less than the value specified, the capacity is increased to at least the specified value;
    /// an existing buffer is at least doubled, so that repeated calls with slightly larger values stay fast.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="capacity"/> is less than zero.</exception>
    public CSharpCodeBuilder EnsureCapacity(int capacity)
    {
        EnsureBufferCapacity(capacity);

        return this;
    }
}
