namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Linq;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task AppendFormat_Should_MatchStringFormat()
    {
        string[] formats =
        [
            "",
            "text",
            "{0}",
            "{0}{1}{2}",
            "a{2}b{0}c{1}d{0}",
            "{{}}",
            "{{{0}}}",
            "{0}{{",
            "}}{0}\n",
            "{0}\r",
            "{0,6}|{1,-6}|{2:X4}",
            "{0,3:N1}",
            "{0 }",
            "{0 , 5 }",
            "{00}",
            "{3}",
            "{10}",
            "{",
            "}",
            "a{",
            "a}",
            "{0",
            "{0}{",
            "{0}}",
            "{}",
            "{x}",
            "{-1}",
            "{0,}",
            "{0,6}|{1,-6}|{2,1}|{0,-1}|{1,0}",
            "{0, 5}|{1,  -30}|{2,30}",
            "{0,-0}{1,007}",
            "{0,5 }",
            "{0 ,5}",
            "{0,- 5}",
            "{0,--5}",
            "{0,+5}",
            "{0,x}",
            "{0,5x}",
            "{0,-}",
            "{0,",
            "{0, ",
            "{0,-",
            "{0,5",
            "{0,5}}",
            "a}{0}",
            "{{0}",
            "{0}" + new string('x', 400),
        ];
        object?[][] arguments =
        [
            ["a", "b", "c"],
            [null, null, null],
            ["", "", ""],
            ["{1}", "}", "{{"],
            [1.5, "b", 255],
            ["a", null, 1.5],
            [new string('l', 300), "b", "c"],
            ["a\n", "", "c\r"],
            [0, 7, 10L],
            [99, -100, 123456],
            [int.MinValue, long.MinValue, long.MaxValue],
            [DayOfWeek.Friday, (byte)1, -1],
        ];
        IFormatProvider?[] providers =
        [
            null,
            CultureInfo.InvariantCulture,
            CultureInfo.GetCultureInfo("de-DE"),
            new CultureInfo("de-DE") { NumberFormat = { NegativeSign = "minus" } },
            new MarkingFormatter(),
        ];

        string[] prefixes = ["", "x", "x\n"];
        int[] capacities = [1, 40, 4096];

        var differences =
            from format in formats
            from args in arguments
            from provider in providers
            from prefix in prefixes
            from capacity in capacities
            from call in new Func<CSharpCodeBuilder, CSharpCodeBuilder>[]
            {
                b => b.AppendFormat(provider, format, args),
                b => b.AppendFormat(provider, format, args[0], args[1], args[2]),
            }
            let expected = Expect(prefix, () => string.Format(provider, format, args))
            let actual = Actual(prefix, capacity, call)
            where expected != actual
            select $"'{format}' after '{prefix}', capacity {capacity}: expected '{expected}', actual '{actual}'";

        _ = await Assert.That(differences.Take(5)).IsEmpty();
    }

    [Test]
    [Arguments("{0,999999}")]
    [Arguments("{0,-1000000}")]
    [Arguments("{0,1000001}")]
    [Arguments("{0,9999999}")]
    [Arguments("{0,10000000}")]
    [Arguments("{0,-99999999999}")]
    [Arguments("{0,00000000000005}")]
    public async Task AppendFormat_AlignmentLimit_Should_MatchStringFormat(string format)
    {
        var provider = CultureInfo.InvariantCulture;

        var expected = Expect("x", () => string.Format(provider, format, "a"));
        var actual = Actual("x", 11_000_000, b => b.AppendFormat(provider, format, "a"));

        _ = await Assert.That(actual == expected).IsTrue();
    }

    [Test]
    [Arguments("ab", "ab")]
    [Arguments("{{b", "{b")]
    [Arguments("{0}", "a")]
    [Arguments("{0,3}", "  a")]
    [Arguments("b{0,-3}c{0}", "ba  ca")]
    public async Task AppendFormat_FullBuffer_Should_Grow(string format, string expected)
    {
        var builder = new CSharpCodeBuilder();
        var content = new string('x', builder.Capacity);
        _ = builder.Append(content);
        var full = builder.Length == builder.Capacity;

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, format, "a");

        _ = await Assert.That(full).IsTrue();
        _ = await Assert.That(builder.ToString()).IsEqualTo(content + expected);
    }

    [Test]
    public async Task AppendFormat_RepeatedGrowth_Should_KeepWrittenText()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();
        var text = new string('a', 1000);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "<{0}>{{{0}}}{1,2000}|{2,-9000}!", text, 42, "b");

        var expected = $"    <{text}>{{{text}}}{"42".PadLeft(2000)}|{"b".PadRight(9000)}!";
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendFormat_IndentationBeyondBuffer_Should_Grow()
    {
        var builder = new CSharpCodeBuilder();
        for (var i = 0; i < 100; i++)
        {
            builder.IncrementIndent();
        }

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "{0}", "a");

        _ = await Assert.That(builder.ToString()).IsEqualTo(new string(' ', 400) + "a");
    }

    [Test]
    public async Task AppendFormat_InvalidFormatOnFullBuffer_Should_KeepContent()
    {
        var builder = new CSharpCodeBuilder();
        var content = new string('x', builder.Capacity);
        _ = builder.Append(content);

        _ = Assert.Throws<FormatException>(() => builder.AppendFormat(CultureInfo.InvariantCulture, "text {0} {", "a"));

        _ = await Assert.That(builder.ToString()).IsEqualTo(content);
    }

    [Test]
    public async Task AppendFormat_NewBuilder_Should_NotAllocateMoreThanAppend()
    {
        const string text = "public CustomerName CustomerName;";
        const string name = "CustomerName";

        var expected = MeasureAllocatedBytes(() => new CSharpCodeBuilder().Append(text).ToStringAndClear());
        var allocated = MeasureAllocatedBytes(() =>
            new CSharpCodeBuilder()
                .AppendFormat(CultureInfo.InvariantCulture, "public {0} {1};", name, name)
                .ToStringAndClear()
        );

        _ = await Assert.That(allocated).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendFormat_UseTabs_Should_IndentWithTabs()
    {
        var builder = new CSharpCodeBuilder(256) { UseTabs = true };
        builder.IncrementIndent();
        builder.IncrementIndent();

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "{0};\n", "a");
        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "{0};", "b");

        _ = await Assert.That(builder.ToString()).IsEqualTo("\t\ta;\n\t\tb;");
    }

    // The appended "y" shows whether the builder still knows that it is at the start of a line.
    private static string Expect(string prefix, Func<string> format)
    {
        var (text, failure) = ("", "");
        try
        {
            text = format();
        }
        catch (FormatException)
        {
            failure = "failed: ";
        }

        var content = Indented(prefix, text);
        return failure + Indented(content, "y");

        static string Indented(string content, string text) =>
            text.Length != 0 && (content.Length == 0 || content[content.Length - 1] is '\r' or '\n')
                ? content + "    " + text
                : content + text;
    }

    private static string Actual(string prefix, int capacity, Func<CSharpCodeBuilder, CSharpCodeBuilder> call)
    {
        var builder = new CSharpCodeBuilder(capacity);
        _ = builder.Append(prefix);
        builder.IncrementIndent();
        var failure = "";
        try
        {
            _ = call(builder);
        }
        catch (FormatException)
        {
            failure = "failed: ";
        }

        return failure + builder.Append("y").ToString();
    }

    private sealed class MarkingFormatter : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;

        public string Format(string? format, object? arg, IFormatProvider? formatProvider) => $"<{arg}>";
    }
}
