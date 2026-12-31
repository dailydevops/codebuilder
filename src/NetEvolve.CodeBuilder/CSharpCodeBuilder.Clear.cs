namespace NetEvolve.CodeBuilder;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Clears the content of the current builder and resets the indentation level to zero.
    /// </summary>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// This method removes all characters from the builder and keeps its capacity,
    /// resets the indentation level to zero, and resets the internal newline-tracking state,
    /// effectively providing a clean slate for building new content.
    /// <para>Call it only when all scopes are disposed. Inside an open scope, the opening brace is removed, but disposing
    /// the scope still writes the closing brace, so that the code is unbalanced.</para>
    /// </remarks>
    public CSharpCodeBuilder Clear()
    {
        _length = 0;
        _indentLevel = 0;
        _isNewline = true;

        return this;
    }

    /// <summary>
    /// Returns the string that has been built, clears the builder and gives its memory back for reuse.
    /// </summary>
    /// <returns>The string that has been built.</returns>
    /// <remarks>
    /// <para>Use this method instead of <see cref="CodeBuilderBase.ToString()"/> when the text is complete, so that the next
    /// builder can reuse the memory. The builder is reset like with <see cref="Clear"/>, except that
    /// <see cref="CodeBuilderBase.Capacity"/> is zero afterwards. It can still be used and gets new memory when needed.</para>
    /// <para>An array of 256 characters, the default size, is kept for the next builder on the same thread, others go to the shared
    /// pool. It is not overwritten. Without this call, it is left to the garbage collector.</para>
    /// <para>On .NET Framework, the shared pool keeps arrays of up to 1,048,576 characters. A builder that needs a larger
    /// one allocates it every time.</para>
    /// <para>Call it only when all scopes are disposed. Inside an open scope, the returned code has no closing brace, and
    /// disposing the scope writes one into the cleared builder.</para>
    /// </remarks>
    public string ToStringAndClear()
    {
        var result = ToString();
        _ = Clear();
        ReleaseBuffer();

        return result;
    }

    /// <summary>
    /// Appends a single indentation unit to the current builder without affecting the indentation level.
    /// </summary>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// This method adds one indentation unit directly to the builder based on the <see cref="CodeBuilderBase.UseTabs"/> setting.
    /// If <see cref="CodeBuilderBase.UseTabs"/> is <see langword="true"/>, a tab character is appended.
    /// If <see cref="CodeBuilderBase.UseTabs"/> is <see langword="false"/>, four space characters are appended.
    /// Unlike automatic indentation that occurs at the start of new lines, this method provides manual control
    /// over indentation placement and does not modify the current indentation level.
    /// </remarks>
    public CSharpCodeBuilder Indent()
    {
        AppendRepeated(UseTabs ? '\t' : ' ', UseTabs ? 1 : 4);

        return this;
    }

    /// <inheritdoc cref="Indent()"/>
#pragma warning disable S1133 // Deprecated code should be removed
    [Obsolete("Use Indent() instead. This method will be removed in a future version.")]
#pragma warning restore S1133 // Deprecated code should be removed
    public CSharpCodeBuilder Intend() => Indent();
}
