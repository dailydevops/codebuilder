# Benchmarks

`NetEvolve.CodeBuilder.Benchmarks` compares the current code with 1.3.0, the last release that wraps a `StringBuilder`. A second table shows API that was added later. Run it from the solution root; it takes about 12 minutes:

```shell
dotnet run -c Release -f net10.0 --project benchmarks/NetEvolve.CodeBuilder.Benchmarks
```

- .NET Framework 4.8 is only measured on Windows.
- The Markdown reports are in `BenchmarkDotNet.Artifacts/<framework>/results`.
- Append `-- --filter *ClassFile*` to run a single benchmark.
- CI builds the project, but does not run it.
