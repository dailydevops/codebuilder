# Migrating from 1.3.0 to 2.0

Version 2.0 keeps every public member of 1.3.0. Most projects only have to rebuild. Check the generated code afterwards, for example with your snapshot tests: some calls write different text than before.

1. Update the package reference.
2. Rebuild. Fix the [compiler errors](#source-compatibility), if there are any.
3. Compare the generated files with [the changed output](#behavior-changes).
4. Replace `ToString()` with `ToStringAndClear()` where the text is complete. This is not required, but without it some generators [allocate more than with 1.3.0](performance.md#result).

## Binary compatibility

Code that was compiled against 1.3.0 finds all members it uses:

* Package validation compares the 2.0 package with 1.3.0 for every target framework and reports no removed member.
* A program compiled against 1.3.0 ran on .NET 10 with the 2.0 assembly put in place of the old one, without a missing member or type.

Two things to know:

* **Behavior changes apply without rebuilding.** Overload choices do not: a compiled `AppendFormat($"...")` still calls the overload it called before, and formats with the current culture until you rebuild.
* **Do not just copy the DLL on .NET Framework.** The `netstandard2.0` build now requires `System.Memory` 4.5.5 instead of 4.6.3, and its dependencies changed with it. Rebuild, so that the binding redirects match. In our test, the copied DLL failed with a `FileLoadException` for `System.Buffers`.

## Source compatibility

These calls compiled with 1.3.0 and no longer do. Checked with the compiler of the .NET 10 SDK and `LangVersion` 12 and 14.

| Call | C# version | Error | Change to |
|---|---|---|---|
| `AppendFormat($"x{span}")`, `AppendLineFormat($"x{span}")` with a span or another `ref struct` value | 13 or later | CS0029 | `AppendInterpolated($"x{span}")`, `AppendLineInterpolated($"x{span}")` |
| `AppendLine(null, 0, 0)`, `AppendLineIf(condition, null, 0, 0)` | all | CS0121 | Cast the `null`, for example `(string?)null` |
| `Append(value)`, `AppendLine(value)`, `AppendIf(...)`, `AppendLineIf(...)` with a type that converts implicitly to both `string` and `int` | 12 and earlier | CS0121 | Cast to `string` |

Rare cases:

* A direct call of `CSharpInterpolatedStringHandler.AppendFormatted(value, default)` with a value that is not `IFormattable` is now ambiguous. The compiler never creates this call for an interpolated string.
* A class derived from `CSharpCodeBuilder` that declares a member with the name of a new one, such as `Insert` or `AppendLines`, now hides it and gets warning CS0108.

`AppendFormat(null)` and `AppendFormat(default)` did not compile with 1.3.0 (CS0121). With C# 13 or later they now do and append nothing.

## Behavior changes

All of these were reproduced by running the same calls against 1.3.0 and 2.0 on .NET 10 and .NET Framework 4.8.

### Braces and brackets

| Calls | 1.3.0 | 2.0 |
|---|---|---|
| `Append("m").Append('}')`, also `Scope()` after text without a line break | `m}` | `m` and `}` on two lines |
| `AppendLine("{")`, `AppendLine('}')`, `AppendLineIf` with `[` or `]` | brace, then an empty line | brace only |

### Line breaks and indentation

| Situation | 1.3.0 | 2.0 |
|---|---|---|
| Text that ends with a line break (`string`, span, array, memory, pointer, format, interpolation, repeated `'\n'`) | the next append is not indented | the next append is indented |
| Append of nothing at the start of a line, such as `Append('a', 0)` or a format with an empty result | writes the indentation | writes nothing |

Text with several lines is still not changed. Use the new `AppendLines` or `AppendText` to indent every line.

### Culture and format

| Call | 1.3.0 | 2.0 |
|---|---|---|
| `AppendInterpolated($"{1.5}")` | current culture (`1,5` on a German system) | invariant culture (`1.5`) |
| `AppendInterpolated($"[{value,3}]")` with `null` | `[]` | `[` three spaces `]` |
| `AppendFormat($"{1.5}")`, C# 13 or later, after rebuilding | current culture; braces in values are read as format items and can throw | invariant culture; values are written unchanged |

To keep the current culture, format the text yourself: `builder.Append(((FormattableString)$"{value}").ToString(CultureInfo.CurrentCulture))`.

### XML documentation

| Input | 1.3.0 | 2.0 |
|---|---|---|
| Text with `\n`, `\r\n` or `\r` | the further lines are not comments | every line starts with `///` |
| Text that is exactly `{`, `}`, `[` or `]` | treated as code | written inside the comment |
| U+0085, U+2028, U+2029 | written unchanged, which ends the comment | replaced with a space |
| `AppendXmlDocException<T>` with a generic or nested type | ``cref="Name`1"``, `cref="Inner"` | `cref="Name{T}"`, `cref="Outer.Inner"` |

### Errors

| Situation | 1.3.0 | 2.0 |
|---|---|---|
| A call that throws, such as an invalid format or range | can leave indentation or a part of the text behind | the builder is unchanged |
| Start index or count outside an **empty** `string`, array or memory | ignored | `ArgumentOutOfRangeException` |
| Disposing a scope from `Scope()` twice | writes a second closing brace | second call does nothing |
| `ParamName` of some `ArgumentOutOfRangeException`s | for example `capacity` (constructor), `startIndex` | for example `initialCapacity`, `count` |

The interpolated string methods write the parts while the string is evaluated. If a value throws, the parts before it stay in the builder.

### Capacity and memory

| | 1.3.0 | 2.0 |
|---|---|---|
| `Capacity` of a new builder | 16 | 256 |
| `new CSharpCodeBuilder(100)`, `new CSharpCodeBuilder(1000)` | 100, 1000 | at least as large: 128, 1024 |

`Capacity` is the size of the array that the builder holds. Do not rely on an exact value.

## New API

Nothing has to change to use 2.0. These members are new:

* `AppendLines`, `AppendText` for text with several lines
* `AppendInterpolatedIf`, `AppendLineInterpolatedIf`
* `AppendInterpolated`, `AppendLineInterpolated` in the .NET Standard builds, so also for source generators
* `EnterScope`, `EnterScopeLine`
* `ToStringAndClear`, `ToString(int, int)`, `CopyTo(char[])`, `Insert(int, string)`, `NewLine`
* `Append(int)`, `Append(long)` and their `AppendLine`, `AppendIf`, `AppendLineIf` forms; `AppendLine(string, int, int)`, `AppendLineIf(bool, string, int, int)`
* `AppendFormat` and `AppendLineFormat` with two and three arguments without an array, and with `CompositeFormat` (.NET 8 and later)

See [Structuring Code Generators for Performance](structuring-generators.md) for examples.
