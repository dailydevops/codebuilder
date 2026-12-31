namespace NetEvolve.CodeBuilder;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
#if NETSTANDARD2_0
using System.Runtime.InteropServices;
#endif

public partial class CSharpCodeBuilder
{
    // C# ends a single-line comment at each of these characters.
    private static readonly char[] _lineTerminators = ['\r', '\n', '\u0085', '\u2028', '\u2029'];

    /// <summary>
    /// Appends a single-line XML documentation comment.
    /// </summary>
    /// <param name="content">The content for the documentation comment.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// If the content is null or empty, the method returns without appending anything. Content containing line breaks
    /// results in one comment line each; the other XML documentation methods handle line breaks the same way.
    /// XML escaping is the responsibility of the caller.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendXmlDoc(string? content) =>
        string.IsNullOrEmpty(content)
            ? this
            : EnsureNewLineForXmlDoc().Append("/// ").AppendDocText(content).AppendLine();

    /// <summary>
    /// Appends an XML documentation summary element.
    /// </summary>
    /// <param name="summary">The summary text to include in the documentation.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the summary is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocSummary(string? summary)
    {
        if (string.IsNullOrEmpty(summary))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .AppendLine("/// <summary>")
            .Append("/// ")
            .AppendDocText(summary)
            .AppendLine()
            .AppendLine("/// </summary>");
    }

    /// <summary>
    /// Appends an XML documentation summary element with multiple lines.
    /// </summary>
    /// <param name="summaryLines">The summary lines to include in the documentation.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If <paramref name="summaryLines"/> is <see langword="null"/>, empty, or every element is <see langword="null"/> or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocSummary(IEnumerable<string>? summaryLines) =>
        AppendDocLines(summaryLines, "/// <summary>", "/// </summary>");

    /// <summary>
    /// Appends an XML documentation param element.
    /// </summary>
    /// <param name="paramName">The name of the parameter.</param>
    /// <param name="description">The description of the parameter.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the parameter name or description is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocParam(string? paramName, string? description)
    {
        if (string.IsNullOrEmpty(paramName) || string.IsNullOrEmpty(description))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .Append("/// <param name=\"")
            .AppendDocText(paramName)
            .Append("\">")
            .AppendDocText(description)
            .AppendLine("</param>");
    }

    /// <summary>
    /// Appends multiple XML documentation param elements.
    /// </summary>
    /// <param name="parameters">A collection of parameter name and description pairs.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the parameters collection is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocParams(IEnumerable<(string Name, string Description)>? parameters) =>
        AppendDocPairs(parameters, static (builder, name, description) => builder.AppendXmlDocParam(name, description));

    /// <summary>
    /// Appends an XML documentation returns element.
    /// </summary>
    /// <param name="description">The description of the return value.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the description is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocReturns(string? description)
    {
        if (string.IsNullOrEmpty(description))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc().Append("/// <returns>").AppendDocText(description).AppendLine("</returns>");
    }

    /// <summary>
    /// Appends an XML documentation remarks element.
    /// </summary>
    /// <param name="remarks">The remarks text to include in the documentation.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the remarks text is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocRemarks(string? remarks)
    {
        if (string.IsNullOrEmpty(remarks))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .AppendLine("/// <remarks>")
            .Append("/// ")
            .AppendDocText(remarks)
            .AppendLine()
            .AppendLine("/// </remarks>");
    }

    /// <summary>
    /// Appends an XML documentation remarks element with multiple lines.
    /// </summary>
    /// <param name="remarksLines">The remarks lines to include in the documentation.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If <paramref name="remarksLines"/> is <see langword="null"/>, empty, or every element is <see langword="null"/> or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocRemarks(IEnumerable<string>? remarksLines) =>
        AppendDocLines(remarksLines, "/// <remarks>", "/// </remarks>");

    /// <summary>
    /// Appends an XML documentation exception element.
    /// </summary>
    /// <param name="exceptionType">The type of exception that can be thrown.</param>
    /// <param name="description">The description of when the exception is thrown.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the exception type or description is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocException(string? exceptionType, string? description)
    {
        if (string.IsNullOrEmpty(exceptionType) || string.IsNullOrEmpty(description))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .Append("/// <exception cref=\"")
            .AppendDocText(exceptionType)
            .Append("\">")
            .AppendDocText(description)
            .AppendLine("</exception>");
    }

