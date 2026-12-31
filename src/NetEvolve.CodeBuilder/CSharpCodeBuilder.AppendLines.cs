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
    /// <item><description>Lines inside a multi-line string literal of the text are indented and get <see cref="CodeBuilderBase.NewLine"/> like all other lines, which changes the value of a verbatim literal. Write such a literal with one <see cref="AppendInterpolated"/> call.</description></item>
    /// <item><description>A single <c>'\r'</c>, U+0085, U+2028 and U+2029 end a line in C#, but not here. The text after them is not indented, so inside a raw string literal the compiler can report CS8999.</description></item>
    /// </list>
    /// </remarks>
    public CSharpCodeBuilder AppendLines(string? text) => AppendText(text).AppendLine();

    /// <summary>
    /// Appends a text with several lines, each with the current indentation, and leaves the last line open.
    /// </summary>
    /// <param name="text">The text to append.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// Works like <see cref="AppendLines(string?)"/>, but writes no line terminator after the last line.
    /// <see langword="null"/> and an empty text write nothing. A <c>"\r\n"</c> must not be split between two calls.
    /// </remarks>
    [OverloadResolutionPriority(-1)] // A constant interpolated string still binds to the handler.
    public CSharpCodeBuilder AppendText(string? text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            if (HandlerAppendLines(text!, false))
            {
                HandlerAppendCarriageReturn();
            }
        }

        return this;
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

    // Both overloads return true if the text ends with '\r'. It is not written yet, because the next part can start
    // with '\n'. The value must not be empty.
#pragma warning disable S6640 // Unsafe code is intentional: slicing a span is slow on .NET Framework
#if !NET6_0_OR_GREATER
    // .NET Framework would give every literal of a caller its own pinned local and copy of this code.
    [MethodImpl(MethodImplOptions.NoInlining)]
#endif
    internal unsafe bool HandlerAppendLines(string value, bool pendingCarriageReturn)
    {
        fixed (char* source = value)
        {
            return AppendLineParts(source, value.Length, pendingCarriageReturn);
        }
    }

    internal unsafe bool HandlerAppendLines(ReadOnlySpan<char> value, bool pendingCarriageReturn)
    {
        fixed (char* source = value)
        {
            return AppendLineParts(source, value.Length, pendingCarriageReturn);
        }
    }

    // 512 is AggressiveOptimization, which netstandard2.0 does not define. Otherwise the JIT optimizes for the first
    // texts it sees, and text with many line breaks can make templates with many short parts slower.
    [MethodImpl((MethodImplOptions)512)]
    private unsafe bool AppendLineParts(char* source, int length, bool pendingCarriageReturn)
    {
        ReserveLines(length); // Here, so that the values of an interpolated string reserve their space as well.

        if (pendingCarriageReturn && *source != '\n')
        {
            EnsureIndented();
            AppendChar('\r'); // Inside a line, so the next characters are not indented.
        }

        var end = source + length;
        int index;
        while ((index = new ReadOnlySpan<char>(source, (int)(end - source)).IndexOf('\n')) >= 0)
        {
            AppendLinePart(source, index > 0 && source[index - 1] == '\r' ? index - 1 : index);
            _ = AppendLine();
            source += index + 1;
        }

        var endsWithCarriageReturn = source < end && end[-1] == '\r';
        AppendLinePart(source, (int)(end - source) - (endsWithCarriageReturn ? 1 : 0));
        return endsWithCarriageReturn;
    }

    internal void HandlerAppendCarriageReturn()
    {
        EnsureIndented();
        HandlerRawAppend("\r");
    }

    private unsafe void AppendLinePart(char* value, int count)
    {
        if (count > 0)
        {
            EnsureIndented();
            AppendChars(value, count);
        }
    }
#pragma warning restore S6640
}
