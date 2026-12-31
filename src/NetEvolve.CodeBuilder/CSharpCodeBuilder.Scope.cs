namespace NetEvolve.CodeBuilder;

using System;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Creates a scope that emits an opening brace and a closing brace and indents the content between them.
    /// </summary>
    /// <returns>An <see cref="IDisposable"/> that appends the closing brace when disposed.</returns>
    /// <remarks>
    /// The returned object is designed for use with the 'using' statement. When the scope is created,
    /// an opening brace followed by a line break is appended and indentation is incremented by one level.
    /// When the scope is disposed (at the end of the using block), indentation is decremented and a closing
    /// brace followed by a line break is appended.
    /// </remarks>
    /// <example>
    /// <code>
    /// using (builder.Scope())
    /// {
    ///     builder.AppendLine("return true;");
    /// }
    /// </code>
    /// </example>
    public IDisposable Scope() => new ScopeHandler(this);

    /// <summary>
    /// Appends a line of text and creates a scope that emits an opening brace and a closing brace and indents the content between them.
    /// </summary>
    /// <param name="value">The string value to append before creating the scope. Can be <see langword="null"/>.</param>
    /// <returns>An <see cref="IDisposable"/> that appends the closing brace when disposed.</returns>
    /// <remarks>
    /// This method combines <see cref="AppendLine(string?)"/> with <see cref="Scope()"/> functionality.
    /// The returned scope handler implements <see cref="IDisposable"/> and is designed for use with the using statement.
    /// When the scope is created, an opening brace followed by a line break is appended and indentation is
    /// incremented by one level. When the scope is disposed, indentation is decremented and a closing brace
    /// followed by a line break is appended.
    /// </remarks>
    /// <example>
    /// <code>
    /// var builder = new CSharpCodeBuilder();
    /// using (builder.ScopeLine("public class MyClass"))
    /// {
    ///     builder.AppendLine("public string Name { get; set; }");
    /// }
    /// </code>
    /// </example>
    public IDisposable ScopeLine(string? value)
    {
        _ = AppendLine(value);
        return new ScopeHandler(this);
    }

    /// <summary>
    /// Creates a scope like <see cref="Scope()"/>, but without a heap allocation.
    /// </summary>
    /// <returns>A <see cref="CSharpCodeBuilderScope"/> that appends the closing brace when disposed.</returns>
    /// <remarks>
    /// The output is identical to <see cref="Scope()"/>. The returned value is a <see langword="ref"/> struct and
    /// requires C# 8 or later in a <see langword="using"/> statement. Use <see cref="Scope()"/> if the scope has to be stored
    /// on the heap or has to live across an <see langword="await"/> or <see langword="yield"/>.
    /// </remarks>
    /// <example>
    /// <code>
    /// using (builder.EnterScope())
    /// {
    ///     builder.AppendLine("return true;");
    /// }
    /// </code>
    /// </example>
    public CSharpCodeBuilderScope EnterScope() => new CSharpCodeBuilderScope(this);

    /// <summary>
    /// Appends a line of text and creates a scope like <see cref="ScopeLine(string?)"/>, but without a heap allocation for the scope.
    /// </summary>
    /// <param name="value">The string value to append before creating the scope. Can be <see langword="null"/>.</param>
    /// <returns>A <see cref="CSharpCodeBuilderScope"/> that appends the closing brace when disposed.</returns>
    /// <remarks>
    /// The output is identical to <see cref="ScopeLine(string?)"/>.
    /// The restrictions described for <see cref="EnterScope"/> apply.
    /// </remarks>
    /// <example>
    /// <code>
    /// using (builder.EnterScopeLine("public class MyClass"))
    /// {
    ///     builder.AppendLine("public string Name { get; set; }");
    /// }
    /// </code>
    /// </example>
    public CSharpCodeBuilderScope EnterScopeLine(string? value)
    {
        _ = AppendLine(value);
        return new CSharpCodeBuilderScope(this);
    }

    /// <summary>
    /// A disposable class that manages a brace-delimited, indented scope for a <see cref="CSharpCodeBuilder"/>.
    /// </summary>
    /// <remarks>
    /// This class appends an opening brace and increments the indentation level when created, and decrements
    /// the indentation level and appends a closing brace when disposed.
    /// It is designed to work with the 'using' statement.
    /// </remarks>
    private sealed class ScopeHandler : IDisposable
    {
        private readonly CSharpCodeBuilder _builder;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="ScopeHandler"/> class, appends an opening brace and increments the indentation level.
        /// </summary>
        /// <param name="builder">The <see cref="CSharpCodeBuilder"/> instance to manage the scope for.</param>
        internal ScopeHandler(CSharpCodeBuilder builder)
        {
            _builder = builder;
            _ = _builder.Append('{');
        }

        /// <summary>
        /// Decrements the indentation level and appends a closing brace.
        /// </summary>
        /// <remarks>
        /// This method is called automatically when the 'using' statement block ends.
        /// Subsequent calls have no effect.
        /// </remarks>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _ = _builder.Append('}');
        }
    }
}