    /// <summary>
    /// Appends an XML documentation exception element.
    /// </summary>
    /// <param name="description">The description of when the exception is thrown.</param>
    /// <typeparam name="TException">The type of exception that can be thrown. Must be a subclass of <see cref="Exception"/>.</typeparam>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// The type is written without its namespace and in <c>cref</c> syntax: a nested type with its declaring types, a
    /// generic type with the names of its type parameters, for example <c>Outer.MyException{T}</c>.
    /// If the description is null or empty, the method returns without appending anything.
    /// XML escaping is the responsibility of the caller.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CSharpCodeBuilder AppendXmlDocException<TException>(string? description)
        where TException : Exception => AppendXmlDocException(CrefName<TException>.Value, description);

    // One string per type: reading it again costs less than looking at the type again.
    private static class CrefName<T>
    {
        internal static readonly string Value = GetCrefName(typeof(T));
    }

    private static string GetCrefName(Type type)
    {
        var name = type.Name;

        // Checked first, so that a plain type costs no allocation.
        if (type.IsGenericType)
        {
            // The number behind the backtick counts the own type parameters; those of the declaring types come first.
            var parts = name.Split('`');
            if (parts.Length == 2)
            {
                var parameters = type.GetGenericTypeDefinition().GetGenericArguments();
                var arity = int.Parse(parts[1], CultureInfo.InvariantCulture);
                var own = parameters.Skip(parameters.Length - arity).Select(static parameter => parameter.Name);
                name = $"{parts[0]}{{{string.Join(", ", own)}}}";
            }
        }

        return type.IsNested ? $"{GetCrefName(type.DeclaringType!)}.{name}" : name;
    }

    /// <summary>
    /// Appends multiple XML documentation exception elements.
    /// </summary>
    /// <param name="exceptions">A collection of exception type and description pairs.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the exceptions collection is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocExceptions(IEnumerable<(string Type, string Description)>? exceptions) =>
        AppendDocPairs(exceptions, static (builder, type, description) =>
            builder.AppendXmlDocException(type, description)
        );

    /// <summary>
    /// Appends an XML documentation example element.
    /// </summary>
    /// <param name="example">The example text or code to include in the documentation.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the example is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocExample(string? example)
    {
        if (string.IsNullOrEmpty(example))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .AppendLine("/// <example>")
            .Append("/// ")
            .AppendDocText(example)
            .AppendLine()
            .AppendLine("/// </example>");
    }

    /// <summary>
    /// Appends an XML documentation example element with multiple lines.
    /// </summary>
    /// <param name="exampleLines">The example lines to include in the documentation.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If <paramref name="exampleLines"/> is <see langword="null"/>, empty, or every element is <see langword="null"/> or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocExample(IEnumerable<string>? exampleLines) =>
        AppendDocLines(exampleLines, "/// <example>", "/// </example>");

    /// <summary>
    /// Appends an XML documentation see element for cross-references.
    /// </summary>
    /// <param name="cref">The cross-reference to another member or type.</param>
    /// <param name="isHref">If set to <see langword="true"/>, uses 'href' instead of 'cref' for external links.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the cref is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocSee(string? cref, bool isHref = false)
    {
        if (string.IsNullOrEmpty(cref))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .Append("/// <see ")
            .Append(isHref ? "href" : "cref")
            .Append("=\"")
            .AppendDocText(cref)
            .AppendLine("\"/>");
    }

    /// <summary>
    /// Appends an XML documentation seealso element for see-also references.
    /// </summary>
    /// <param name="cref">The cross-reference to another member or type.</param>
    /// <param name="isHref">If set to <see langword="true"/>, uses 'href' instead of 'cref' for external links.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the cref is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocSeeAlso(string? cref, bool isHref = false)
    {
        if (string.IsNullOrEmpty(cref))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .Append("/// <seealso ")
            .Append(isHref ? "href" : "cref")
            .Append("=\"")
            .AppendDocText(cref)
            .AppendLine("\"/>");
    }

