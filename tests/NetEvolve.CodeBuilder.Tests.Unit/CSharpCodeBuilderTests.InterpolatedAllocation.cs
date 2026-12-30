namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task AppendInterpolated_SpanFormattable_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var value = 123456;
        _ = builder.AppendInterpolated($"{value}{value:X}{value, 10}{value, -10:X}");
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 100; i++)
        {
            _ = builder.AppendInterpolated($"{value}{value:X}{value, 10}{value, -10:X}");
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

    [Test]
    public async Task AppendInterpolated_ValueLargerThanStackBuffer_Should_Append_Completely()
    {
        var builder = new CSharpCodeBuilder();
        var text = new string('x', 300);
        var number = 1;

        _ = builder.AppendInterpolated($"{text, -301}|{number:D300}|{number, 300}|{number, -300:D}|");

        var expected = string.Format(
            CultureInfo.InvariantCulture,
            "{0,-301}|{1:D300}|{1,300}|{1,-300:D}|",
            text,
            number
        );
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendInterpolated_EmptyValues_Should_Not_Append_Indentation()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();
        string? nothing = null;
        int? noNumber = null;

        _ = builder.AppendLine().AppendInterpolated($"{nothing}{string.Empty}{noNumber}{nothing, 0}");

        _ = await Assert.That(builder.ToString()).IsEqualTo(Environment.NewLine);
    }

    [Test]
    public async Task AppendInterpolated_NonFormattableLargerThanStackBuffer_Should_Append_Completely()
    {
        var builder = new CSharpCodeBuilder();
        var value = new System.Text.StringBuilder(new string('x', 300));
        object? nothing = null;

        _ = builder.AppendInterpolated($"{value}|{nothing, 300}|");

        _ = await Assert.That(builder.ToString()).IsEqualTo(new string('x', 300) + "|" + new string(' ', 300) + "|");
    }
}
