namespace NetEvolve.CodeBuilder.Benchmarks;

using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BenchmarkDotNet.Attributes;

/// <summary>Compares the current code with the last release that wraps a <see cref="StringBuilder"/>.</summary>
public class ReleaseBenchmarks
{
    internal const string BaselineVersion = "1.3.0";
    internal const string VersionVariable = "CODEBUILDER_BASELINE";

    private static readonly string[] _names = [.. Enumerable.Range(0, 1000).Select(i => $"Customer{i}")];
    private static readonly string[] _docLines =
    [
        "Reads the customer from the database.",
        "The result is cached for five minutes.",
        "The cache is shared between all requests.",
        "Use the overload with a token to cancel the operation.",
        "The method is safe for concurrent use.",
    ];

    [GlobalSetup]
    public void Setup()
    {
        var version = typeof(CSharpCodeBuilder)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
            .InformationalVersion;
        Console.WriteLine($"// NetEvolve.CodeBuilder {version}");

        var isBaseline = version.StartsWith(BaselineVersion, StringComparison.Ordinal);
        if (isBaseline != (Environment.GetEnvironmentVariable(VersionVariable) == BaselineVersion))
        {
            throw new InvalidOperationException($"The job loaded the wrong version: {version}");
        }

        // Both versions have to create the text with this hash. Update it when a scenario changes.
        Verify(nameof(ClassFile), ClassFile(), "E8-DE-4F-5D-E7-CA-95-4F");
        Verify(nameof(LargeFile), LargeFile(), "A4-34-1E-7B-32-6E-79-E4");
        Verify(nameof(PlainLines), PlainLines(), "BD-3C-FF-AA-F5-89-C9-FA");
        Verify(nameof(FormattedLines), FormattedLines(), "70-6F-68-82-B3-EC-C5-A6");
        Verify(nameof(XmlDocumentation), XmlDocumentation(), "AE-28-04-72-44-00-75-8B");
        Verify(nameof(SmallBuilders), string.Concat(SmallBuilders()), "CF-0A-4B-9D-33-93-76-3B");
#if NET
        Verify(nameof(InterpolatedLines), InterpolatedLines(), "92-BB-88-ED-9C-57-DF-7A");
#endif
    }

    /// <summary>A class with 10 properties and 10 methods.</summary>
    [Benchmark]
    public string ClassFile() => CreateClass(10);

    /// <summary>The same class with 1000 properties and 1000 methods.</summary>
    [Benchmark]
    public string LargeFile() => CreateClass(1000);

    /// <summary>100 lines on 4 indentation levels.</summary>
    [Benchmark]
    public string PlainLines()
    {
        var builder = new CSharpCodeBuilder();
        for (var level = 0; level < 4; level++)
        {
            for (var i = 0; i < 25; i++)
            {
                _ = builder.AppendLine("customer.LastModified = timeProvider.GetUtcNow();");
            }

            _ = builder.Append('{');
        }

        return builder.ToString();
    }

    /// <summary>100 interpolated lines with a string and an integer.</summary>
    [Benchmark]
    public string InterpolatedLines()
    {
#if NET
        var builder = new CSharpCodeBuilder();
        for (var i = 0; i < 100; i++)
        {
            _ = builder.AppendLineInterpolated($"private readonly string _field{i} = nameof({_names[i]});");
        }

        return builder.ToString();
#else
        throw new PlatformNotSupportedException();
#endif
    }

    /// <summary>100 lines with a composite format, two strings and an integer.</summary>
    [Benchmark]
    public string FormattedLines()
    {
        var builder = new CSharpCodeBuilder();
        for (var i = 0; i < 100; i++)
        {
            _ = builder.AppendLineFormat("public const {0} {1} = {2};", "int", _names[i], i);
        }

        return builder.ToString();
    }

    /// <summary>20 documentation blocks with a list of 5 lines.</summary>
    [Benchmark]
    public string XmlDocumentation()
    {
        var builder = new CSharpCodeBuilder();
        for (var i = 0; i < 20; i++)
        {
            _ = builder.AppendXmlDocSummary(_docLines);
        }

        return builder.ToString();
    }

    /// <summary>100 builders, one after the other, with one property each.</summary>
    [Benchmark]
    public string[] SmallBuilders()
    {
        var results = new string[100];
        for (var i = 0; i < results.Length; i++)
        {
            var builder = new CSharpCodeBuilder();
            AppendProperty(builder, _names[i]);
            results[i] = builder.ToString();
        }

        return results;
    }

    private static string CreateClass(int members)
    {
        var builder = new CSharpCodeBuilder()
            .AppendLine("namespace Contoso.Customers;")
            .AppendLine()
            .AppendLine("using System;")
            .AppendLine()
            .AppendXmlDocSummary("Manages the customers.");
        using (builder.ScopeLine("public sealed class CustomerService"))
        {
            for (var i = 0; i < members; i++)
            {
                AppendProperty(builder, _names[i]);
            }

            for (var i = 0; i < members; i++)
            {
                _ = builder
                    .AppendXmlDocSummary("Changes the name of the customer.")
                    .AppendXmlDocParam("name", "The new name.")
                    .AppendXmlDocReturns("The old name.")
                    .Append("public string Rename")
                    .Append(_names[i])
                    .AppendLine("(string name)");
                using (builder.Scope())
                {
                    _ = builder.Append("var old = ").Append(_names[i]).AppendLine(";");
                    using (builder.ScopeLine("if (name.Length > 0)"))
                    {
                        _ = builder.Append(_names[i]).AppendLine(" = name;");
                    }

                    _ = builder.AppendLine("return old;");
                }
            }
        }

        return builder.ToString();
    }

    private static void AppendProperty(CSharpCodeBuilder builder, string name) =>
        _ = builder
            .AppendXmlDocSummary("Gets or sets the name of the customer.")
            .Append("public string ")
            .Append(name)
            .AppendLine(" { get; set; } = string.Empty;")
            .AppendLine();

    private static void Verify(string scenario, string text, string expectedHash)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(text.Replace("\r\n", "\n"));
        var hash = BitConverter.ToString(sha256.ComputeHash(bytes), 0, 8);
        if (hash != expectedHash)
        {
            throw new InvalidOperationException(
                $"{scenario} created a different text ({text.Length} characters): {hash}"
            );
        }
    }
}