    /// <summary>
    /// Appends an XML documentation value element for property documentation.
    /// </summary>
    /// <param name="description">The description of the property value.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the description is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocValue(string? description)
    {
        if (string.IsNullOrEmpty(description))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc().Append("/// <value>").AppendDocText(description).AppendLine("</value>");
    }

    /// <summary>
    /// Appends an XML documentation typeparam element for generic type parameters.
    /// </summary>
    /// <param name="paramName">The name of the type parameter.</param>
    /// <param name="description">The description of the type parameter.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the parameter name or description is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocTypeParam(string? paramName, string? description)
    {
        if (string.IsNullOrEmpty(paramName) || string.IsNullOrEmpty(description))
        {
            return this;
        }

        return EnsureNewLineForXmlDoc()
            .Append("/// <typeparam name=\"")
            .AppendDocText(paramName)
            .Append("\">")
            .AppendDocText(description)
            .AppendLine("</typeparam>");
    }

    /// <summary>
    /// Appends multiple XML documentation typeparam elements.
    /// </summary>
    /// <param name="typeParameters">A collection of type parameter name and description pairs.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the type parameters collection is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocTypeParams(IEnumerable<(string, string)>? typeParameters) =>
        AppendDocPairs(typeParameters, static (builder, name, description) =>
            builder.AppendXmlDocTypeParam(name, description)
        );

    /// <summary>
    /// Appends an inheritdoc XML documentation element.
    /// </summary>
    /// <param name="cref">Optional cross-reference to specify which member to inherit documentation from.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If no cref is provided, inherits documentation from the base or interface member. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocInheritDoc(string? cref = null) =>
        string.IsNullOrEmpty(cref)
            ? EnsureNewLineForXmlDoc().AppendLine("/// <inheritdoc />")
            : EnsureNewLineForXmlDoc().Append("/// <inheritdoc cref=\"").AppendDocText(cref).AppendLine("\" />");

    /// <summary>
    /// Appends a custom XML documentation element.
    /// </summary>
    /// <param name="elementName">The name of the XML element.</param>
    /// <param name="content">The content of the XML element.</param>
    /// <param name="attributes">Optional attributes for the XML element.</param>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>If the element name is null or empty, the method returns without appending anything. XML escaping is the responsibility of the caller.</remarks>
    public CSharpCodeBuilder AppendXmlDocCustomElement(
        string? elementName,
        string? content = null,
        string? attributes = null
    )
    {
        if (string.IsNullOrEmpty(elementName))
        {
            return this;
        }

        var docBuilder = EnsureNewLineForXmlDoc().Append("/// <").AppendDocText(elementName);

        if (!string.IsNullOrEmpty(attributes))
        {
            _ = docBuilder.Append(' ').AppendDocText(attributes);
        }

        if (string.IsNullOrEmpty(content))
        {
            return docBuilder.AppendLine(" />");
        }

        return docBuilder.Append('>').AppendDocText(content).Append("</").AppendDocText(elementName).AppendLine(">");
    }

    // Lists and arrays are iterated by index, because the enumerator behind the interface is an allocation. The exact
    // type check is on purpose: a type derived from List<T> can bring its own IEnumerable<T> implementation.
    private CSharpCodeBuilder AppendDocLines(IEnumerable<string>? lines, string startTag, string endTag)
    {
        if (lines is null)
        {
            return this;
        }

        var isStarted = false;

        if (lines.GetType() == typeof(List<string>))
        {
            var list = (List<string>)lines;
            for (var i = 0; i < list.Count; i++)
            {
                isStarted = AppendDocLine(list[i], startTag, isStarted);
            }
        }
        else if (lines is string[] array)
        {
            foreach (var line in array)
            {
                isStarted = AppendDocLine(line, startTag, isStarted);
            }
        }
        else
        {
            foreach (var line in lines)
            {
                isStarted = AppendDocLine(line, startTag, isStarted);
            }
        }

        return isStarted ? AppendLine(endTag) : this;
    }

    // Writes the start tag in front of the first line with content. Returns whether the start tag has been written.
    private bool AppendDocLine(string? line, string startTag, bool isStarted)
    {
        if (string.IsNullOrEmpty(line))
        {
            return isStarted;
        }

        if (!isStarted)
        {
            _ = EnsureNewLineForXmlDoc().AppendLine(startTag);
        }

        _ = Append("/// ").AppendDocText(line).AppendLine();
        return true;
    }

