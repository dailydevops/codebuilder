namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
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
                    var expected = CreateLinesBuilder().AppendLines(first + second + third + "|\r" + first + "\n");
                    var actual = CreateLinesBuilder()
                        .AppendLines($"{first}{second.AsSpan()}{new NonFormattable(third)}|\r{first}\n");

                    _ = await Assert.That(actual.ToString()).IsEqualTo(expected.ToString());
                }
            }
        }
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
        _ = builder.AppendLines(text).AppendLines($"{text}\n{value:X}").AppendText($"{text}");
        var allocated = long.MaxValue;

        // The counter can also change because of tests that run in parallel; a real allocation shows in every attempt.
        for (var attempt = 0; attempt < 5 && allocated != 0; attempt++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var i = 0; i < 100; i++)
            {
                _ = builder.AppendLines(text).AppendLines($"{text}\n{value:X}").AppendText($"{text}");
            }

            allocated = Math.Min(allocated, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

    private sealed class NonFormattable(string? text)
    {
        public override string ToString() => text ?? throw new InvalidOperationException();
    }
}
