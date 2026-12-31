namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using TUnit.Core.Executors;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task AppendFormat_OneArgument_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Value: {0}", 42);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: 42");
    }

    [Test]
    public async Task AppendFormat_OneArgument_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder(10);
        var decimalValue = 1234.56m;

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Value: {0:N2}", decimalValue);

        // InvariantCulture uses period as decimal separator
        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: 1,234.56");
    }

    [Test]
    public async Task AppendFormat_OneArgument_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder(10);
        builder.IncrementIndent();

        // First append a newline, then format text to see indentation
        _ = builder.AppendLine().AppendFormat(CultureInfo.InvariantCulture, "Value: {0}", 42);

        var expected = Environment.NewLine + "    Value: 42";
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendFormat_OneArgument_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder(10);

        var result = builder.AppendFormat(CultureInfo.InvariantCulture, "Value: {0}", 42);

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendFormat_OneArgument_Null_Format_Should_Throw_ArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, null!, 42);
        });

        _ = await Assert.That(exception.ParamName).IsEqualTo("format");
    }

    [Test]
    public async Task AppendFormat_OneArgument_Invalid_Format_Should_Throw_FormatException() =>
        await Assert.ThrowsAsync<FormatException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Value: {1}", 42);
            return Task.CompletedTask;
        });

    [Test]
    public async Task AppendFormat_TwoArguments_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}", 42, "test");

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 42, test");
    }

    [Test]
    public async Task AppendFormat_TwoArguments_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder(10);
        var decimalValue = 1234.56m;

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0:N2}, {1}", decimalValue, "test");

        var result = builder.ToString();

        _ = await Assert.That(result).IsEqualTo("Values: 1,234.56, test");
    }

    [Test]
    public async Task AppendFormat_TwoArguments_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder(10);
        builder.IncrementIndent();

        // First append a newline, then format text to see indentation
        var result = builder
            .AppendLine()
            .AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}", 42, "test")
            .ToString();

        var expected = Environment.NewLine + "    Values: 42, test";
        _ = await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendFormat_TwoArguments_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder(10);

        var result = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}", 42, "test");

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendFormat_TwoArguments_Null_Format_Should_Throw_ArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, null!, 42, "test");
        });

        _ = await Assert.That(exception.ParamName).IsEqualTo("format");
    }

    [Test]
    public async Task AppendFormat_TwoArguments_Invalid_Format_Should_Throw_FormatException() =>
        await Assert.ThrowsAsync<FormatException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {2}", 42, "test");
            return Task.CompletedTask;
        });

    [Test]
    public async Task AppendFormat_ThreeArguments_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}, {2}", 42, "test", true);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 42, test, True");
    }

    [Test]
    public async Task AppendFormat_ThreeArguments_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder(10);
        var decimalValue = 1234.56m;

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0:N2}, {1}, {2}", decimalValue, "test", true);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 1,234.56, test, True");
    }

    [Test]
    public async Task AppendFormat_ThreeArguments_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder(10);
        builder.IncrementIndent();

        // First append a newline, then format text to see indentation
        _ = builder.AppendLine().AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}, {2}", 42, "test", true);

        var expected = Environment.NewLine + "    Values: 42, test, True";
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendFormat_ThreeArguments_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder(10);

        var result = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}, {2}", 42, "test", true);

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendFormat_ThreeArguments_Null_Format_Should_Throw_ArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, null!, 42, "test", true);
        });

        _ = await Assert.That(exception.ParamName).IsEqualTo("format");
    }

    [Test]
    public async Task AppendFormat_ThreeArguments_Invalid_Format_Should_Throw_FormatException() =>
        await Assert.ThrowsAsync<FormatException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}, {3}", 42, "test", true);
            return Task.CompletedTask;
        });

    [Test]
    public async Task AppendFormat_ParamsArray_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}, {2}, {3}", 42, "test", true, 3.14);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 42, test, True, 3.14");
    }

    [Test]
    public async Task AppendFormat_ParamsArray_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder(10);
        var decimalValue = 1234.56m;

        _ = builder.AppendFormat(
            CultureInfo.InvariantCulture,
            "Values: {0:N2}, {1}, {2}, {3:F2}",
            decimalValue,
            "test",
            true,
            3.14
        );

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 1,234.56, test, True, 3.14");
    }

    [Test]
    public async Task AppendFormat_ParamsArray_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder(10);
        builder.IncrementIndent();

        // First append a newline, then format text to see indentation
        _ = builder
            .AppendLine()
            .AppendFormat(CultureInfo.InvariantCulture, "Values: {0}, {1}, {2}, {3}", 42, "test", true, 3.14);

        var expected = Environment.NewLine + "    Values: 42, test, True, 3.14";
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendFormat_ParamsArray_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder(10);

        var result = builder.AppendFormat(
            CultureInfo.InvariantCulture,
            "Values: {0}, {1}, {2}, {3}",
            42,
            "test",
            true,
            3.14
        );

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendFormat_ParamsArray_Null_Format_Should_Throw_ArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, null!, 42, "test", true, 3.14);
        });

        _ = await Assert.That(exception.ParamName).IsEqualTo("format");
    }

    [Test]
    public async Task AppendFormat_ParamsArray_Invalid_Format_Should_Throw_FormatException() =>
        await Assert.ThrowsAsync<FormatException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(
                CultureInfo.InvariantCulture,
                "Values: {0}, {1}, {2}, {4}",
                42,
                "test",
                true,
                3.14
            );
            return Task.CompletedTask;
        });

    [Test]
    public void AppendFormat_EmptyArray_ThrowsFormatException()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = Assert.Throws<FormatException>(() =>
            builder.AppendFormat(CultureInfo.InvariantCulture, "No params: {0}", [])
        );
    }

    [Test]
    public async Task AppendFormat_WithProvider_OneArgument_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);
        var cultureInfo = new CultureInfo("de-DE");

        _ = builder.AppendFormat(cultureInfo, "Value: {0:N2}", 1234.56);

        // French culture uses comma as decimal separator
        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: 1.234,56");
    }

    [Test]
    public async Task AppendFormat_WithProvider_TwoArguments_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);
        var cultureInfo = new CultureInfo("de-DE");

        _ = builder.AppendFormat(cultureInfo, "Values: {0:N2}, {1}", 1234.56, "test");

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 1.234,56, test");
    }

    [Test]
    public async Task AppendFormat_WithProvider_ThreeArguments_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);
        var cultureInfo = new CultureInfo("de-DE");

        _ = builder.AppendFormat(cultureInfo, "Values: {0:N2}, {1}, {2}", 1234.56, "test", true);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 1.234,56, test, True");
    }

    [Test]
    public async Task AppendFormat_WithProvider_ParamsArray_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);
        var cultureInfo = new CultureInfo("de-DE");

        _ = builder.AppendFormat(cultureInfo, "Values: {0:N2}, {1}, {2}, {3:F2}", 1234.56, "test", true, 3.14);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 1.234,56, test, True, 3,14");
    }

    [Test]
    public async Task AppendFormat_WithProvider_NullProvider_Should_Use_CurrentCulture()
    {
        var builder = new CSharpCodeBuilder(10);
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
#pragma warning disable S3220 // Method calls should not resolve ambiguously to overloads with "params"
            _ = builder.AppendFormat(null, "Value: {0:N2}", 1234.56);
#pragma warning restore S3220 // Method calls should not resolve ambiguously to overloads with "params"

            _ = await Assert.That(builder.ToString()).IsEqualTo("Value: 1.234,56");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Test]
    public async Task AppendFormat_Multiple_Calls_Should_Append_Sequentially()
    {
        var builder = new CSharpCodeBuilder(20);

        _ = builder
            .AppendFormat(CultureInfo.InvariantCulture, "First: {0}", 1)
            .AppendFormat(CultureInfo.InvariantCulture, " Second: {0}", 2)
            .AppendFormat(CultureInfo.InvariantCulture, " Third: {0}", 3);

        _ = await Assert.That(builder.ToString()).IsEqualTo("First: 1 Second: 2 Third: 3");
    }

    [Test]
    public async Task AppendFormat_With_NonSequentialFormatItems_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(20);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Values: {1}, {0}, {2}", "A", "B", "C");

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: B, A, C");
    }

    [Test]
    public async Task AppendFormat_With_RepeatedFormatItems_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(20);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Value: {0}, repeat: {0}", "test");

        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: test, repeat: test");
    }

    [Test]
    public async Task AppendFormat_WithComplexFormatting_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(30);
        var date = new DateTime(2023, 1, 15, 0, 0, 0, DateTimeKind.Utc);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "Date: {0:yyyy-MM-dd}, Value: {1:X8}", date, 255);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Date: 2023-01-15, Value: 000000FF");
    }

    // AppendFormat(string format, object? arg0) — shortcut overload (uses InvariantCulture implicitly)
    // CA1305 is intentionally suppressed for this block: the purpose of these tests is to verify the
    // no-provider overloads resolve correctly and delegate to InvariantCulture.
