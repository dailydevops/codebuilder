# From a StringBuilder Wrapper to a Low-Allocation Builder

Up to version 1.3.0, `CSharpCodeBuilder` was a thin layer over `StringBuilder`. Today it writes into one array that it reuses, mostly from a shared pool, and formats most values directly into it. This document tells how it got there: what the wrapper cost, which changes helped, which ideas did not work, and how to get the most out of the builder.

It is written for developers who use the package, many of them in source generators. A source generator loads the `netstandard2.0` build and, depending on the host, runs on .NET or on .NET Framework. That is why both runtimes appear throughout this document. They often behave differently.

## Result

Compared with 1.3.0, the current version is faster in most of the measured scenarios, but not in all of them. Two are clearly slower on one of the runtimes, and two allocate more memory.

Runtime, as the time of the current version divided by the time of 1.3.0. Below 1.00 is faster:

| Scenario | .NET 10 | Control | .NET Framework 4.8 | Control |
|---|---:|---:|---:|---:|
| Class with 10 properties and 10 methods | 0.81 | 0.99-1.02 | 0.86 | 1.01-1.01 |
| Large file, 525,711 characters | 0.59 | 1.02-1.07 | 0.97 | 0.99-1.01 |
| 100 plain lines | **1.12** | 0.97-1.07 | 0.72 | 1.01-1.03 |
| 100 interpolated lines | 0.92 | 0.99-1.02 | not in 1.3.0 | |
| 100 lines with `AppendLineFormat` | 0.97 | 1.00-1.02 | 0.68 | 0.98-0.99 |
| 20 XML documentation blocks | 0.71 | 0.96-1.01 | **1.33** | 0.99-0.99 |
| 100 small builders, one after the other | **2.47** | 0.97-1.02 | 0.73 | 1.00-1.00 |

Allocated memory, 1.3.0 -> current:

| Scenario | .NET 10 | .NET Framework 4.8 |
|---|---:|---:|
| Class with 10 properties and 10 methods | 27.66 -> 27.17 KB | 27.75 -> 27.25 KB |
| Large file, 525,711 characters | **2,110.84 -> 3,140.66 KB** | **2,114.52 -> 3,138.89 KB** |
| 100 plain lines | **24.16 -> 27.30 KB** | **24.23 -> 27.38 KB** |
| 100 interpolated lines | 27.66 -> 27.00 KB | not in 1.3.0 |
| 100 lines with `AppendLineFormat` | 22.52 -> 17.24 KB | 25.72 -> 17.31 KB |
| 20 XML documentation blocks | 28.20 -> 26.61 KB | 28.46 -> 26.68 KB |
| 100 small builders, one after the other | 117.21 -> 86.74 KB | 118.34 -> 87.78 KB |

Bold values are worse than in 1.3.0. The *control* compares 1.3.0 with a copy of itself and shows how much the measurement varies (range of three processes). Two values are not a clear difference: `AppendLineFormat` on .NET 10 and the large file on .NET Framework.

**Where the current version loses:**

