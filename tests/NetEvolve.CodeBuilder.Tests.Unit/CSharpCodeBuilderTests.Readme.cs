namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

// The examples are copied from README.md without changes. Readme_Examples_Should_Be_Covered fails if they differ.
#pragma warning disable CA1305 // The overloads without a format provider use the invariant culture
#pragma warning disable IDE0017 // Simplify object initialization
#pragma warning disable IDE0058 // Expression value is never used
public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task Readme_Should_Mention_Every_Public_Method(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var readme = await File.ReadAllTextAsync(FindReadme(), cancellationToken).ConfigureAwait(false);
        var reference = readme[readme.IndexOf("API Reference", StringComparison.Ordinal)..];
        var missing = typeof(CSharpCodeBuilder)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<ObsoleteAttribute>() is null)
            .Select(m => m.Name)
            .Distinct(StringComparer.Ordinal)
            .Where(n =>
                !reference.Contains(n + "(", StringComparison.Ordinal)
                && !reference.Contains(n + "<", StringComparison.Ordinal)
            )
            .ToArray();

        _ = await Assert.That(missing).IsEmpty();
    }

    [Test]
    public async Task Readme_Examples_Should_Be_Covered(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var readme = FindReadme();
        var testFile = Path.Combine(
            Path.GetDirectoryName(readme)!,
            "tests",
            "NetEvolve.CodeBuilder.Tests.Unit",
            "CSharpCodeBuilderTests.Readme.cs"
        );
        var source = WithoutWhitespace(await File.ReadAllTextAsync(testFile, cancellationToken).ConfigureAwait(false));
        var examples = GetReadmeCodeBlocks(await File.ReadAllTextAsync(readme, cancellationToken).ConfigureAwait(false))
            .Where(b => !b.IsOutput && b.Code != "using NetEvolve.CodeBuilder;")
            .Select(b => b.Code)
            .ToArray();

        _ = await Assert.That(examples).IsNotEmpty();
        _ = await Assert
            .That(examples.Where(e => !source.Contains(WithoutWhitespace(e), StringComparison.Ordinal)))
            .IsEmpty();
    }

    [Test]
    [MethodDataSource(nameof(ReadmeExamples))]
    public async Task Readme_Example_Should_Create_The_Output_Shown(
        string heading,
        Func<string> example,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentNullException.ThrowIfNull(example);

        var readme = await File.ReadAllTextAsync(FindReadme(), cancellationToken).ConfigureAwait(false);
        var expected = GetReadmeCodeBlocks(readme).Single(b => b.IsOutput && b.Heading == heading).Code;

        _ = await Assert.That(example().ReplaceLineEndings("\n").TrimEnd('\n')).IsEqualTo(expected);
    }

    [Test]
    public async Task Readme_Every_Output_Should_Be_Tested(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var readme = await File.ReadAllTextAsync(FindReadme(), cancellationToken).ConfigureAwait(false);
        var outputs = GetReadmeCodeBlocks(readme).Where(b => b.IsOutput).Select(b => b.Heading);

        _ = await Assert.That(outputs).IsEquivalentTo(ReadmeExamples().Select(e => e().Heading));
    }

    [Test]
    public async Task Readme_Examples_Without_Output_Should_Work()
    {
        var (builder, largeBuilder) = ReadmeSnippets.CreatingABuilder();
        var (first, second) = ReadmeSnippets.CapacityManagement();

        using (Assert.Multiple())
        {
            _ = await Assert.That(builder.Capacity).IsGreaterThanOrEqualTo(256);
            _ = await Assert.That(largeBuilder.Capacity).IsGreaterThanOrEqualTo(4096);
            _ = await Assert.That(ReadmeSnippets.UsingTabs().Append("{").Append("a").ToString()).Contains("\ta");
            _ = await Assert.That(ReadmeSnippets.FixedLineTerminator().AppendLine("a").ToString()).IsEqualTo("a\n");
            _ = await Assert.That(first).IsEqualTo("// First file" + Environment.NewLine);
            _ = await Assert.That(second).IsEqualTo("// Second file" + Environment.NewLine);
        }
    }

    public static IEnumerable<Func<(string Heading, Func<string> Example)>> ReadmeExamples()
    {
        yield return () => ("Simple Code Generation", ReadmeSnippets.SimpleCodeGeneration);
        yield return () => ("Working with Indentation", ReadmeSnippets.WorkingWithIndentation);
        yield return () => ("Interpolated Strings", ReadmeSnippets.InterpolatedStrings);
        yield return () => ("Multi-Line Text", ReadmeSnippets.MultiLineText);
        yield return () => ("Conditional Code Generation", ReadmeSnippets.ConditionalCodeGeneration);
        yield return () => ("Conditional Interpolated Strings", ReadmeSnippets.ConditionalInterpolatedStrings);
        yield return () => ("Format Support", ReadmeSnippets.FormatSupport);
        yield return () => ("XML Documentation Generation", ReadmeSnippets.XmlDocumentationGeneration);
        yield return () => ("Memory-Efficient Operations", ReadmeSnippets.MemoryEfficientOperations);
        yield return () =>
            ("Class Generation", () => ReadmeSnippets.GenerateClass("Customer", ("Guid", "Id"), ("string", "Name")));
        yield return () =>
            ("Method Generation with Conditions", () =>
                ReadmeSnippets.GenerateMethod("Save", true, true, ("string", "path"), ("bool", "overwrite"))
            );
    }

    private static string FindReadme()
    {
        var directory = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(directory, "README.md")))
        {
            directory = Path.GetDirectoryName(directory) ?? throw new FileNotFoundException("README.md not found.");
        }

        return Path.Combine(directory, "README.md");
    }

    private static string WithoutWhitespace(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));

    // Returns all C# blocks with the heading above them. An output has a line that starts with "**Output" in front of it.
    private static List<(string Heading, bool IsOutput, string Code)> GetReadmeCodeBlocks(string readme)
    {
        var blocks = new List<(string, bool, string)>();
        var heading = "";

        foreach (
            Match match in Regex.Matches(
                readme.ReplaceLineEndings("\n"),
                "^#+ (?<heading>.+)$|^(?<output>\\*\\*Output.*\n)?```(?<language>\\w+)\n(?<code>(?:.*\n)*?)```$",
                RegexOptions.Multiline | RegexOptions.ExplicitCapture,
                TimeSpan.FromSeconds(10)
            )
        )
        {
            if (match.Groups["heading"].Success)
            {
                heading = match.Groups["heading"].Value;
            }
            else if (match.Groups["language"].Value == "csharp")
            {
                blocks.Add((heading, match.Groups["output"].Success, match.Groups["code"].Value.TrimEnd('\n')));
            }
        }

        return blocks;
    }

    private static class ReadmeSnippets
    {
        public static (CSharpCodeBuilder, CSharpCodeBuilder) CreatingABuilder()
        {
            // Default constructor
            var builder = new CSharpCodeBuilder();

            // With room for at least 4,096 characters, if you know the size roughly
            var largeBuilder = new CSharpCodeBuilder(4096);

            return (builder, largeBuilder);
        }

        public static string SimpleCodeGeneration()
        {
            var builder = new CSharpCodeBuilder();

            using (builder.EnterScopeLine("public class HelloWorld"))
            {
                using (builder.EnterScopeLine("public void SayHello()"))
                {
                    builder.AppendLine("Console.WriteLine(\"Hello, World!\");");
                }
            }

            var code = builder.ToStringAndClear();
            return code;
        }

        public static string WorkingWithIndentation()
        {
            var builder = new CSharpCodeBuilder();

            builder
                .AppendLine("namespace MyNamespace")
                .Append("{")
                .AppendLine("public class MyClass")
                .Append("{")
                .AppendLine("private int _field;")
                .AppendLine()
                .AppendLine("public int Property { get; set; }")
                .Append("}")
                .Append("}");

            var code = builder.ToStringAndClear();
            return code;
        }

        public static CSharpCodeBuilder UsingTabs()
        {
            var builder = new CSharpCodeBuilder();
            builder.UseTabs = true; // One tab per level instead of four spaces

            return builder;
        }

        public static CSharpCodeBuilder FixedLineTerminator()
        {
            var builder = new CSharpCodeBuilder();
            builder.NewLine = "\n"; // Same output on every operating system, default is Environment.NewLine

            return builder;
        }

        public static string InterpolatedStrings()
        {
            var builder = new CSharpCodeBuilder();
            var typeName = "string";
            var maxLength = 50;

            builder
                .AppendLineInterpolated($"public const int MaxLength = {maxLength};")
                .AppendInterpolated($"public {typeName} Name {{ get; set; }}")
                .AppendLine(" = \"\";");

            var code = builder.ToStringAndClear();
            return code;
        }

        public static string MultiLineText()
        {
            var builder = new CSharpCodeBuilder();
            var typeName = "Guid";
            var isSealed = true;

            using (builder.EnterScopeLine("namespace MyNamespace"))
            {
                builder
                    .AppendText($"public {(isSealed ? "sealed " : "")}class CustomerId")
                    .AppendLines(
                        $$"""

                        {
                            private readonly {{typeName}} _value;

                            public {{typeName}} Value => _value;
                        }
                        """
                    );
            }

            var code = builder.ToStringAndClear();
            return code;
        }

        public static string ConditionalCodeGeneration()
        {
            var builder = new CSharpCodeBuilder();
            var includeComments = true;
            var isPublic = true;
            var isStatic = false;

            builder
                .AppendLineIf(includeComments, "// This is a dynamically generated class")
                .AppendIf(isPublic, "public ")
                .AppendIf(isStatic, "static ")
                .AppendLine("class MyClass")
                .Append("{")
                .AppendLineIf(includeComments, "// Class implementation here")
                .Append("}");

            var code = builder.ToStringAndClear();
            return code;
        }

        public static string ConditionalInterpolatedStrings()
        {
            var builder = new CSharpCodeBuilder();
            var baseType = "IDisposable";
            var isDerived = true;

            builder.AppendInterpolated($"class MyClass").AppendInterpolatedIf(isDerived, $" : {baseType}").AppendLine();

            var code = builder.ToStringAndClear();
            return code;
        }

        public static string FormatSupport()
        {
            var builder = new CSharpCodeBuilder();
            var format = "public {0} {1} {{ get; }}"; // For example from a configuration file

            builder
                .AppendLineFormat(format, "string", "Name")
                .AppendLineFormat(new CultureInfo("de-DE"), "// Price: {0:N2}", 1234.5m);

            var code = builder.ToStringAndClear();
            return code;
        }

        public static string XmlDocumentationGeneration()
        {
            var builder = new CSharpCodeBuilder();

            builder
                .AppendXmlDocSummary("Calculates the sum of two numbers.")
                .AppendXmlDocParam("a", "The first number to add.")
                .AppendXmlDocParam("b", "The second number to add.")
                .AppendXmlDocReturns("The sum of the two numbers.")
                .AppendLine("public int Add(int a, int b)")
                .Append("{")
                .AppendLine("return a + b;")
                .Append("}");

            var code = builder.ToStringAndClear();
            return code;
        }

        public static string MemoryEfficientOperations()
        {
            var builder = new CSharpCodeBuilder();
            var source = "string GetValue(int index)";

            builder.Append("public string ").Append(source.AsSpan(7, 8)).AppendLine("();");

            var code = builder.ToStringAndClear();
            return code;
        }

        public static (string, string) CapacityManagement()
        {
            var builder = new CSharpCodeBuilder(1024);

            builder.AppendLine("// First file");
            var first = builder.ToString();

            builder.Clear().EnsureCapacity(4096); // The next text is larger

            builder.AppendLine("// Second file");
            var second = builder.ToStringAndClear(); // Last text: give the memory back

            return (first, second);
        }

        public static string GenerateClass(string className, params (string Type, string Name)[] properties)
        {
            var builder = new CSharpCodeBuilder();

            builder
                .AppendLine("using System;")
                .AppendLine()
                .AppendXmlDocSummary($"Represents a {className} entity.")
                .AppendLineInterpolated($"public class {className}");

            using (builder.EnterScope())
            {
                foreach (var (type, name) in properties)
                {
                    builder.AppendLineInterpolated($"public {type} {name} {{ get; set; }}");
                }
            }

            return builder.ToStringAndClear();
        }

        public static string GenerateMethod(
            string methodName,
            bool isAsync,
            bool isPublic,
            params (string Type, string Name)[] parameters
        )
        {
            var builder = new CSharpCodeBuilder();

            builder
                .AppendXmlDocSummary($"Executes the {methodName} operation.")
                .AppendIf(isPublic, "public ")
                .Append(isAsync ? "async Task" : "void")
                .AppendInterpolated($" {methodName}(");

            for (var i = 0; i < parameters.Length; i++)
            {
                var (type, name) = parameters[i];
                builder.AppendIf(i > 0, ", ").AppendInterpolated($"{type} {name}");
            }

            using (builder.EnterScopeLine(")"))
            {
                builder.AppendLineIf(isAsync, "await Task.CompletedTask;").AppendLine("// Implementation here");
            }

            return builder.ToStringAndClear();
        }
    }
}
