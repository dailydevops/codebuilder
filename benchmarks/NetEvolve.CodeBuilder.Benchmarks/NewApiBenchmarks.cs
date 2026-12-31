namespace NetEvolve.CodeBuilder.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

/// <summary>Compares API that was added after 1.3.0 with the way that was necessary before, both on the current code.</summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class NewApiBenchmarks
{
    private const string Name = "Customer";
    private static readonly string[] _lineBreaks = ["\r\n", "\n"];

    [GlobalSetup]
    public void Setup()
    {
        if (
            SplitLines() != AppendLinesInterpolated()
            || Scope() != EnterScope()
            || !CreateWithToString().SequenceEqual(CreateWithToStringAndClear())
        )
        {
            throw new InvalidOperationException("The old and the new way have to create the same text.");
        }
    }

    [BenchmarkCategory("Multi-line text")]
    [Benchmark(Baseline = true, Description = "Split and AppendLine")]
    public string SplitLines()
    {
        var builder = new CSharpCodeBuilder().Append('{');
        for (var i = 0; i < 20; i++)
        {
            var text = $$"""
                public string Get{{Name}}{{i}}(int id)
                {
                    var key = "{{Name}}" + id;

                    return _cache[key];
                }
                """;
            foreach (var line in text.Split(_lineBreaks, StringSplitOptions.None))
            {
                _ = builder.Append(line.AsSpan()).AppendLine();
            }
        }

        return builder.ToStringAndClear();
    }

    [BenchmarkCategory("Multi-line text")]
    [Benchmark(Description = "AppendLines($\"...\")")]
    public string AppendLinesInterpolated()
    {
        var builder = new CSharpCodeBuilder().Append('{');
        for (var i = 0; i < 20; i++)
        {
            _ = builder.AppendLines(
                $$"""
                public string Get{{Name}}{{i}}(int id)
                {
                    var key = "{{Name}}" + id;

                    return _cache[key];
                }
                """
            );
        }

        return builder.ToStringAndClear();
    }

    [BenchmarkCategory("Scope")]
    [Benchmark(Baseline = true, Description = "Scope()")]
    public string Scope()
    {
        var builder = new CSharpCodeBuilder();
        for (var i = 0; i < 100; i++)
        {
            using (builder.Scope())
            {
                _ = builder.AppendLine("Run();");
            }
        }

        return builder.ToStringAndClear();
    }

    [BenchmarkCategory("Scope")]
    [Benchmark(Description = "EnterScope()")]
    public string EnterScope()
    {
        var builder = new CSharpCodeBuilder();
        for (var i = 0; i < 100; i++)
        {
            using (builder.EnterScope())
            {
                _ = builder.AppendLine("Run();");
            }
        }

        return builder.ToStringAndClear();
    }

    /// <summary>100 builders, one after the other. Without a return to the pool, each one needs new memory.</summary>
    [BenchmarkCategory("Many small builders")]
    [Benchmark(Baseline = true, Description = "ToString()")]
    public string[] CreateWithToString()
    {
        var results = new string[100];
        for (var i = 0; i < results.Length; i++)
        {
            results[i] = CreateLines().ToString();
        }

        return results;
    }

    [BenchmarkCategory("Many small builders")]
    [Benchmark(Description = "ToStringAndClear()")]
    public string[] CreateWithToStringAndClear()
    {
        var results = new string[100];
        for (var i = 0; i < results.Length; i++)
        {
            results[i] = CreateLines().ToStringAndClear();
        }

        return results;
    }

    private static CSharpCodeBuilder CreateLines()
    {
        var builder = new CSharpCodeBuilder();
        for (var i = 0; i < 4; i++)
        {
            _ = builder.AppendLine("customer.LastModified = timeProvider.GetUtcNow();");
        }

        return builder;
    }
}
