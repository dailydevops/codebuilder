#if NET6_0_OR_GREATER
namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task AppendInterpolated_LiteralOnly_Should_Append_Correctly()
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendInterpolated($"Hello World");

        _ = await Assert.That(builder.ToString()).IsEqualTo("Hello World");
    }

    [Test]
    public async Task AppendInterpolated_WithFormattedValue_Should_Append_Correctly()
    {
        var builder = new CSharpCodeBuilder();
        var typeName = "string";
        var memberName = "Name";

        _ = builder.AppendInterpolated($"public {typeName} {memberName}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("public string Name");
    }

    [Test]
    public async Task AppendInterpolated_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();
        var value = 42;

        _ = builder.AppendLine().AppendInterpolated($"Value: {value}");

        var expected = Environment.NewLine + "    Value: 42";
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendInterpolated_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder();

        var result = builder.AppendInterpolated($"Hello");

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendInterpolated_Empty_Should_Not_Append_Indentation()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();

        _ = builder.AppendLine().AppendInterpolated($"");

        _ = await Assert.That(builder.ToString()).IsEqualTo(Environment.NewLine);
    }

    [Test]
    public async Task AppendLineInterpolated_Should_Append_Line_Terminator()
    {
        var builder = new CSharpCodeBuilder();
        var typeName = "MyClass";

        _ = builder.AppendLineInterpolated($"public class {typeName}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("public class MyClass" + Environment.NewLine);
    }

    [Test]
    public async Task AppendLineInterpolated_Should_Apply_Indentation()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();
        var value = 1;

        _ = builder.AppendLine().AppendLineInterpolated($"Value: {value}");

        var expected = Environment.NewLine + "    Value: 1" + Environment.NewLine;
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendLineInterpolated_Should_Return_Same_Instance()
    {
        var builder = new CSharpCodeBuilder();

        var result = builder.AppendLineInterpolated($"Hello");

        _ = await Assert.That(result).IsEqualTo(builder);
    }

    [Test]
    public async Task AppendInterpolated_FormattedValue_With_Format_Should_Use_InvariantCulture()
    {
        var builder = new CSharpCodeBuilder();
        var value = 1234.56m;

        _ = builder.AppendInterpolated($"{value:N2}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("1,234.56");
    }

    [Test]
    public async Task AppendInterpolated_FormattedValue_With_Alignment_Should_PadLeft()
    {
        var builder = new CSharpCodeBuilder();
        var value = 42;

        _ = builder.AppendInterpolated($"{value, 6}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    42");
    }

    [Test]
    public async Task AppendLineInterpolated_Consecutive_Should_Indent_Each_Line()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();

        _ = builder.AppendLine().AppendLineInterpolated($"Line 1").AppendLineInterpolated($"Line 2");

        var expected = Environment.NewLine + "    Line 1" + Environment.NewLine + "    Line 2" + Environment.NewLine;
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(0, "var x = 1.5;")]
    [Arguments(6, "var x =    1.5;")]
    public async Task AppendInterpolated_FormattableValue_Should_UseInvariantCulture(int alignment, string expected)
    {
        var previous = CultureInfo.CurrentCulture;
        string result;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var builder = new CSharpCodeBuilder();
            var value = 1.5;
            _ =
                alignment == 0
                    ? builder.AppendInterpolated($"var x = {value};")
                    : builder.AppendInterpolated($"var x = {value, 6};");
            result = builder.ToString();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        _ = await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendInterpolated_NullValue_Should_AppendOnlyAlignmentPadding()
    {
        var builder = new CSharpCodeBuilder();
        string? value = null;

        _ = builder.AppendInterpolated($"a{value}b{value, 6}c");

        _ = await Assert.That(builder.ToString()).IsEqualTo("ab      c");
    }

    [Test]
    [Arguments(5, "[     ]")]
    [Arguments(-5, "[     ]")]
    public async Task AppendInterpolated_NullWithAlignment_Should_PadLikeStringFormat(int alignment, string expected)
    {
        var builder = new CSharpCodeBuilder();
        string? value = null;

        _ = alignment > 0 ? builder.AppendInterpolated($"[{value, 5}]") : builder.AppendInterpolated($"[{value, -5}]");

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendInterpolated_NullWithZeroAlignment_Should_Not_Append_Indentation()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();
        string? value = null;

        _ = builder.AppendLine().AppendInterpolated($"{value, 0}");

        _ = await Assert.That(builder.ToString()).IsEqualTo(Environment.NewLine);
    }

    [Test]
    public async Task AppendInterpolated_MixedValues_Should_MatchInvariantStringFormat()
    {
        var date = new DateTime(2024, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        var id = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e");
        object boxed = 1234.5m;
        int? number = 42;
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendInterpolated(
            $"{{{date:yyyy-MM-dd}}} {{ get; }}\n{id:N}|{id}|{boxed}|{DayOfWeek.Friday, 8}|{DayOfWeek.Friday:D}|{number, -5}|{'c'}|{true}|{"text", 6}|{"text", -6}|"
        );

        var expected = string.Format(
            CultureInfo.InvariantCulture,
            "{{{0:yyyy-MM-dd}}} {{ get; }}\n{1:N}|{1}|{2}|{3,8}|{3:D}|{4,-5}|{5}|{6}|{7,6}|{7,-6}|",
            date,
            id,
            boxed,
            DayOfWeek.Friday,
            number,
            'c',
            true,
            "text"
        );
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(42, "2A|   2A|2A   |")]
    [Arguments(null, "|     |     |")]
    public async Task AppendInterpolated_NullableWithFormat_Should_Append_Correctly(int? value, string expected)
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendInterpolated($"{value:X}|{value, 5:X}|{value, -5:X}|");

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(42, "2A|   2A|2A   |")]
    [Arguments("abc", "abc|  abc|abc  |")]
    [Arguments(true, "True| True|True |")]
    [Arguments(null, "|     |     |")]
    public async Task AppendInterpolated_ObjectWithFormat_Should_Append_Correctly(object? value, string expected)
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendInterpolated($"{value:X}|{value, 5:X}|{value, -5:X}|");

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendInterpolated_ValueThatThrows_Should_KeepPrecedingPartsOnly()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();
        var value = 1;

        _ = Assert.Throws<FormatException>(() => builder.AppendLine().AppendInterpolated($"{value:Q}b"));
        _ = Assert.Throws<FormatException>(() => builder.AppendInterpolated($"a{value:Q}b"));

        _ = await Assert.That(builder.Append("c").ToString()).IsEqualTo(Environment.NewLine + "    ac");
    }
}
#endif
