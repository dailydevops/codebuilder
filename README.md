# NetEvolve.CodeBuilder

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/dailydevops/codebuilder/blob/main/LICENSE)
[![NuGet](https://img.shields.io/nuget/v/NetEvolve.CodeBuilder.svg)](https://www.nuget.org/packages/NetEvolve.CodeBuilder/)

**NetEvolve.CodeBuilder** builds C# code as text and takes care of indentation, line breaks and braces. It is made for source generators and other tools that write code.

## 🎯 Overview

`CSharpCodeBuilder` works like a `StringBuilder` that knows the structure of C# code. Scopes write the braces and indent the content, `AppendLineInterpolated($"...")` writes values directly into the builder, and `AppendLines($"...")` puts a whole template at the current indentation.

## 🚀 Features

### Automatic Indentation Management
- Scopes with `EnterScope()` and `EnterScopeLine()` that open and close a block
- Indentation that follows single braces (`{`, `}`) and brackets (`[`, `]`)
- Four spaces or a tab per level

### Interpolated Strings and Templates
- `AppendInterpolated()` and `AppendLineInterpolated()` for a single line
- `AppendLines()` and `AppendText()` for text with several lines, such as raw string literals

### Conditional Code Generation
- `AppendIf()` and `AppendLineIf()` for optional parts without `if` blocks
- `AppendInterpolatedIf()` and `AppendLineInterpolatedIf()` for optional interpolated strings

### Culture-Aware Formatting
- Invariant culture by default, so that the output does not depend on the machine
- `AppendFormat()` and `AppendLineFormat()` with `IFormatProvider` for formats that are only known at run time

### XML Documentation Support
- Methods for `summary`, `param`, `returns`, `exception` and other elements
- Every line of the text gets the `///` prefix and the current indentation

## 📦 Installation

### .NET CLI

```bash
dotnet add package NetEvolve.CodeBuilder
```

### Package Manager Console

```powershell
Install-Package NetEvolve.CodeBuilder
```

### PackageReference

Replace `x.y.z` with the version that you want to use.

```xml
<PackageReference Include="NetEvolve.CodeBuilder" Version="x.y.z" />
```

## 🛠️ Requirements

- **.NET 8, 9, 10 and 11, and .NET Standard 2.1**: no additional dependencies
- **.NET Standard 2.0**: depends on the `System.Memory` package. Source generators and projects for .NET Framework use this build.
- **C# 10 or later** for the methods that take an interpolated string. The examples with raw string literals (`"""`) need C# 11.

## 📖 Usage

All code building functionality is available through the `CSharpCodeBuilder` class in the `NetEvolve.CodeBuilder` namespace. A builder is not thread-safe.

```csharp
using NetEvolve.CodeBuilder;
```

### Basic Usage

#### Creating a Builder

```csharp
// Default constructor
var builder = new CSharpCodeBuilder();

// With room for at least 4,096 characters, if you know the size roughly
var largeBuilder = new CSharpCodeBuilder(4096);
```

#### Simple Code Generation

```csharp
var builder = new CSharpCodeBuilder();

using (builder.EnterScopeLine("public class HelloWorld"))
{
    using (builder.EnterScopeLine("public void SayHello()"))
    {
        builder.AppendLine("Console.WriteLine(\"Hello, World!\");");
    }
}

var code = builder.ToStringAndClear();
```

**Output:**
```csharp
public class HelloWorld
{
    public void SayHello()
    {
        Console.WriteLine("Hello, World!");
    }
}
```

`ToStringAndClear()` returns the text and gives the memory of the builder back for reuse. Use `ToString()` if you want to continue with the same text.

#### Working with Indentation

Scopes are not the only way. A single brace or bracket ends the line and changes the indentation, so that calls can be chained:

```csharp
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
```

**Output:**
```csharp
namespace MyNamespace
{
    public class MyClass
    {
        private int _field;

        public int Property { get; set; }
    }
}
```

#### Using Tabs Instead of Spaces

```csharp
var builder = new CSharpCodeBuilder();
builder.UseTabs = true; // One tab per level instead of four spaces
```

#### Using a Fixed Line Terminator

```csharp
var builder = new CSharpCodeBuilder();
builder.NewLine = "\n"; // Same output on every operating system, default is Environment.NewLine
```

Supported values are `"\n"`, `"\r\n"` and `"\r"`. Line breaks inside longer appended text are not changed, except by `AppendLines` and `AppendText`.

A text that ends with a line break indents the next append. If you build a multi-line string literal of the generated code from several appends, it therefore gets additional spaces. Write such a literal with one `AppendInterpolated` call.

### Advanced Features

#### Interpolated Strings

```csharp
var builder = new CSharpCodeBuilder();
var typeName = "string";
var maxLength = 50;

builder
    .AppendLineInterpolated($"public const int MaxLength = {maxLength};")
    .AppendInterpolated($"public {typeName} Name {{ get; set; }}")
    .AppendLine(" = \"\";");

var code = builder.ToStringAndClear();
```

**Output:**
```csharp
public const int MaxLength = 50;
public string Name { get; set; } = "";
```

Prefer these methods to `Append($"...")`, which creates the complete string first and formats the values with the current culture.

#### Multi-Line Text

`AppendLines` and `AppendText` write every line with the current indentation, also lines inside values. A raw string literal can be placed at any level. The interpolated text is written directly to the builder, without a temporary string for the whole text.

```csharp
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
```

**Output:**
```csharp
namespace MyNamespace
{
    public sealed class CustomerId
    {
        private readonly Guid _value;

        public Guid Value => _value;
    }
}
```

- The text is split at `\n` and `\r\n`. Line breaks are written as `NewLine`, empty lines stay empty.
- `AppendLines` always writes a line terminator after the last line. `null` and an empty text write the line terminator only. `AppendText` writes nothing for an empty text.
- In the middle of a line, the first line of the text continues that line.
- Braces do not change the indentation level.
- Lines inside a multi-line string literal of the text are indented and get `NewLine` too, which changes the value of a verbatim literal. Write such a literal with one `AppendInterpolated` call.
- A single `\r`, U+0085, U+2028 and U+2029 end a line in C#, but `AppendLines` and `AppendText` do not split there. Inside a raw string literal, the compiler can then report CS8999.

#### Conditional Code Generation

```csharp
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
```

**Output:**
```csharp
// This is a dynamically generated class
public class MyClass
{
    // Class implementation here
}
```

#### Conditional Interpolated Strings

`AppendIf(condition, $"...")` builds the string before the condition is checked, and formats the values with the current culture. `AppendInterpolatedIf` and `AppendLineInterpolatedIf` evaluate the values only if the condition is `true`:

```csharp
var builder = new CSharpCodeBuilder();
var baseType = "IDisposable";
var isDerived = true;

builder
    .AppendInterpolated($"class MyClass")
    .AppendInterpolatedIf(isDerived, $" : {baseType}")
    .AppendLine();

var code = builder.ToStringAndClear();
```

**Output:**
```csharp
class MyClass : IDisposable
```

#### Format Support

If the format is known at compile time, use `AppendInterpolated`. `AppendFormat` is for formats that are only known at run time, or that need a certain culture:

```csharp
var builder = new CSharpCodeBuilder();
var format = "public {0} {1} {{ get; }}"; // For example from a configuration file

builder
    .AppendLineFormat(format, "string", "Name")
    .AppendLineFormat(new CultureInfo("de-DE"), "// Price: {0:N2}", 1234.5m);

var code = builder.ToStringAndClear();
```

**Output:**
```csharp
public string Name { get; }
// Price: 1.234,50
```

`AppendFormat` writes items like `{0}` and `{0,-10}` with strings, `int` or `long` directly into the builder. Format specifiers like `{0:X8}` and other argument types go through a separate buffer.

With C# 13 or later, `AppendFormat($"...")` and `AppendLineFormat($"...")` take the `FormattableString` overload, which formats with the invariant culture. Older compilers treat the finished text as a format string, unless you cast it to `FormattableString`.

Do not pass an interpolated string together with a format provider, as in `AppendFormat(provider, $"...")`. The compiler formats it with the current culture, not with `provider`, and the finished text is then parsed as a format string, so braces in a value are read as format items. Omit the provider, which formats with the invariant culture (C# 13 or later), or cast to `FormattableString`, format it yourself and pass the result to `Append`: `builder.Append(((FormattableString)$"...").ToString(provider))`.

#### XML Documentation Generation

```csharp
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
```

**Output:**
```csharp
/// <summary>
/// Calculates the sum of two numbers.
/// </summary>
/// <param name="a">The first number to add.</param>
/// <param name="b">The second number to add.</param>
/// <returns>The sum of the two numbers.</returns>
public int Add(int a, int b)
{
    return a + b;
}
```

The text is not XML-escaped. Escape characters such as `<` and `&` yourself if they are not meant as markup.

#### Memory-Efficient Operations

`ReadOnlyMemory<char>`, `ReadOnlySpan<char>`, `char[]` and `char*` can be appended as well, for example to copy a part of an existing text without creating a substring:

```csharp
var builder = new CSharpCodeBuilder();
var source = "string GetValue(int index)";

builder.Append("public string ").Append(source.AsSpan(7, 8)).AppendLine("();");

var code = builder.ToStringAndClear();
```

**Output:**
```csharp
public string GetValue();
```

#### Capacity Management

A builder can be used for several texts. `Clear()` keeps the memory for the next one:

```csharp
var builder = new CSharpCodeBuilder(1024);

builder.AppendLine("// First file");
var first = builder.ToString();

builder.Clear().EnsureCapacity(4096); // The next text is larger

builder.AppendLine("// Second file");
var second = builder.ToStringAndClear(); // Last text: give the memory back
```

Call `Clear()` and `ToStringAndClear()` only when all scopes are closed. Inside an open scope, the generated code is unbalanced.

## ⚡ Performance

The builder writes into one array, which it reuses: an array of 256 characters is kept per thread, larger ones come from the shared array pool of .NET. Measured examples:

- **Large file** (about 525,000 characters): 20 % less time than version 1.3.0 on .NET Framework 4.8 and less time on .NET 10 as well, but 1.49 times the allocated memory if it ends with `ToString()`.
- **Text with several lines:** `AppendLines($"...")` takes 72 % less time on .NET 10 and on .NET Framework 4.8 than splitting the text and calling `AppendLine` for every line.
Not every case is faster than before: [From a StringBuilder Wrapper to a Low-Allocation Builder](https://github.com/dailydevops/codebuilder/blob/main/docs/performance.md) has all results, explains how they were measured and describes the limits.

To get the most out of it:

- **Finish with `ToStringAndClear()`**, so that the next builder can reuse the array and needs no new one. On .NET Framework, the shared pool keeps arrays of up to 1,048,576 characters; a builder that needs a larger one allocates it every time.
- **Set the initial capacity** if you know the size roughly. The default is room for 256 characters, and every growth copies the text.
- **Use `AppendInterpolated`, `AppendLineInterpolated` and `AppendLines($"...")`** instead of `Append($"...")`. Strings and integers without a format need no temporary string on any runtime, also as nullable values such as `int?`. Other values, such as `{number:X8}`, a `Guid` or a `double`, still need one in the .NET Standard builds.
- **Prefer `EnterScope()` to `Scope()`**, which allocates an object per block.

[Structuring Code Generators for Performance](https://github.com/dailydevops/codebuilder/blob/main/docs/structuring-generators.md) shows complete examples for writing whole files.

## 🏗️ Real-World Examples

### Class Generation

```csharp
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
```

**Output** of `GenerateClass("Customer", ("Guid", "Id"), ("string", "Name"))`:
```csharp
using System;

/// <summary>
/// Represents a Customer entity.
/// </summary>
public class Customer
{
    public Guid Id { get; set; }
    public string Name { get; set; }
}
```

### Method Generation with Conditions

```csharp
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
```

**Output** of `GenerateMethod("Save", true, true, ("string", "path"), ("bool", "overwrite"))`:
```csharp
/// <summary>
/// Executes the Save operation.
/// </summary>
public async Task Save(string path, bool overwrite)
{
    await Task.CompletedTask;
    // Implementation here
}
```

## 🧩 Use in a Source Generator

A generator has to bring its dependencies itself. Add the DLL to your analyzer package, next to the generator:

```xml
<ItemGroup>
  <PackageReference Include="NetEvolve.CodeBuilder" Version="x.y.z" PrivateAssets="all" GeneratePathProperty="true" />
  <None
    Include="$(PkgNetEvolve_CodeBuilder)\lib\netstandard2.0\NetEvolve.CodeBuilder.dll"
    Pack="true"
    PackagePath="analyzers/dotnet/cs"
    Visible="false"
  />
</ItemGroup>
```

The .NET Framework compiler, for example in Visual Studio and `MSBuild.exe`, loads only one `NetEvolve.CodeBuilder` assembly for all generators. If two generators ship different versions, the one that needs the newer version can fail with the warning CS8784 or CS8785 and generate no code. Use the latest version.

## 🔄 Upgrading from 1.3.0

Version 2.0 keeps every public member of 1.3.0, but some calls write different code, and a few no longer compile.

- [Migration guide](https://github.com/dailydevops/codebuilder/blob/main/docs/migration-2.0.md): what to check and change
- [Changes since 1.3.0](https://github.com/dailydevops/codebuilder/blob/main/docs/changes-since-1.3.0.md): new API, fixes and known regressions

## 📚 API Reference

### Constructors

| Constructor | Description |
|-------------|-------------|
| `CSharpCodeBuilder()` | Creates a builder with room for 256 characters |
| `CSharpCodeBuilder(int)` | Creates a builder with at least the specified capacity |

### Core Methods

| Method | Description |
|--------|-------------|
| `Append(string)` | Appends a string to the builder |
| `Append(string, int, int)` | Appends a substring starting at specified index with specified count |
| `Append(bool)` | Appends `true` or `false` |
| `Append(char)` | Appends a character to the builder |
| `Append(char, int)` | Appends a character repeated the specified number of times |
| `Append(int)` / `Append(long)` | Appends the decimal digits of an integer, independent of the culture |
| `Append(char[])` | Appends a character array to the builder |
| `Append(char[], int, int)` | Appends a subset of a character array |
| `Append(ReadOnlyMemory<char>)` | Appends read-only memory of characters |
| `Append(ReadOnlyMemory<char>, int, int)` | Appends subset of read-only memory |
| `Append(ReadOnlySpan<char>)` | Appends a read-only span of characters |
| `Append(ReadOnlySpan<char>, int, int)` | Appends subset of a read-only span |
| `Append(char*, int)` | Appends characters from unsafe pointer (unsafe context required) |
| `AppendLine()` | Appends a line terminator |
| `AppendLine(string)` | Appends a string followed by a line terminator |
| `AppendLine(string, int, int)` | Appends a subset of a string followed by a line terminator |
| `AppendLine(bool)` | Appends a Boolean value followed by a line terminator |
| `AppendLine(char)` | Appends a character followed by a line terminator |
| `AppendLine(char, int)` | Appends a repeated character followed by a line terminator |
| `AppendLine(int)` / `AppendLine(long)` | Appends an integer followed by a line terminator |
| `AppendLine(char[])` | Appends a character array followed by a line terminator |
| `AppendLine(char[], int, int)` | Appends a subset of character array followed by a line terminator |
| `AppendLine(ReadOnlyMemory<char>)` | Appends read-only memory followed by a line terminator |
| `AppendLine(ReadOnlyMemory<char>, int, int)` | Appends subset of read-only memory followed by a line terminator |
| `AppendLine(ReadOnlySpan<char>)` | Appends a read-only span followed by a line terminator |
| `AppendLine(ReadOnlySpan<char>, int, int)` | Appends subset of a read-only span followed by a line terminator |
| `AppendLine(char*, int)` | Appends unsafe pointer characters followed by a line terminator |
| `AppendLines(string)` | Appends a text with several lines, each with the current indentation, followed by a line terminator |
| `AppendText(string)` | Like `AppendLines(string)`, but leaves the last line open |
| `Insert(int, string)` | Inserts a string unchanged at the specified position, for example a header in front of the content |
| `Clear()` | Removes all content and resets the indentation; the capacity is kept |
| `EnsureCapacity(int)` | Ensures the builder has at least the specified capacity |
| `CopyTo(char[])` | Copies the content to an existing array without creating a string, for example for a second pass over the text |
| `ToString()` | Returns the built string |
| `ToString(int, int)` | Returns a part of the built string, for example without the last line break |
| `ToStringAndClear()` | Returns the built string, clears the builder and gives its memory back for reuse |

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Capacity` | `int` | Gets the current capacity of the internal buffer |
| `Length` | `int` | Gets the current length of the content |
| `NewLine` | `string` | Gets or sets the line terminator that the builder writes |
| `UseTabs` | `bool` | Gets or sets whether to use tabs instead of spaces for indentation |

### Conditional Methods

| Method | Description |
|--------|-------------|
| `AppendIf(bool, string)` | Conditionally appends a string |
| `AppendIf(bool, string, int, int)` | Conditionally appends a substring |
| `AppendIf(bool, bool)` | Conditionally appends a Boolean value |
| `AppendIf(bool, char)` | Conditionally appends a character |
| `AppendIf(bool, char, int)` | Conditionally appends a repeated character |
| `AppendIf(bool, int)` / `AppendIf(bool, long)` | Conditionally appends an integer |
| `AppendIf(bool, char[])` | Conditionally appends a character array |
| `AppendIf(bool, char[], int, int)` | Conditionally appends a subset of character array |
| `AppendIf(bool, ReadOnlyMemory<char>)` | Conditionally appends read-only memory |
| `AppendIf(bool, ReadOnlyMemory<char>, int, int)` | Conditionally appends subset of read-only memory |
| `AppendIf(bool, ReadOnlySpan<char>)` | Conditionally appends a read-only span |
| `AppendIf(bool, ReadOnlySpan<char>, int, int)` | Conditionally appends subset of a read-only span |
| `AppendIf(bool, char*, int)` | Conditionally appends unsafe pointer characters |
| `AppendLineIf(bool)` | Conditionally appends a line terminator |
| `AppendLineIf(bool, string)` | Conditionally appends a string with line terminator |
| `AppendLineIf(bool, string, int, int)` | Conditionally appends a subset of a string with line terminator |
| `AppendLineIf(bool, bool)` | Conditionally appends a Boolean value with line terminator |
| `AppendLineIf(bool, char)` | Conditionally appends a character with line terminator |
| `AppendLineIf(bool, char, int)` | Conditionally appends a repeated character with line terminator |
| `AppendLineIf(bool, int)` / `AppendLineIf(bool, long)` | Conditionally appends an integer with line terminator |
| `AppendLineIf(bool, char[])` | Conditionally appends a character array with line terminator |
| `AppendLineIf(bool, char[], int, int)` | Conditionally appends a subset of character array with line terminator |
| `AppendLineIf(bool, ReadOnlyMemory<char>)` | Conditionally appends read-only memory with line terminator |
| `AppendLineIf(bool, ReadOnlyMemory<char>, int, int)` | Conditionally appends subset of read-only memory with line terminator |
| `AppendLineIf(bool, ReadOnlySpan<char>)` | Conditionally appends a read-only span with line terminator |
| `AppendLineIf(bool, ReadOnlySpan<char>, int, int)` | Conditionally appends subset of a read-only span with line terminator |
| `AppendLineIf(bool, char*, int)` | Conditionally appends unsafe pointer characters with line terminator |

### Format Methods

| Method | Description |
|--------|-------------|
| `AppendFormat(string, object)` | Appends formatted string with single argument |
| `AppendFormat(string, object, object)` | Appends formatted string with two arguments |
| `AppendFormat(string, object, object, object)` | Appends formatted string with three arguments |
| `AppendFormat(string, params object[])` | Appends formatted string with multiple arguments |
| `AppendFormat(IFormatProvider, string, object)` | Appends formatted string with single argument and format provider |
| `AppendFormat(IFormatProvider, string, object, object)` | Appends formatted string with two arguments and format provider |
| `AppendFormat(IFormatProvider, string, object, object, object)` | Appends formatted string with three arguments and format provider |
| `AppendFormat(IFormatProvider, string, params object[])` | Appends formatted string with multiple arguments and format provider |
| `AppendFormat<TArg0>(IFormatProvider, CompositeFormat, TArg0)` | .NET 8 and later: appends a parsed format; also with two and three arguments |
| `AppendFormat(IFormatProvider, CompositeFormat, params object[])` | .NET 8 and later: appends a parsed format with multiple arguments |
| `AppendFormat(FormattableString)` | Appends a formattable string |
| `AppendLineFormat(string, object)` | Appends formatted string with single argument followed by a line terminator |
| `AppendLineFormat(string, object, object)` | Appends formatted string with two arguments followed by a line terminator |
| `AppendLineFormat(string, object, object, object)` | Appends formatted string with three arguments followed by a line terminator |
| `AppendLineFormat(string, params object[])` | Appends formatted string with multiple arguments followed by a line terminator |
| `AppendLineFormat(IFormatProvider, string, object)` | Appends formatted string with single argument and format provider followed by a line terminator |
| `AppendLineFormat(IFormatProvider, string, object, object)` | Appends formatted string with two arguments and format provider followed by a line terminator |
| `AppendLineFormat(IFormatProvider, string, object, object, object)` | Appends formatted string with three arguments and format provider followed by a line terminator |
| `AppendLineFormat(IFormatProvider, string, params object[])` | Appends formatted string with format provider followed by a line terminator |
| `AppendLineFormat<TArg0>(IFormatProvider, CompositeFormat, TArg0)` | .NET 8 and later: appends a parsed format followed by a line terminator; also with two and three arguments |
| `AppendLineFormat(IFormatProvider, CompositeFormat, params object[])` | .NET 8 and later: appends a parsed format with multiple arguments followed by a line terminator |
| `AppendLineFormat(FormattableString)` | Appends a formattable string followed by a line terminator |

Overloads without an `IFormatProvider` use the invariant culture.

### Interpolated String Methods

Available on all target frameworks, with C# 10 or later. Set `LangVersion` in projects that target .NET Standard or .NET Framework.

| Method | Description |
|--------|-------------|
| `AppendInterpolated($"...")` | Appends an interpolated string directly to the builder |
| `AppendLineInterpolated($"...")` | Appends an interpolated string followed by a line terminator |
| `AppendLines($"...")` | Appends an interpolated string with several lines, each with the current indentation, followed by a line terminator |
| `AppendText($"...")` | Like `AppendLines($"...")`, but leaves the last line open |
| `AppendInterpolatedIf(bool, $"...")` | Like `AppendInterpolated`, only if the condition is `true`; otherwise the values are not evaluated |
| `AppendLineInterpolatedIf(bool, $"...")` | Like `AppendLineInterpolated`, only if the condition is `true` |

Values are formatted with the invariant culture.

### XML Documentation Methods

| Method | Description |
|--------|-------------|
| `AppendXmlDoc(string)` | Appends a single-line XML documentation comment |
| `AppendXmlDocSummary(string)` | Appends an XML summary element |
| `AppendXmlDocSummary(IEnumerable<string>)` | Appends an XML summary element with multiple lines |
| `AppendXmlDocParam(string, string)` | Appends an XML param element |
| `AppendXmlDocParams(IEnumerable<(string, string)>)` | Appends multiple XML param elements |
| `AppendXmlDocReturns(string)` | Appends an XML returns element |
| `AppendXmlDocException(string, string)` | Appends an XML exception element |
| `AppendXmlDocException<TException>(string)` | Appends an XML exception element for the given exception type |
| `AppendXmlDocExceptions(IEnumerable<(string, string)>)` | Appends multiple XML exception elements |
| `AppendXmlDocRemarks(string)` | Appends an XML remarks element |
| `AppendXmlDocRemarks(IEnumerable<string>)` | Appends an XML remarks element with multiple lines |
| `AppendXmlDocExample(string)` | Appends an XML example element |
| `AppendXmlDocExample(IEnumerable<string>)` | Appends an XML example element with multiple lines |
| `AppendXmlDocValue(string)` | Appends an XML value element |
| `AppendXmlDocTypeParam(string, string)` | Appends an XML typeparam element |
| `AppendXmlDocTypeParams(IEnumerable<(string, string)>)` | Appends multiple XML typeparam elements |
| `AppendXmlDocSee(string, bool)` | Appends an XML see element (`cref`, or `href` if `true`) |
| `AppendXmlDocSeeAlso(string, bool)` | Appends an XML seealso element (`cref`, or `href` if `true`) |
| `AppendXmlDocInheritDoc(string)` | Appends an XML inheritdoc element |
| `AppendXmlDocCustomElement(string, string, string)` | Appends a custom XML documentation element |

### Scope Methods

| Method | Description |
|--------|-------------|
| `Scope()` | Appends `{` and increases the indentation; disposing the result appends `}` |
| `ScopeLine(string)` | Appends a line of text, then opens a scope like `Scope()` |
| `EnterScope()` | Same output as `Scope()`, but returns the stack-only struct `CSharpCodeBuilderScope` instead of allocating an object |
| `EnterScopeLine(string)` | Same output as `ScopeLine(string)`, but returns the same struct as `EnterScope()` |

`EnterScope()` and `EnterScopeLine(string)` return a `ref struct`: use them directly in a `using` statement (C# 8 or later) and do not dispose a copy of the scope in addition to the original. Use `Scope()` and `ScopeLine(string)` if the scope has to live across an `await` or `yield`.

### Indentation Methods

| Method | Description |
|--------|-------------|
| `Indent()` | Appends one indentation unit (a tab or four spaces) without changing the indentation level |

The indentation level changes automatically when you append `{`, `}`, `[` or `]` as a `char` or as a single-character `string`, and when you use one of the scope methods. All other overloads, for example for spans, arrays and ranges, write these characters unchanged. Braces inside longer strings, format strings and interpolated strings do not change the level.

## 🤝 Contributing

Contributions are welcome! Please read the [Contributing Guidelines](https://github.com/dailydevops/codebuilder/blob/main/CONTRIBUTING.md) before you submit a pull request. Report bugs and request features on [GitHub Issues](https://github.com/dailydevops/codebuilder/issues).

## 🔗 Related Packages

This package is part of the **NetEvolve** family of .NET packages. The others are on [nuget.org](https://www.nuget.org/packages?q=NetEvolve).

---

**Made with ❤️ by the NetEvolve Team**

Visit us at [https://daily-devops.net](https://daily-devops.net) for more information about our services and solutions.
