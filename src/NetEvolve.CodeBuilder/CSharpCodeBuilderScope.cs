namespace NetEvolve.CodeBuilder;

/// <summary>
/// Represents an open, brace-delimited scope of a <see cref="CSharpCodeBuilder"/>.
/// </summary>
/// <remarks>
/// Instances are created by <see cref="CSharpCodeBuilder.EnterScope"/> and
/// <see cref="CSharpCodeBuilder.EnterScopeLine(string?)"/> and are meant to be consumed by a <see langword="using"/> statement.
/// The type is a <see langword="ref"/> struct: it lives on the stack only and cannot be boxed.
/// Dispose nested scopes from the innermost to the outermost.
/// Do not dispose a copy: it does not know whether the original has been disposed, so disposing both appends
/// two closing braces.
/// </remarks>
public ref struct CSharpCodeBuilderScope
{
    private CSharpCodeBuilder? _builder;

    internal CSharpCodeBuilderScope(CSharpCodeBuilder builder)
    {
        _builder = builder;
        _ = builder.Append('{');
    }

    /// <summary>
    /// Decrements the indentation level and appends a closing brace followed by a line break.
    /// </summary>
    /// <remarks>
    /// Subsequent calls on the same variable, and calls on a <see langword="default"/> instance, have no effect.
    /// </remarks>
    public void Dispose()
    {
        var builder = _builder;
        if (builder is null)
        {
            return;
        }

        _builder = null;
        _ = builder.Append('}');
    }
}