* **Many small builders with `ToString()` took 2.47 times as long on .NET 10** when these tables were measured. `ToString()` does not give the memory of the builder back, so the next builder searched the shared pool without success. Since then, arrays of 256 characters no longer come from the shared pool, which removes this search ([#698](https://github.com/dailydevops/codebuilder/issues/698)). The tables still show the state before that change.
* **XML documentation takes 1.33 times as long on .NET Framework 4.8.** The builder now searches every text for line breaks, which 1.3.0 did not do. Without the search, text with several lines breaks out of the comment. The search was what cost the time ([#699](https://github.com/dailydevops/codebuilder/issues/699)). It has been [made faster](https://github.com/dailydevops/codebuilder/pull/708) after these tables were measured: on .NET Framework 4.8, this scenario now takes 0.52 of the time it took before the change, and 0.66 of the time of 1.3.0 in a separate measurement. Lines of 190 characters are still slower than in 1.3.0, with 1.68 times the time.
* **The large file and the plain lines allocate more**, on both runtimes. The arrays of the pool have fixed sizes, each twice as large as the one before. With `ToString()`, the last one is lost together with its unused part ([#698](https://github.com/dailydevops/codebuilder/issues/698)).
* **Plain lines take about 1.12 times as long on .NET 10.** The control reaches 1.07, so the size of this loss is uncertain.

All scenarios above end with `ToString()`, because 1.3.0 has nothing else. The next table shows what the newer methods add. Both sides use the current version:

| Before -> now | Time, .NET 10 | Time, .NET Framework 4.8 | Allocated, .NET 10 | Allocated, .NET Framework 4.8 |
|---|---:|---:|---:|---:|
| `ToString()` -> `ToStringAndClear()`, 100 small builders | 0.13 | 0.86 | 100.80 -> 48.46 KB | 101.89 -> 49.39 KB |
| Split the text and `AppendLine` -> `AppendLines($"...")` | 0.28 | 0.27 | 16.39 -> 4.83 KB | 33.68 -> 4.85 KB |
| `Scope()` -> `EnterScope()`, 100 blocks | 0.77 | 0.90 | 6.72 -> 3.59 KB | 6.75 -> 3.61 KB |

The small builders in this table write a different text than those in the first two tables, so the ratios cannot be combined. Their time ratio was also measured before the change described above; the difference in time is much smaller now.

### Where These Numbers Come From

The scenarios are in the [benchmark project](../benchmarks/NetEvolve.CodeBuilder.Benchmarks), which uses BenchmarkDotNet. Run it from the root of the repository:

```shell
dotnet run -c Release -f net10.0 --project benchmarks/NetEvolve.CodeBuilder.Benchmarks
```

* **The allocations** come from this command.
* **The runtime ratios do not.** The clock speed of the test machine, a notebook, changed so much that the times of BenchmarkDotNet were too inaccurate. The ratios come from a separate cross-check that runs the same scenarios, but alternates both versions in one process. Each ratio is the median of three processes. The code of the cross-check is not in the repository, but in the description of [#697](https://github.com/dailydevops/codebuilder/pull/697), together with the full results.
* On a quiet machine with a stable clock, the command should reproduce the times as well.

Environment: Intel Core Ultra 7 155H, Windows 11 (10.0.26300), SDK 11.0.101, .NET 10.0.16 and .NET Framework 4.8 (4.8.10011.0), x64, Release, commit `d7c39a3` plus the benchmark project. Other programs were running. On .NET 10, the `net10.0` build was measured, on .NET Framework the `netstandard2.0` build. The `netstandard2.0` build on .NET 10, which a source generator can use, is not part of the tables.

### Numbers in the Next Sections

The numbers in the following sections come from the linked pull requests. Each one compares the state directly before a change with the state after it, unless stated otherwise. The starting points differ, so these numbers cannot be added up or compared with the tables above. A *ratio* is the time after the change divided by the time before, usually measured in CPU cycles: 0.40 means that 40 % of the time is left.

## The Starting Point

The wrapper was simple. It kept a `StringBuilder`, wrote the indentation at the start of a line and passed everything else on. The costs were in the details:

* **Chunks.** `StringBuilder` keeps long text in a chain of separate blocks. `ToString()` has to collect them, and every new builder allocates its blocks again.
* **Temporary strings.** In an interpolated string, every number was first turned into a string and then copied. In the .NET Standard builds, `AppendInterpolated` did not exist at all, so the caller had to create the whole string first. Appending a span created a string there as well.
* **Arrays for arguments.** `AppendFormat("{0}", name)` accepts a list of arguments through `params`. The compiler creates an array for them. Even the overload for a single argument ended up there.
* **Iterators.** The XML documentation methods for several lines filtered out empty lines with LINQ, which allocates an iterator per call.
* **Boxing.** Boxing means that a value such as an `int` is wrapped in an object on the heap. In the `netstandard2.0` build, this happened to `ReadOnlyMemory<char>`, because `StringBuilder` only has an overload for `object` there.
* **Scopes.** `Scope()` returns an `IDisposable`, which is an object of 32 bytes per block of braces.

None of this is dramatic for a single call. But a generator can make thousands of them, and in an editor it can run again after a change to the code.

One more cost arrived after 1.3.0. A [bug fix](https://github.com/dailydevops/codebuilder/pull/598) made the builder indent correctly after text that ends with a line break. For that, it read the last character back from the `StringBuilder` after every append. The fix was right, but it was a reason to look for a better foundation.

## Step 1: Remove the Obvious Allocations

The first changes kept the `StringBuilder` and removed objects that nobody needed:

* `AppendFormat` got overloads for [one](https://github.com/dailydevops/codebuilder/pull/600), [two and three](https://github.com/dailydevops/codebuilder/pull/638) arguments that need no array. A `FormattableString` is [formatted without a result string in between](https://github.com/dailydevops/codebuilder/pull/603).
* The XML documentation methods [lost the LINQ iterator](https://github.com/dailydevops/codebuilder/pull/604) and later, for arrays and `List<T>`, [the enumerator as well](https://github.com/dailydevops/codebuilder/pull/636).
* Spans and memory are [copied without a temporary string](https://github.com/dailydevops/codebuilder/pull/612) in the `netstandard2.0` build.
* Interpolated values are [formatted on the stack](https://github.com/dailydevops/codebuilder/pull/617) on .NET 8 and later. `Append(int)` and `Append(long)` [write their digits themselves](https://github.com/dailydevops/codebuilder/pull/640).
* `AppendInterpolated` became [available for .NET Standard](https://github.com/dailydevops/codebuilder/pull/644), and therefore for source generators.
* `EnterScope()` returns a [struct instead of an object](https://github.com/dailydevops/codebuilder/pull/641).

**What it brought:** the allocations of the measured calls went down, in most cases to zero. The time did not always follow. When interpolated values moved to the stack, an `int` no longer allocated 64 bytes, but a value with a format such as `{i:X8}` became slower: 76 instead of 63 ns on .NET 10 ([#617](https://github.com/dailydevops/codebuilder/pull/617)).

**What we learned:** fewer allocations and less time are two different goals. Both have to be measured.

## Step 2: One Contiguous Buffer

After step 1, every value still took a detour: format it somewhere, then hand it to the `StringBuilder`. The builder could not write directly into the memory of the `StringBuilder`.

So the `StringBuilder` was [replaced by a single `char[]`](https://github.com/dailydevops/codebuilder/pull/646). The array comes from `ArrayPool<char>.Shared`, the array pool of .NET: a place to borrow arrays and give them back, so that the next user does not need a new one. If the text no longer fits, the builder borrows an array of at least twice the size, copies the text and returns the old array. Arrays of 256 characters are the exception: the builder creates them itself and keeps one released array per thread for the next builder.

The new method `ToStringAndClear()` creates the string and gives the array back. A new builder that writes 200 lines this way allocated 16,880 instead of 50,040 bytes on .NET 10, compared with the state just before the change. The finished string accounts for nearly all of the rest. With `ToString()`, the array is not given back, and this gain is lost.

The change also had a price, and the pull request says so. On .NET Framework, writing whole lines did not become faster. `AppendFormat` even took about 1.5 to 1.6 times as long on .NET 10, because its result was now copied once more.

The speed came with the [next change](https://github.com/dailydevops/codebuilder/pull/650), which the new buffer made possible. Every append now does less:

* The last character is taken from the appended text where it is at hand, or from the array. Nothing is read back from a `StringBuilder`.
* The check for a due indentation is so small that the JIT compiler, which creates the machine code at runtime, puts it directly into the caller.
* A string is only compared with special strings such as `"{"` if its length matches.

A property line written with six appends dropped to a ratio of 0.64 on .NET 10 and 0.36 on .NET Framework 4.8, compared with the first version of the new buffer.

**What we learned:** the buffer itself was not the big gain in speed. It was the condition for all the following ones.

## Step 3: Format Directly into the Buffer

With an array of its own, the builder can let a value write itself into the free space behind the text. No string, no copy.

On .NET 8 and later, [interpolated values do exactly that](https://github.com/dailydevops/codebuilder/pull/654). An `int` in the middle of a line went from 36 to 17 ns on .NET 10, compared with formatting on the stack. The builder also uses what the compiler knows: the length of the fixed text and the number of values. From this, it estimates the length and usually grows once instead of several times.

There is a limit on purpose. Only basic framework types such as numbers, `Guid` and `DateTime` get access to the buffer. A custom type could use the same builder while it formats itself. The builder might then return the array to the pool while the value is still writing to it. Custom types are therefore formatted on the stack first and copied afterwards.

.NET Standard has no way to let a value write into existing memory. There, the builder does the work itself for the most common values in interpolated strings, [integers and aligned strings](https://github.com/dailydevops/codebuilder/pull/660). An `int` went from 112 to 0 bytes on .NET Framework 4.8, with a ratio of 0.38.

In all builds, `AppendFormat` also writes directly into the buffer if the format is simple: first for [strings](https://github.com/dailydevops/codebuilder/pull/656), later for [integers and alignment](https://github.com/dailydevops/codebuilder/pull/661). With a single string, this more than made up for the loss of step 2. If the text does not fit, the builder now [grows and continues](https://github.com/dailydevops/codebuilder/pull/676) instead of starting again in a separate `StringBuilder`.

[Nullable values](https://github.com/dailydevops/codebuilder/pull/691) such as `int?` followed last. They no longer allocate in the builds for .NET 8 and later, and allocate less in the others.

Everything else still takes the general path. `AppendFormat` with a `double`, for example, is still formatted in a separate `StringBuilder`, and it now pays for the check that sends it there: about 7 to 8 % compared with the state before the direct path ([#661](https://github.com/dailydevops/codebuilder/pull/661)).

**What we learned:** a fast path makes all other paths a little slower. It is only worth it for cases that are common.

## Step 4: Text with Several Lines

Generators often write templates with many lines. `Append` does not indent the lines inside a text, so callers had to split the text themselves. [`AppendLines` and `AppendText`](https://github.com/dailydevops/codebuilder/pull/652) do this now, also for interpolated strings.

The first version of the interpolated `AppendLines` was a surprise. A template with 15 lines no longer allocated 880 bytes, but took 1.45 times as long on .NET 10 as creating the string first and splitting it. When we [looked for the cause](https://github.com/dailydevops/codebuilder/pull/659), it was already gone: the JIT compiler had not put the indentation check into its caller, and step 2 had fixed that in the meantime. What was left to add was the length estimate from step 3.

The [next change](https://github.com/dailydevops/codebuilder/pull/663) cut out the small spans that were created for every line. A template then took 0.88 of the time on .NET Framework 4.8. This change also made the result independent of the order of the calls. .NET 10 uses dynamic PGO: the runtime watches the code while it runs and optimizes it for what it has seen. If the first texts have many short lines, the result can be worse for a different kind of text. The method that splits the lines is therefore compiled with full optimization from the start and without this knowledge.

The last question was how much space to reserve for a large text. The first answer was to count the lines, the current one is to estimate. The section about failed ideas explains why.

## Step 5: The Details of .NET Framework

On modern .NET, the JIT compiler knows `Span<T>` and creates very good code for it. On .NET Framework, a span is an ordinary struct from a NuGet package, and creating and slicing one costs noticeable time. In a method that runs for every append, this matters.

* A `char[]` is [copied through a pointer](https://github.com/dailydevops/codebuilder/pull/666) instead of a span: a ratio of 0.39 for 13 characters on .NET Framework 4.8, and no difference on .NET 10. The same works for a [part of an array](https://github.com/dailydevops/codebuilder/pull/682), with a smaller gain.
* A single tab as indentation is [stored directly](https://github.com/dailydevops/codebuilder/pull/675) instead of through `Span<char>.Fill`. A line with one tab took 0.49 of the time on .NET Framework 4.8.
* `Append(int)` and `Append(long)` [write directly into the buffer](https://github.com/dailydevops/codebuilder/pull/681) instead of the stack. This helped .NET 10 for short numbers as well.

Pointers mean unsafe code. It stays in a few small methods, and the free space is checked before every copy.

**What we learned:** there is no single best way for both runtimes. We looked for code that is clearly better on one and not worse on the other, and only fall back to separate code where the platform lacks a feature. The search for line breaks in XML documentation is one of these cases: `IndexOfAny` is fast on .NET 10 and slow on .NET Framework, so the `netstandard2.0` build [has its own loop](https://github.com/dailydevops/codebuilder/pull/708) and uses it only on .NET Framework, which it checks at run time.

## What Did Not Work

**A check in front of every line.** If the free space is too small, an indented line can make the buffer grow twice: for the indentation and again for the text. One check for both at the start of the line avoids this. But the second growth is rare and the check runs every time, and short lines became measurably slower on .NET 10. The check was [removed before the merge](https://github.com/dailydevops/codebuilder/pull/685).

**Counting the lines exactly.** For large text, `AppendLines` [counted the line breaks](https://github.com/dailydevops/codebuilder/pull/685) to reserve the exact space. This needed a hand-written vector loop for `netstandard2.0`, because on .NET Framework simple loops made ordinary text slower than not counting at all. Shortly afterwards, an [estimate](https://github.com/dailydevops/codebuilder/pull/690) replaced it: the length of the text plus a quarter per indentation level. For 8 MB of text this was 12 to 15 % faster on .NET 10, with less code. In return, the buffer can grow more than once, and .NET Framework 4.8 allocated 3 to 6 % more for 8 MB.

**A shortcut for long numbers.** The builder has to know the number of digits before it writes a number. A shortcut made numbers with more than ten digits faster and [short ones slightly slower](https://github.com/dailydevops/codebuilder/pull/681) in `AppendFormat` on .NET 10. In generated code, short numbers are the normal case. The [replacement](https://github.com/dailydevops/codebuilder/pull/684) counts four digits per step and returns early for a single digit. It removed the slowdown and also made `Append` with short numbers faster on .NET 10.

**Nicer syntax that boxes.** These two lines do the same:

```csharp
value is IFormattable formattable ? formattable.ToString(format, culture) : value?.ToString()
value is IFormattable ? ((IFormattable)value).ToString(format, culture) : value?.ToString()
```

If the type of `value` is a type parameter `T` and `T` is a value type, the first line boxes the value for the variable. On .NET 10, the JIT compiler can remove the box in the second line. In a [measurement with two `int` values](https://github.com/dailydevops/codebuilder/pull/644), the first line needed 112 bytes and the second 64. On .NET Framework it is the other way round: 176 against 224 bytes. We kept the second line, and handle `int`, `long` and strings before this code is reached.

**The fastest variant is not always the best.** When values began to write directly into the buffer, the first version had one branch per type. It was slightly ahead of the current version, which has a single list of allowed types, but the ranges of the measurements overlapped. We [kept the shorter code](https://github.com/dailydevops/codebuilder/pull/654).

## How the Steps Were Measured

Many of these changes save a few nanoseconds. A simple stopwatch around a loop cannot show that, because other programs, the clock speed and the JIT compiler change more than the code does. Most pull requests therefore use the same method:

* **Both versions run in one process and alternate** in small portions, so that a disturbance affects both.
* **CPU cycles of the thread** are compared in pairs. The median of these pairs is the ratio.
* **Several processes** are started, because each one may get different machine code and memory positions.
* **One fixed performance core** is used, because the test machine has fast and slow cores.
* **A control** compares the old version with an identical copy of itself.
* **Allocated bytes** are counted together with the time, on .NET 10 and .NET Framework 4.8.

The control is the most important part. It should show 1.00, but it did not always do so. In [one series](https://github.com/dailydevops/codebuilder/pull/682), the position of the assembly in the process alone changed short calls by up to 14 % on .NET Framework, although the code was identical. In [another one](https://github.com/dailydevops/codebuilder/pull/666), the control fell into two groups, about 17 % below and 18 % above 1.00. Without a control, both could have been reported as a gain or a loss.

A difference that is not larger than that of the control is not an improvement. This is also why several pull requests report "no gain" for one of the two runtimes. Most of the pull requests contain the complete test program.

## Use It Well

**Finish with `ToStringAndClear()`.** It gives the array back, and the next builder can use it. This is the most important hint in this document. With `ToString()` alone, the array is left to the garbage collector and the next builder needs a new one. Some texts then allocate more than in 1.3.0 on both runtimes (see [Result](#result)).

```csharp
var builder = new CSharpCodeBuilder(4096);
builder.AppendLine("// <auto-generated />");

var source = builder.ToStringAndClear();
```

**Set the initial capacity if you know the size roughly.** Without one, a builder starts with [room for 256 characters](https://github.com/dailydevops/codebuilder/pull/678). It at least doubles when it is full. Every growth copies the text. A sensible first value saves these copies.

**Use the methods for interpolated strings.** `Append($"...")` creates the complete string first. `AppendInterpolated`, `AppendLineInterpolated` and `AppendLines($"...")` write the parts directly. They need C# 10 or later.

```csharp
builder.AppendLine($"public {typeName} {memberName};"); // creates a temporary string
builder.AppendLineInterpolated($"public {typeName} {memberName};"); // writes directly
```

Strings, `int` and `long` without a format need no temporary string on any runtime. Other values, such as `{number:X8}`, a `Guid` or an `int?`, still need one in the .NET Standard builds.

**Use `AppendLines` for templates.** Every line gets the current indentation, also the lines inside a value.

```csharp
builder.AppendLines(
    $$"""
    public {{typeName}} {{memberName}}
    {
        get;
    }
    """
);
```

**Prefer `EnterScope()` to `Scope()`.** The output is the same, without an object per block. The result is a `ref struct` and cannot be used across `await` or `yield`; use `Scope()` there.

```csharp
using (builder.EnterScopeLine("public class Customer"))
{
    builder.AppendLine("public int Id { get; set; }");
}
```

**Use `CopyTo` if you do not need a string.** It copies the text into an array that you provide, for example to write it to a file or to process it again.

```csharp
var length = builder.Length;
var text = ArrayPool<char>.Shared.Rent(length);
builder.CopyTo(text);
writer.Write(text, 0, length);
ArrayPool<char>.Shared.Return(text);
```

**Reuse a builder with `Clear()`** if you write several files in a row. It keeps the array for the next text. Call `ToStringAndClear()` at the end; it also gives the array back if the builder is already empty.

## Limits

* **The text exists twice for a moment.** While the string is created, the array and the string are both in memory. While the buffer grows, the old and the new array are.
* **The current array is only given back with `ToStringAndClear()`.** `Clear()` keeps it, and `ToString()` does not touch it. Code that was written for 1.3.0 and still calls `ToString()` can therefore allocate more than before.
* **Only one array of 256 characters is kept per thread.** If several small builders are alive at the same time, for example nested ones, or if a builder is released on another thread than the one that creates the next one, `ToStringAndClear()` cannot always reuse an array, and a new one of 536 bytes is allocated.
* **XML documentation with long lines is slower than in 1.3.0 on .NET Framework,** because 1.3.0 did not search for line breaks, see [Result](#result).
* **The array is not overwritten when it is given back.** Its content stays in the memory of the process until the array is used again. Keep this in mind if the text contains something secret.
* **Very large text is not pooled on .NET Framework.** The pool there does not keep arrays with more than about one million characters, so they are allocated each time.
* **The .NET Standard builds allocate more than the builds for .NET 8 and later,** because values such as `Guid` or `double` cannot write directly into the buffer there.
