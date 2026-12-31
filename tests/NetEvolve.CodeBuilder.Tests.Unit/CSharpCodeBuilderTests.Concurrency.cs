namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    private const string StressVariable = "CODEBUILDER_STRESS";

    // Sharing a builder is not supported and its content is then undefined. This only checks that the process survives.
    // A write outside an array ends the process, so the threads run in a child process: this test, started once more.
    [Test]
    [NotInParallel]
    public async Task Shared_Builder_Should_Not_Terminate_The_Process()
    {
        if (Environment.GetEnvironmentVariable(StressVariable) is not null)
        {
            AppendInParallel(TimeSpan.FromSeconds(3));
            return;
        }

        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(typeof(CSharpCodeBuilderTests).Assembly.Location);
        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add($"/*/*/*/{nameof(Shared_Builder_Should_Not_Terminate_The_Process)}");
        start.Environment[StressVariable] = "1";

        using var process = Process.Start(start)!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var error = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }

        // The exit code of a run without any test is not zero either.
        _ = await Assert.That(process.ExitCode).IsEqualTo(0).Because(await output + await error);
    }

    private static void AppendInParallel(TimeSpan duration)
    {
        var small = "0123456789";
        var large = new string('x', 700);
        var watch = Stopwatch.StartNew();

        while (watch.Elapsed < duration)
        {
            var builder = new CSharpCodeBuilder();
            _ = Parallel.For(0, 4, thread =>
            {
                for (var i = 0; i < 3000; i++)
                {
                    var text = (i & 7) == 0 ? large : small;
                    try
                    {
                        _ = ((i + thread) % 5) switch
                        {
                            0 => builder.Append(text),
                            1 => builder.AppendLine(text),
                            2 => builder.AppendLines(text),
                            3 => builder.Append(text.AsSpan()),
                            _ => builder.Append(' ', (i % 15) + 2),
                        };

                        // Start again with a small array, so that the builder keeps growing.
                        if (i % (50 + thread) == 0)
                        {
                            _ = builder.ToStringAndClear();
                            _ = builder.Append('{');
                        }
                    }
#pragma warning disable CA1031 // Any exception is a valid result of the unsupported use.
                    catch (Exception exception)
#pragma warning restore CA1031
                    {
                        Debug.WriteLine(exception.Message);
                    }
                }
            });
        }
    }
}
