using System.Runtime.InteropServices;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Filters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using NetEvolve.CodeBuilder.Benchmarks;
using Perfolizer.Horology;

Runtime[] runtimes = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
    ? [CoreRuntime.Core10_0, ClrRuntime.Net48]
    : [CoreRuntime.Core10_0];

// The generated projects inherit the rules of this repository, but their code does not follow them.
string[] buildArguments =
[
    "/p:GenerateDocumentationFile=false",
    "/p:RunAnalyzers=false",
    "/p:CSharpier_Bypass=true",
    "/p:GeneratePackageOnBuild=false",
];

// Each runtime gets its own run, because a table can only have one baseline for each benchmark.
foreach (var runtime in runtimes)
{
    // Identical code can differ between two processes, so many short processes are better than a few long ones.
    var current = Job
        .Default.WithRuntime(runtime)
        .WithLaunchCount(5)
        .WithWarmupCount(6)
        .WithIterationCount(8)
        .WithIterationTime(TimeInterval.FromMilliseconds(100))
        .WithMsBuildArguments(buildArguments)
        .WithId("current");
    var baseline = current
        .WithMsBuildArguments([.. buildArguments, $"/p:CodeBuilderVersion={ReleaseBenchmarks.BaselineVersion}"])
        .WithEnvironmentVariable(ReleaseBenchmarks.VersionVariable, ReleaseBenchmarks.BaselineVersion)
        .WithId(ReleaseBenchmarks.BaselineVersion)
        .AsBaseline();

    _ = BenchmarkRunner.Run<ReleaseBenchmarks>(CreateConfig(runtime, baseline, current), args);
    _ = BenchmarkRunner.Run<NewApiBenchmarks>(CreateConfig(runtime, current), args);
}

static ManualConfig CreateConfig(Runtime runtime, params Job[] jobs) =>
    ManualConfig
        .CreateEmpty()
        .AddJob(jobs)
        .AddLogger(ConsoleLogger.Default)
        .AddColumnProvider(DefaultColumnProviders.Instance)
        .AddDiagnoser(MemoryDiagnoser.Default)
        .AddExporter(MarkdownExporter.GitHub)
        .HideColumns(
            "Arguments",
            "EnvironmentVariables",
            "Runtime",
            "IterationCount",
            "IterationTime",
            "LaunchCount",
            "WarmupCount"
        )
        .AddFilter(
            // 1.3.0 has no interpolated string handler for .NET Framework.
            new SimpleFilter(x =>
                runtime is CoreRuntime
                || x.Descriptor.WorkloadMethod.Name != nameof(ReleaseBenchmarks.InterpolatedLines)
            )
        )
        .WithArtifactsPath(Path.Combine("BenchmarkDotNet.Artifacts", runtime.MsBuildMoniker));
