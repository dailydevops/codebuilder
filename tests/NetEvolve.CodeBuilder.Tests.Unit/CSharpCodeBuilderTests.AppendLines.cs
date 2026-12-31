namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    private static CSharpCodeBuilder CreateLinesBuilder(string newLine = "\n")
    {
        var builder = new CSharpCodeBuilder { NewLine = newLine };
        builder.IncrementIndent();
        return builder;
    }

    [Test]
    [Arguments(null, "\n")]
    [Arguments("", "\n")]
    [Arguments("a", "    a\n")]
    [Arguments("a\nb\r\nc", "    a\n    b\n    c\n")]
    [Arguments("a\n", "    a\n\n")]
    [Arguments("\n\r\na\n\nb", "\n\n    a\n\n    b\n")]
    [Arguments("  a\n    b", "      a\n        b\n")]
    [Arguments("{\n}\n[\n]", "    {\n    }\n    [\n    ]\n")]
    [Arguments("a\rb", "    a\rb\n")]
    [Arguments("a\r", "    a\r\n")]
    [Arguments("a\r\r\nb", "    a\r\n    b\n")]
    public async Task AppendLines_Text_Should_Indent_Every_Line(string? text, string expected)
    {
        var builder = CreateLinesBuilder();
        var interpolated = CreateLinesBuilder();

        _ = builder.AppendLines(text);
        _ = interpolated.AppendLines($"{text}");

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
        _ = await Assert.That(interpolated.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("\r\n")]
    [Arguments("\r")]
    public async Task AppendLines_Should_Use_NewLine_And_Tabs(string newLine)
    {
        var builder = CreateLinesBuilder(newLine);
        builder.UseTabs = true;

        _ = builder.AppendLines("a\n\r\nb").Append("c");

        _ = await Assert.That(builder.ToString()).IsEqualTo($"\ta{newLine}{newLine}\tb{newLine}\tc");
    }

    [Test]
    public async Task AppendLines_MidLine_Should_Continue_Line_And_Keep_IndentLevel()
    {
        var builder = CreateLinesBuilder();

        _ = builder.Append("x = ").AppendLines("a\n{\nb").Append("c");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    x = a\n    {\n    b\n    c");
    }

    [Test]
    public async Task AppendLines_InterpolatedParts_Should_Equal_Finished_Text()
    {
        string[] parts = ["", "\r", "\n", "\r\n", "a", "\ra", "a\r", "\n\r", "b\nc"];

        foreach (var first in parts)
        {
            foreach (var second in parts)
            {
                foreach (var third in parts)
                {
                    var text = first + second + third + "|\r" + first + "\n";
                    var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
                    var expected = string.Concat(lines.Select(line => line.Length == 0 ? "\n" : $"    {line}\n"));

                    var finished = CreateLinesBuilder().AppendLines(text);
                    var strings = CreateLinesBuilder().AppendLines($"{first}{second}{third}|\r{first}\n");
                    var mixed = CreateLinesBuilder()
                        .AppendLines($"{first}{second.AsSpan()}{new NonFormattable(third)}|\r{first}\n");

                    _ = await Assert.That(finished.ToString()).IsEqualTo(expected);
                    _ = await Assert.That(strings.ToString()).IsEqualTo(expected);
                    _ = await Assert.That(mixed.ToString()).IsEqualTo(expected);
                }
            }
        }
    }

    [Test]
    [Arguments("", "    -5\n")]
    [Arguments("\r", "    \r-5\n")]
    [Arguments("a\r", "    a\r-5\n")]
    [Arguments("a\n\r", "    a\n    \r-5\n")]
    [Arguments("a\r\n", "    a\n    -5\n")]
    public async Task AppendLines_IntegerAfterLineBreak_Should_Indent_Line_Once(string text, string expected)
    {
        var builder = CreateLinesBuilder().AppendLines($"{text}{-5}");

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(0L)]
    [Arguments(-5L)]
    [Arguments(long.MaxValue)]
    [Arguments(long.MinValue)]
    public async Task AppendLines_IntegersAndAlignedStrings_Should_Equal_Finished_Text(long number)
    {
        string[] parts = ["", "\r", "\n", "\r\n", "a", "\ra", "a\r", "\n\r", "b\nc", "longer"];
        var small = unchecked((int)number);
        var digits = number.ToString(CultureInfo.InvariantCulture);
        var smallDigits = small.ToString(CultureInfo.InvariantCulture);

        foreach (var first in parts)
        {
            foreach (var second in parts)
            {
                var integers = CreateLinesBuilder().AppendLines($"{first}{number}{second}{small}{first}");
                var right = CreateLinesBuilder()
                    .AppendLines($"{first}{second, 4}{new NonFormattable(second), 4}{number}{first, 4}");
                var left = CreateLinesBuilder()
                    .AppendLines($"{first}{second, -4}{new NonFormattable(second), -4}{number}{first, -4}");

                _ = await Assert
                    .That(integers.ToString())
                    .IsEqualTo(
                        CreateLinesBuilder().AppendLines(first + digits + second + smallDigits + first).ToString()
                    );
                _ = await Assert
                    .That(right.ToString())
                    .IsEqualTo(
                        CreateLinesBuilder()
                            .AppendLines(first + second.PadLeft(4) + second.PadLeft(4) + digits + first.PadLeft(4))
                            .ToString()
                    );
                _ = await Assert
                    .That(left.ToString())
                    .IsEqualTo(
                        CreateLinesBuilder()
                            .AppendLines(first + second.PadRight(4) + second.PadRight(4) + digits + first.PadRight(4))
                            .ToString()
                    );
            }
        }
    }

    [Test]
    public async Task AppendLines_AlignedNullString_Should_Write_Padding()
    {
        string? nothing = null;

        var builder = CreateLinesBuilder().AppendLines($"{nothing, 3}|\n{nothing, -3}|{nothing, 0}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("       |\n       |\n");
    }

    [Test]
    public async Task AppendLines_FullBuffer_Should_Grow_At_Every_Position()
    {
        for (var filled = 0; filled <= 16; filled++)
        {
            var prefix = new string('x', filled) + "|";
            var builder = new CSharpCodeBuilder(16) { NewLine = "\n" };

            _ = builder.Append(prefix).AppendLines("ab\r\ncd\re\n\nf\r");

            _ = await Assert.That(builder.ToString()).IsEqualTo(prefix + "ab\ncd\re\n\nf\r\n");
        }
    }

    // These values are written directly into the buffer on .NET 8 and later.
    [Test]
    [Arguments("", "    7|1.5\n")]
    [Arguments("a\n", "    a\n    7|1.5\n")]
    [Arguments("a", "    a7|1.5\n")]
    [Arguments("a\r", "    a\r7|1.5\n")]
    public async Task AppendLines_PrimitiveValues_Should_Indent_Line_Once(string text, string expected)
    {
        uint number = 7;
        var fraction = 1.5;

        var builder = CreateLinesBuilder().AppendLines($"{text}{number}|{fraction}");

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendLines_LineBreakCharacters_Should_Still_Separate_Lines()
    {
        var builder = CreateLinesBuilder().AppendLines($"a{'\n'}b{new DateTime(2026, 1, 2):'\n'yyyy}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    a\n    b\n    2026\n");
    }

    [Test]
    public async Task AppendLines_InterpolatedValues_Should_Use_Format_And_InvariantCulture()
    {
        var builder = CreateLinesBuilder();
        var value = 1234.5m;
        int? number = 255;
        object date = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        string? nothing = null;

        _ = builder.AppendLines(
            $$"""
            {
                {{value:N1}}|{{number:X}}|{{number, 5:X}}|{{"a", -3}}|{{date:yyyy}}
            {{nothing}}
            }
            """
        );

        _ = await Assert.That(builder.ToString()).IsEqualTo("    {\n        1,234.5|FF|   FF|a  |2026\n\n    }\n");
    }

    [Test]
    public async Task AppendLines_ValueThrows_Should_Keep_Previous_Parts()
    {
        var builder = CreateLinesBuilder();

        _ = await Assert
            .That(() => builder.AppendLines($"a\nb{new NonFormattable(null)}c"))
            .Throws<InvalidOperationException>();
        _ = builder.AppendLines("d");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    a\n    bd\n");
    }

    [Test]
    public async Task AppendText_Should_Leave_Last_Line_Open()
    {
        var builder = CreateLinesBuilder();
        var name = "Foo";

        _ = builder
            .AppendText($"{string.Empty}")
            .AppendText($"// {name}\nclass {name}")
            .AppendText($" : {name}Base\n")
            .AppendText($"{{\n}}\r")
            .Append("x");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    // Foo\n    class Foo : FooBase\n    {\n    }\r    x");
    }

    [Test]
    public async Task AppendLines_Should_Reserve_ExpectedLength_Without_ChangingContent()
    {
        var builder = new CSharpCodeBuilder(16);
        builder.IncrementIndent();

        _ = new CSharpLinesInterpolatedStringHandler(5000, 10, builder);

        _ = await Assert.That(builder.Capacity).IsGreaterThanOrEqualTo(5110);
        _ = await Assert.That(builder.Length).IsEqualTo(0);
        _ = await Assert.That(builder.Append("a").ToString()).IsEqualTo("    a");
    }

    [Test]
    public async Task AppendLines_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var text = "a\r\n\nb";
        var value = 123456;

        var allocated = MeasureAllocatedBytes(() =>
            builder
                .AppendLines(text)
#if TESTS_NETSTANDARD_BUILD
                .AppendLines($"{text}\n{value}") // A format needs a string without ISpanFormattable.
#else
                .AppendLines($"{text}\n{value:X}")
#endif
                .AppendText($"{text}")
        );
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

    private sealed class NonFormattable(string? text)
    {
        public override string ToString() => text ?? throw new InvalidOperationException();
    }
}
