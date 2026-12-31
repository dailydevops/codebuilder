# NetEvolve.CodeBuilder

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](../../LICENSE)
[![NuGet](https://img.shields.io/nuget/v/NetEvolve.CodeBuilder.svg)](https://www.nuget.org/packages/NetEvolve.CodeBuilder/)

**NetEvolve.CodeBuilder** is a high-performance, memory-efficient builder for creating C# code with proper indentation and formatting. Designed specifically for code generation scenarios, it provides an intuitive API with automatic indentation management.

## 🎯 Overview

This package provides a powerful code building solution that simplifies the creation of well-formatted C# code through programmatic means. The main goal is to provide developers with a time-saving tool that handles the complexity of proper code formatting, indentation, and structure, with a focus on:

- **Automatic indentation management** for code blocks with `{` and `}` characters
- **High-performance operations** on a contiguous buffer from the shared array pool
- **Flexible formatting options** supporting both spaces and tabs for indentation
- **Conditional code generation** with `AppendIf` and `AppendLineIf` methods
- **Culture-aware formatting** with `AppendFormat` methods
- **XML documentation support** for generating properly formatted code comments
- **Memory-efficient operations** with support for `ReadOnlyMemory<char>` and unsafe pointer operations

## 🚀 Features

### Automatic Indentation Management
- Smart handling of opening and closing braces (`{`, `}`) and brackets (`[`, `]`)
- Configurable indentation using spaces or tabs

### High-Performance Architecture
- Contiguous buffer from `ArrayPool<char>.Shared`, reusable through `ToStringAndClear()`
- Support for pre-allocated capacity to minimize memory allocations
- Efficient string building with minimal overhead

### Conditional Code Generation
- `AppendIf()` and `AppendLineIf()` methods for conditional content
- Clean, readable code generation logic without complex if-else blocks

### Culture-Aware Formatting
- `AppendFormat()` methods with `IFormatProvider` support
- Proper handling of culture-specific formatting requirements
- Support for multiple format arguments

### XML Documentation Support
- Built-in methods for generating XML documentation comments
- Support for summary, param, returns, exception, and custom elements
- Proper indentation and formatting of documentation blocks

### Memory-Efficient Operations
- Support for `ReadOnlyMemory<char>` for zero-allocation string operations
- Unsafe pointer operations for maximum performance scenarios
- Efficient handling of character arrays and subsets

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

```xml
<PackageReference Include="NetEvolve.CodeBuilder" Version="1.0.0" />
```

## 🛠️ Requirements

- **.NET Standard 2.0/2.1**: `System.Memory` package for `ReadOnlyMemory<T>` support
- **.NET 8+**: No additional dependencies
- **Multi-target support**: .NET Standard 2.0, 2.1, .NET 8, 9, 10, and 11

## 📖 Usage

All code building functionality is available through the `CSharpCodeBuilder` class in the `NetEvolve.CodeBuilder` namespace.

```csharp
using NetEvolve.CodeBuilder;
```

### Basic Usage

#### Creating a Builder

```csharp
// Default constructor
var builder = new CSharpCodeBuilder();

// With initial capacity for better performance
var builder = new CSharpCodeBuilder(1024);
```

#### Simple Code Generation

```csharp
var builder = new CSharpCodeBuilder();

builder.AppendLine("public class HelloWorld")
       .Append("{")
       .AppendLine("public void SayHello()")
       .Append("{")
       .AppendLine("Console.WriteLine(\"Hello, World!\");")
       .Append("}")
       .Append("}");

Console.WriteLine(builder.ToString());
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

#### Working with Indentation

```csharp
var builder = new CSharpCodeBuilder();

builder.AppendLine("namespace MyNamespace")
       .Append("{")
       .AppendLine("public class MyClass")
       .Append("{")
       .AppendLine("private int _field;")
       .AppendLine()
       .AppendLine("public int Property { get; set; }")
       .Append("}")
       .Append("}");
```

#### Using Tabs Instead of Spaces

```csharp
var builder = new CSharpCodeBuilder();
builder.UseTabs = true; // Use tabs for indentation instead of spaces

builder.AppendLine("public class TabIndentedClass")
       .Append("{")
       .AppendLine("public void Method() { }")
       .Append("}");
```

#### Using a Fixed Line Terminator

```csharp
var builder = new CSharpCodeBuilder();
builder.NewLine = "\n"; // Same output on every operating system, default is Environment.NewLine

builder.AppendLine("public class UnixClass")
       .Append("{")
       .Append("}");
```

Supported values are `"\n"`, `"\r\n"` and `"\r"`. Line breaks inside longer appended text are not changed.

### Advanced Features

#### Multi-Line Text

`AppendLines` and `AppendText` write every line with the current indentation, also lines inside values. A raw string literal can be placed at any level. The interpolated text is written directly to the builder, without a temporary string for the whole text.

```csharp
var builder = new CSharpCodeBuilder();
var typeName = "Guid";
var isSealed = true;

builder.AppendLine("namespace MyNamespace")
       .Append("{")
       .AppendText($"public {(isSealed ? "sealed " : "")}class CustomerId")
       .AppendLines($$"""

           {
               private readonly {{typeName}} _value;

               public {{typeName}} Value => _value;
           }
           """)
       .Append("}");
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

#### Conditional Code Generation

```csharp
var builder = new CSharpCodeBuilder();
bool includeComments = true;
bool isPublic = true;
bool isStatic = false;

builder.AppendLineIf(includeComments, "// This is a dynamically generated class")
       .AppendIf(isPublic, "public ")
       .AppendIf(isStatic, "static ")
       .AppendLine("class MyClass")
       .Append("{")
       .AppendLineIf(includeComments, "// Class implementation here")
       .Append("}");
```

#### Format Support

```csharp
var builder = new CSharpCodeBuilder();

// Basic formatting
builder.AppendFormat(CultureInfo.InvariantCulture, "public {0} {1}", "class", "MyClass");

// Multiple arguments with proper formatting
builder.AppendFormat(CultureInfo.InvariantCulture, 
    "public {0} {1}({2} {3})", 
    "void", "SetValue", "string", "value");

// Culture-specific formatting
var culture = new CultureInfo("de-DE");
builder.AppendFormat(culture, "// Price: {0:C}", 123.45m);
```

`AppendFormat` writes items like `{0}` and `{0,-10}` with strings, `int` or `long` directly into the builder. Format specifiers like `{0:X8}` and other argument types go through a separate buffer and take longer. If the format is known at compile time, use `AppendInterpolated` instead.

#### XML Documentation Generation

```csharp
var builder = new CSharpCodeBuilder();

builder.AppendXmlDocSummary("Calculates the sum of two numbers.")
       .AppendXmlDocParam("a", "The first number to add.")
       .AppendXmlDocParam("b", "The second number to add.")
       .AppendXmlDocReturns("The sum of the two numbers.")
       .AppendLine("public int Add(int a, int b)")
       .Append("{")
       .AppendLine("return a + b;")
       .Append("}");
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

#### Memory-Efficient Operations

```csharp
var builder = new CSharpCodeBuilder();

// Using ReadOnlyMemory<char>
ReadOnlyMemory<char> methodName = "GetValue".AsMemory();
builder.AppendLine("public string ")
       .Append(methodName)
       .AppendLine("()");

// Pre-allocating capacity
var largeBuilder = new CSharpCodeBuilder(4096); // Pre-allocate 4,096 characters
```

#### Capacity Management

```csharp
var builder = new CSharpCodeBuilder();

// Check current capacity and length
Console.WriteLine($"Capacity: {builder.Capacity}, Length: {builder.Length}");

// Ensure minimum capacity for performance
builder.EnsureCapacity(2048);

// Clear content while keeping capacity
builder.Clear();

// Get the result and return the memory to the shared pool, so that the next builder can reuse it
string code = builder.ToStringAndClear();
```

## 🏗️ Real-World Examples

### Class Generation

```csharp
public string GenerateClass(string className, List<Property> properties)
{
    var builder = new CSharpCodeBuilder();
    
    builder.AppendLine("using System;")
           .AppendLine()
           .AppendXmlDocSummary($"Represents a {className} entity.")
           .AppendFormat(CultureInfo.InvariantCulture, "public class {0}", className)
           .AppendLine()
           .Append("{");
    
    foreach (var property in properties)
    {
        builder.AppendXmlDocSummary($"Gets or sets the {property.Name}.")
               .AppendFormat(CultureInfo.InvariantCulture, 
                    "public {0} {1} {{ get; set; }}", 
                    property.Type, property.Name)
               .AppendLine()
               .AppendLine();
    }
    
    builder.Append("}");
    
    return builder.ToString();
}
```

### Method Generation with Conditions

```csharp
public string GenerateMethod(string methodName, bool isAsync, bool isPublic, List<Parameter> parameters)
{
    var builder = new CSharpCodeBuilder();
    
    builder.AppendXmlDocSummary($"Executes the {methodName} operation.")
           .AppendIf(isPublic, "public ")
           .AppendIf(isAsync, "async Task")
           .AppendIf(!isAsync, "void")
           .Append($" {methodName}(");
    
    for (int i = 0; i < parameters.Count; i++)
    {
        var param = parameters[i];
        builder.Append($"{param.Type} {param.Name}");
        
        if (i < parameters.Count - 1)
            builder.Append(", ");
    }
    
    builder.AppendLine(")")
           .Append("{")
           .AppendLineIf(isAsync, "await Task.CompletedTask;")
           .AppendLine("// Implementation here")
           .Append("}");
    
    return builder.ToString();
}
```

### Interface Generation

```csharp
public string GenerateInterface(string interfaceName, List<MethodSignature> methods)
{
    var builder = new CSharpCodeBuilder();
    
    builder.AppendXmlDocSummary($"Defines the contract for {interfaceName}.")
           .AppendFormat(CultureInfo.InvariantCulture, "public interface {0}", interfaceName)
           .AppendLine()
           .Append("{");
    
    foreach (var method in methods)
    {
        builder.AppendXmlDocSummary(method.Description);
        
        foreach (var param in method.Parameters)
        {
            builder.AppendXmlDocParam(param.Name, param.Description);
        }
        
        if (!string.IsNullOrEmpty(method.ReturnDescription))
        {
            builder.AppendXmlDocReturns(method.ReturnDescription);
        }
        
        builder.AppendFormat(CultureInfo.InvariantCulture,
                "{0} {1}({2});",
                method.ReturnType,
                method.Name,
                string.Join(", ", method.Parameters.Select(p => $"{p.Type} {p.Name}")))
               .AppendLine()
               .AppendLine();
    }
    
    builder.Append("}");
    
    return builder.ToString();
}
```

## 📚 API Reference

### Core Methods

| Method | Description |
|--------|-------------|
| `Append(string)` | Appends a string to the builder |
| `Append(string, int, int)` | Appends a substring starting at specified index with specified count |
| `Append(bool)` | Appends the string representation of a Boolean value |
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
| `Insert(int, string)` | Inserts a string unchanged at the specified position, for example a header in front of the content |
| `Clear()` | Removes all content from the builder |
| `EnsureCapacity(int)` | Ensures the builder has at least the specified capacity |
| `CopyTo(char[])` | Copies the content to an existing array without creating a string, for example for a second pass over the text |
| `ToString()` | Returns the built string |
| `ToString(int, int)` | Returns a part of the built string, for example without the last line break |
| `ToStringAndClear()` | Returns the built string, clears the builder and returns its memory to the shared pool |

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

```csharp
var typeName = "string";
builder.AppendLineInterpolated($"public {typeName} Name {{ get; set; }}");
```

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
| `EnterScope()` | Same output as `Scope()`, but returns a stack-only struct instead of allocating a handler |
| `EnterScopeLine(string)` | Same output as `ScopeLine(string)`, but returns a stack-only struct instead of allocating a handler |

```csharp
var builder = new CSharpCodeBuilder();

using (builder.ScopeLine("public class MyClass"))
{
    builder.AppendLine("public string Name { get; set; }");
}
```

**Output:**
```csharp
public class MyClass
{
    public string Name { get; set; }
}
```

`EnterScope()` and `EnterScopeLine(string)` return a `ref struct`: use them directly in a `using` statement (C# 8 or later) and do not dispose a copy of the scope in addition to the original. Use `Scope()` and `ScopeLine(string)` if the scope has to live across an `await` or `yield`.

### Indentation Methods

| Method | Description |
|--------|-------------|
| `Indent()` | Appends one indentation unit (a tab or four spaces) without changing the indentation level |

The indentation level changes automatically when you append `{`, `}`, `[` or `]` as a `char` or as a single-character `string`, and when you use one of the scope methods. Braces inside longer strings, format strings and interpolated strings do not change the level.

## 🤝 Contributing

Contributions are welcome! Please feel free to submit issues, feature requests, or pull requests.

## 🔗 Related Packages

This package is part of the **NetEvolve** ecosystem of .NET extensions and utilities. Check out other packages in the NetEvolve family for additional functionality.

---

**Made with ❤️ by the NetEvolve Team**

Visit us at [https://daily-devops.net](https://daily-devops.net) for more information about our services and solutions.