    // Same iteration as in AppendDocLines.
    private CSharpCodeBuilder AppendDocPairs(
        IEnumerable<(string, string)>? pairs,
        Func<CSharpCodeBuilder, string, string, CSharpCodeBuilder> append
    )
    {
        if (pairs is null)
        {
            return this;
        }

        if (pairs.GetType() == typeof(List<(string, string)>))
        {
            var list = (List<(string, string)>)pairs;
            for (var i = 0; i < list.Count; i++)
            {
                var (name, description) = list[i];
                _ = append(this, name, description);
            }
        }
        else if (pairs is (string, string)[] array)
        {
            foreach (var (name, description) in array)
            {
                _ = append(this, name, description);
            }
        }
        else
        {
            foreach (var (name, description) in pairs)
            {
                _ = append(this, name, description);
            }
        }

        return this;
    }

    /// <summary>
    /// Ensures that XML documentation comments start on a new line if there's already content in the builder.
    /// </summary>
    /// <returns>The current <see cref="CSharpCodeBuilder"/> instance to allow for method chaining.</returns>
    /// <remarks>
    /// This method checks if the builder already has content and if we're not already on a new line,
    /// it appends a line break to ensure XML documentation starts on a fresh line.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CSharpCodeBuilder EnsureNewLineForXmlDoc() => AppendLineIf(Length > 0 && !_isNewline);

    // Appends text without the brace and line break handling of Append(string), and prefixes every further line with "/// ".
    private CSharpCodeBuilder AppendDocText(string? text)
    {
        var value = text!;
        var end = IndexOfLineTerminator(value, 0);
        return end < 0 ? Append(value, 0, value.Length) : AppendDocTextLines(value, end);
    }

    // Kept apart from AppendDocText, so that text without line terminators, the normal case, takes a short path.
    private CSharpCodeBuilder AppendDocTextLines(string value, int end)
    {
        var start = 0;

        do
        {
            _ = Append(value, start, end - start);
            start = end + 1;

            if (value[end] is not ('\r' or '\n'))
            {
                // A space, because the text after a Unicode line terminator would compile as code.
                _ = Append(' ');
                continue;
            }

            _ = AppendLine().Append("/// ");
            if (value[end] == '\r' && start < value.Length && value[start] == '\n')
            {
                start++;
            }
        } while ((end = IndexOfLineTerminator(value, start)) >= 0);

        return Append(value, start, value.Length - start);
    }

#if NETSTANDARD2_0
    // IndexOfAny is slow with five characters on .NET Framework, but faster than the loop on newer runtimes, which
    // can load this build too: a source generator under "dotnet build", for example.
    private static readonly bool _isNetFramework = RuntimeInformation.FrameworkDescription.StartsWith(
        ".NET Framework",
        StringComparison.Ordinal
    );

    private static int IndexOfLineTerminator(string value, int start) =>
        _isNetFramework ? ScanForLineTerminator(value, start) : value.IndexOfAny(_lineTerminators, start);

#pragma warning disable S6640 // Unsafe code is intentional: the bounds checks cost about as much as the search itself
    private static unsafe int ScanForLineTerminator(string value, int start)
    {
        var length = value.Length;

        fixed (char* text = value)
        {
            var i = start;
            while (i < length)
            {
                // Four characters at once, as long as none of them can be a line terminator.
                while (
                    i <= length - 4
                    && !(
                        MayBeLineTerminator(text[i])
                        | MayBeLineTerminator(text[i + 1])
                        | MayBeLineTerminator(text[i + 2])
                        | MayBeLineTerminator(text[i + 3])
                    )
                )
                {
                    i += 4;
                }

                for (var end = Math.Min(i + 4, length); i < end; i++)
                {
                    // The characters at which C# ends a single-line comment.
                    if (text[i] is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029')
                    {
                        return i;
                    }
                }
            }
        }

        return -1;
    }
#pragma warning restore S6640

    // One comparison rules out printable ASCII and most other characters between '\r' and '\u0085'.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool MayBeLineTerminator(char value) => (uint)(value - '\u000E') >= '\u0085' - '\u000E';
#else
    private static int IndexOfLineTerminator(string value, int start) => value.IndexOfAny(_lineTerminators, start);
#endif
}
