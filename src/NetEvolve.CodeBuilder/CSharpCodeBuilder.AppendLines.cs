namespace NetEvolve.CodeBuilder;

using System;
using System.Runtime.CompilerServices;

public partial class CSharpCodeBuilder
{
    /// <summary>
    /// Appends a text with several lines, each with the current indentation, followed by a line terminator.
    /// </summary>
    /// <param name="text">The text to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// <list type="bullet">
    /// <item><description>The text is split at <c>"\n"</c> and <c>"\r\n"</c>. Each line break is written as <see cref="CodeBuilderBase.NewLine"/>. A <c>'\r'</c> without a following <c>'\n'</c> does not separate lines and is written unchanged.</description></item>
    /// <item><description>Empty lines stay empty; no indentation is written for them.</description></item>
    /// <item><description>A line terminator is always written after the last line. A text that ends with a line break therefore ends with an empty line. <see langword="null"/> and an empty text write the line terminator only.</description></item>
    /// <item><description>If the current position is mid-line, the first line continues that line without indentation.</description></item>
    /// <item><description>Braces and brackets are ordinary text, also alone on a line. The indentation level does not change.</description></item>
    /// </list>
    /// </remarks>
    public CSharpCodeBuilder AppendLines(string? text)
    {
        if (!string.IsNullOrEmpty(text) && HandlerAppendLines(text.AsSpan(), false))
        {
            HandlerAppendCarriageReturn();
        }

        return AppendLine();
    }

    /// <summary>
    /// Appends an interpolated string with several lines, each with the current indentation, followed by a line terminator.
    /// </summary>
    /// <param name="handler">The interpolated string handler built by the compiler.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// <para>The result is the same as passing the finished text to <see cref="AppendLines(string?)"/>, but no temporary
    /// string is created for it. This includes line breaks inside values and a <c>"\r\n"</c> that is split between two
    /// parts. Values are formatted with the invariant culture.</para>
    /// <para>The parts are written while the string is evaluated. If a value throws an exception, the parts before it
    /// remain in the builder, except for a <c>'\r'</c> directly before the value, and the final line terminator is not written.</para>
    /// </remarks>
    /// <example>
    /// <code>
    /// builder.AppendLines($$"""
    ///     public {{typeName}} {{memberName}}
    ///     {
    ///         get;
    ///     }
    ///     """);
    /// </code>
    /// </example>
    public CSharpCodeBuilder AppendLines(
        [InterpolatedStringHandlerArgument("")] ref CSharpLinesInterpolatedStringHandler handler
    )
    {
        handler.Complete();
        return AppendLine();
    }

    /// <summary>
    /// Appends an interpolated string with several lines, each with the current indentation, and leaves the last line open.
    /// </summary>
    /// <param name="handler">The interpolated string handler built by the compiler.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// Works like <see cref="AppendLines(ref CSharpLinesInterpolatedStringHandler)"/>, but writes no line terminator after
    /// the last line. A text with optional parts can be written in several calls. An empty text writes nothing. A
    /// <c>"\r\n"</c> must not be split between two calls.
    /// </remarks>
    /// <example>
    /// <code>
    /// builder.AppendText($"public class {className}");
    /// if (baseName is not null)
    /// {
    ///     builder.AppendText($" : {baseName}");
    /// }
    /// builder.AppendLines($"\n{{\n}}");
    /// </code>
    /// </example>
    public CSharpCodeBuilder AppendText(
        [InterpolatedStringHandlerArgument("")] ref CSharpLinesInterpolatedStringHandler handler
    )
    {
        handler.Complete();
        return this;
    }

    // Returns true if the text ends with '\r'. It is not written yet, because the next part can start with '\n'.
    // The value must not be empty.
    internal bool HandlerAppendLines(ReadOnlySpan<char> value, bool pendingCarriageReturn)
    {
        if (pendingCarriageReturn && value[0] != '\n')
        {
            AppendLinePart("\r".AsSpan()); // Inside a line, so the next characters are not indented.
        }

        int index;
        while ((index = value.IndexOf('\n')) >= 0)
        {
            AppendLinePart(value.Slice(0, index > 0 && value[index - 1] == '\r' ? index - 1 : index));
            _ = AppendLine();
            value = value.Slice(index + 1);
        }

        var endsWithCarriageReturn = !value.IsEmpty && value[value.Length - 1] == '\r';
        AppendLinePart(endsWithCarriageReturn ? value.Slice(0, value.Length - 1) : value);
        return endsWithCarriageReturn;
    }

    internal void HandlerAppendCarriageReturn()
    {
        EnsureIndented();
        HandlerRawAppend("\r");
    }

    private void AppendLinePart(ReadOnlySpan<char> value)
    {
        if (!value.IsEmpty)
        {
            EnsureIndented();
            AppendChars(value);
        }
    }
}