#pragma warning disable CA1305

    [Test]
    public async Task AppendFormat_SingleArg_NoProvider_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat("Value: {0}", 42);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: 42");
    }

    [Test]
    public async Task AppendFormat_SingleArg_NoProvider_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat("Value: {0:N2}", 1234.56m);

        // InvariantCulture uses period as decimal separator
        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: 1,234.56");
    }

    [Test]
    public async Task AppendFormat_SingleArg_NoProvider_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder(10);

        var result = builder.AppendFormat("Value: {0}", 42);

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendFormat_SingleArg_NoProvider_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder(10);
        builder.IncrementIndent();

        _ = builder.AppendLine().AppendFormat("Value: {0}", 42);

        _ = await Assert.That(builder.ToString()).IsEqualTo(Environment.NewLine + "    Value: 42");
    }

    [Test]
    public async Task AppendFormat_SingleArg_NoProvider_Null_Format_Should_Throw_ArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(null!, 42);
        });

        _ = await Assert.That(exception.ParamName).IsEqualTo("format");
    }

    [Test]
    public async Task AppendFormat_SingleArg_NoProvider_Invalid_Format_Should_Throw_FormatException() =>
        await Assert.ThrowsAsync<FormatException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat("Value: {1}", 42);
            return Task.CompletedTask;
        });

    [Test]
    public async Task AppendFormat_SingleArg_NoProvider_Null_Arg_Should_Format_As_Empty()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat("Value: [{0}]", (object?)null);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: []");
    }

    [Test]
    public async Task AppendFormat_ParamsArgs_NoProvider_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat("Values: {0}, {1}", 42, "test");

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 42, test");
    }

    [Test]
    public async Task AppendFormat_ParamsArgs_NoProvider_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat("Values: {0:N2}, {1}", 1234.56m, "test");

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 1,234.56, test");
    }

    [Test]
    public async Task AppendFormat_ParamsArgs_NoProvider_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder(10);

        var result = builder.AppendFormat("Values: {0}, {1}", 42, "test");

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendFormat_ParamsArgs_NoProvider_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder(10);
        builder.IncrementIndent();

        _ = builder.AppendLine().AppendFormat("Values: {0}, {1}", 42, "test");

        _ = await Assert.That(builder.ToString()).IsEqualTo(Environment.NewLine + "    Values: 42, test");
    }

    [Test]
    public async Task AppendFormat_ParamsArgs_NoProvider_Null_Format_Should_Throw_ArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat(null!, 42, "test");
        });

        _ = await Assert.That(exception.ParamName).IsEqualTo("format");
    }

    [Test]
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Intentionally testing the no-provider overload."
    )]
    public async Task AppendFormat_ParamsArgs_NoProvider_Invalid_Format_Should_Throw_FormatException() =>
        await Assert.ThrowsAsync<FormatException>(() =>
        {
            var builder = new CSharpCodeBuilder(10);
            _ = builder.AppendFormat("Values: {0}, {2}", 42, "test");
            return Task.CompletedTask;
        });

    [Test]
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Intentionally testing the no-provider overload."
    )]
    public async Task AppendFormat_ParamsArgs_NoProvider_Three_Args_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);

        _ = builder.AppendFormat("Values: {0}, {1}, {2}", 42, "test", true);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Values: 42, test, True");
    }

    [Test]
    public async Task AppendFormat_ParamsArgs_NoProvider_With_Format_Specifier_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);
        var date = new DateTime(2023, 6, 15, 0, 0, 0, DateTimeKind.Utc);

        _ = builder.AppendFormat("{0:yyyy-MM-dd}: value={1:X2}", date, 255);

        _ = await Assert.That(builder.ToString()).IsEqualTo("2023-06-15: value=FF");
    }

    [Test]
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Intentionally testing the no-provider overload."
    )]
    public async Task AppendFormat_ParamsArgs_NoProvider_Single_Element_Array_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);
        object?[] args = [42];

        _ = builder.AppendFormat("Value: {0}", args);

        _ = await Assert.That(builder.ToString()).IsEqualTo("Value: 42");
    }

    [Test]
    public async Task AppendFormat_FormattableString_Should_Format_Correctly()
    {
        var builder = new CSharpCodeBuilder(10);
        var typeName = "string";
        var memberName = "Name";

        _ = builder.AppendFormat((FormattableString)$"public {typeName} {memberName}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("public string Name");
    }

    [Test]
    public async Task AppendFormat_FormattableString_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder(10);
        builder.IncrementIndent();
        var value = 42;

        _ = builder.AppendLine().AppendFormat((FormattableString)$"Value: {value}");

        _ = await Assert.That(builder.ToString()).IsEqualTo(Environment.NewLine + "    Value: 42");
    }

    [Test]
    public async Task AppendFormat_FormattableString_Null_Should_Return_Same_Instance_Without_Appending()
    {
        var builder = new CSharpCodeBuilder(10);

        var result = builder.AppendFormat((FormattableString?)null);

        _ = await Assert.That(result).IsEqualTo(builder);
        _ = await Assert.That(builder.ToString()).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task AppendFormat_FormattableString_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder(10);
        var value = 1234.56m;

        _ = builder.AppendFormat((FormattableString)$"{value:N2}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("1,234.56");
    }

    [Test]
    public async Task AppendFormat_FormattableString_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder(10);
        var text = "Hello";

        var result = builder.AppendFormat((FormattableString)$"{text}");

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendFormat_SingleArgument_Should_NotAllocateParamsArray()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var arg = "x";

        var allocated = MeasureAllocatedBytes(() => builder.AppendFormat("{0}", arg));
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

    [Test]
    public async Task AppendLineFormat_SingleArgument_Should_NotAllocateParamsArray()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var arg = "x";

        var allocated = MeasureAllocatedBytes(() => builder.AppendLineFormat("{0}", arg));
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

    [Test]
    public async Task AppendFormat_FormattableString_Should_NotAllocateResultString()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var text = "x";
        FormattableString formattable = $"value: {text}";

        var allocated = MeasureAllocatedBytes(() => builder.AppendFormat(formattable));
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

    [Test]
    [Culture("de-DE")]
    public async Task AppendFormat_InterpolatedString_Should_Bind_To_FormattableString()
    {
        var builder = new CSharpCodeBuilder(10);
        var value = 1.5;
        var name = "Name";
        var braces = "{0}";

        _ = builder
            .AppendFormat($"x={value};")
            .AppendFormat($" class {name} {{ get; }}")
            .AppendFormat($" {braces}")
            .AppendFormat($" {{}}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("x=1.5; class Name { get; } {0} {}");
    }

    [Test]
    [Culture("de-DE")]
    public async Task AppendLineFormat_InterpolatedString_Should_Bind_To_FormattableString()
    {
        var builder = new CSharpCodeBuilder(10);
        var value = 1.5;

        _ = builder.AppendLineFormat($"{{x={value}}}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("{x=1.5}" + Environment.NewLine);
    }

    [Test]
    public async Task AppendFormat_String_Should_Still_Be_Parsed_As_Format()
    {
        var builder = new CSharpCodeBuilder(10);
        var type = "int";
        var constantFormat = "{{x}}";
        var format = type + " {0};";

        _ = builder
            .AppendFormat("{{a}}")
            .AppendFormat(constantFormat)
            .AppendFormat(format, "a")
            .AppendFormat($"{type} {{0}} {{1}};", "b", "c")
            .AppendLineFormat($"{type} {{0}};", "d");

        _ = await Assert.That(builder.ToString()).IsEqualTo("{a}{x}int a;int b c;int d;" + Environment.NewLine);
    }

    [Test]
    [Culture("de-DE")]
    public async Task AppendFormat_InterpolatedString_With_Provider_Alternatives_Should_Work_As_Documented()
    {
        var builder = new CSharpCodeBuilder(10);
        var value = 1.5;
        var braces = "{0}";
        FormattableString text = $" {value} {braces}";

        _ = builder
            .AppendFormat($"{value} {braces}")
            .Append(text.ToString(CultureInfo.GetCultureInfo("fr-FR")))
            .Append(text.ToString(CultureInfo.InvariantCulture));

        _ = await Assert.That(builder.ToString()).IsEqualTo("1.5 {0} 1,5 {0} 1.5 {0}");
    }
}
