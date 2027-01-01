# Changes Since 1.3.0

A summary of what is new in version 2.0. To upgrade, read the [migration guide](migration-2.0.md). For measurements of 2.0 against 1.3.0, see [performance.md](performance.md). The numbers in the linked pull requests compare a change with the state directly before it and cannot be added up.

## New API

| API | Pull request |
|---|---|
| `AppendLines`, `AppendText`, also for interpolated strings | [#652](https://github.com/dailydevops/codebuilder/pull/652), [#754](https://github.com/dailydevops/codebuilder/pull/754) |
| `AppendInterpolatedIf`, `AppendLineInterpolatedIf` | [#754](https://github.com/dailydevops/codebuilder/pull/754) |
| `AppendInterpolated` in the .NET Standard builds | [#644](https://github.com/dailydevops/codebuilder/pull/644) |
| `EnterScope`, `EnterScopeLine` | [#641](https://github.com/dailydevops/codebuilder/pull/641) |
| `Append(int)`, `Append(long)` | [#640](https://github.com/dailydevops/codebuilder/pull/640) |
| `ToStringAndClear`, `CopyTo`, `Insert`, `ToString(int, int)` | [#646](https://github.com/dailydevops/codebuilder/pull/646), [#648](https://github.com/dailydevops/codebuilder/pull/648), [#655](https://github.com/dailydevops/codebuilder/pull/655) |
| `NewLine` | [#620](https://github.com/dailydevops/codebuilder/pull/620) |
| `AppendLine` and `AppendLineIf` for a part of a string | [#610](https://github.com/dailydevops/codebuilder/pull/610) |
| `AppendFormat` and `AppendLineFormat` overloads | [#600](https://github.com/dailydevops/codebuilder/pull/600), [#638](https://github.com/dailydevops/codebuilder/pull/638), [#754](https://github.com/dailydevops/codebuilder/pull/754) |

## Performance

The `StringBuilder` inside the builder was replaced by one `char[]` that is reused ([#646](https://github.com/dailydevops/codebuilder/pull/646)). Values are formatted directly into it where possible, allocations for arguments, iterators, boxing and temporary strings were removed, and the paths that run for every append were shortened, mainly for .NET Framework. [performance.md](performance.md) tells the steps in order.

## Fixes

* **Generated code:** closing braces on their own line, no double line breaks after braces, indentation after text that ends with a line break, no indentation for empty appends ([#598](https://github.com/dailydevops/codebuilder/pull/598), [#609](https://github.com/dailydevops/codebuilder/pull/609), [#614](https://github.com/dailydevops/codebuilder/pull/614), [#618](https://github.com/dailydevops/codebuilder/pull/618), [#756](https://github.com/dailydevops/codebuilder/pull/756)).
* **Culture and format:** invariant culture for interpolated values, alignment of `null`, formats for nullable and `object` values, `AppendFormat($"...")` no longer parses the finished text ([#599](https://github.com/dailydevops/codebuilder/pull/599), [#605](https://github.com/dailydevops/codebuilder/pull/605), [#645](https://github.com/dailydevops/codebuilder/pull/645), [#741](https://github.com/dailydevops/codebuilder/pull/741)).
* **XML documentation:** text stays inside the comment; `cref` of generic and nested exception types ([#601](https://github.com/dailydevops/codebuilder/pull/601), [#606](https://github.com/dailydevops/codebuilder/pull/606), [#756](https://github.com/dailydevops/codebuilder/pull/756)).
* **Failed calls:** arguments are checked first, and a failing `AppendFormat` leaves nothing behind ([#607](https://github.com/dailydevops/codebuilder/pull/607), [#615](https://github.com/dailydevops/codebuilder/pull/615), [#616](https://github.com/dailydevops/codebuilder/pull/616)).
* **Scopes:** disposing twice writes one brace ([#597](https://github.com/dailydevops/codebuilder/pull/597)).
* **Safety:** a builder that is wrongly shared between threads can no longer write outside its array. It is still not thread-safe ([#745](https://github.com/dailydevops/codebuilder/pull/745)).
* **Source generators on .NET Framework compilers:** `System.Memory` 4.5.5 ([#742](https://github.com/dailydevops/codebuilder/pull/742)).
* **Package:** Source Link works again, and `pack` fails if a public member of 1.3.0 is missing ([#749](https://github.com/dailydevops/codebuilder/pull/749), [#753](https://github.com/dailydevops/codebuilder/pull/753)).

## Tried and rejected

| Idea | Why not |
|---|---|
| Check the space for indentation and text before every line | Short lines became slower on .NET 10 ([#685](https://github.com/dailydevops/codebuilder/pull/685)) |
| Count the lines of a large text to reserve the exact space | Replaced by a simpler estimate ([#690](https://github.com/dailydevops/codebuilder/pull/690)); exact counting was about 8 % slower for 2,000 to 34,000 characters on .NET 10 ([#739](https://github.com/dailydevops/codebuilder/pull/739)) |
| `NoInlining` for `AppendLine(string)` | Smaller calling code and faster first calls, but `AppendLine("")` and `AppendLine("x")` up to 2.67 times slower ([#715](https://github.com/dailydevops/codebuilder/issues/715), numbers in [#755](https://github.com/dailydevops/codebuilder/pull/755)) |
| Give the array back in `ToString()` | Concurrent calls then returned text of other builders ([#698](https://github.com/dailydevops/codebuilder/issues/698)) |
| A fast path for one-line text in `AppendText` | Faster for one line, up to 1.69 times slower for two lines of 80 characters ([#748](https://github.com/dailydevops/codebuilder/issues/748)) |
| One cached `StringBuilder` per thread for general formats | A reused builder became about 9 % slower on .NET Framework ([#760](https://github.com/dailydevops/codebuilder/pull/760)) |
| Check `Append(char, int)` for the maximum length before the indentation | `Append('x', 1)` became about 40 % slower on .NET Framework ([#756](https://github.com/dailydevops/codebuilder/pull/756)) |

## Known regressions, trade-offs and limits

* **`ToString()` can allocate more than in 1.3.0,** because the array of the builder is not given back. Use `ToStringAndClear()`.
* **Where 2.0 is slower than 1.3.0** is shown in [performance.md](performance.md#result).
* **`AppendText` and `AppendLines` with short values** became about 6 to 10 % (3 to 6 cycles per call) slower during development, mostly on .NET 10, and this was accepted ([#748](https://github.com/dailydevops/codebuilder/issues/748)). These methods do not exist in 1.3.0.
* **Values with a format in interpolated strings,** such as `{number:X8}`, still need a temporary string in the .NET Standard builds.
* **`Append(char, int)` beyond the maximum length** of about 2 billion characters leaves the indentation behind and names the parameter `count`.

More limits are listed in [performance.md](performance.md#limits).
