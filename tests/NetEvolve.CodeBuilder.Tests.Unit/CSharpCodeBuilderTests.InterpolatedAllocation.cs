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

    [Test]
    public async Task AppendInterpolated_AtEveryFillLevel_Should_MatchInvariantStringFormat()
    {
        var id = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e");
        var date = new DateTime(2024, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        var number = -1234567;
        for (var length = 1; length <= 300; length++)
        {
            var prefix = new string('x', length);
            var builder = new CSharpCodeBuilder(16).Append(prefix);

            _ = builder.AppendInterpolated($"{number}{number:X8}{id}{date:O}{1.5m}{1.5}{'c'}{number:D300}");

            var expected = string.Format(
                CultureInfo.InvariantCulture,
                "{0}{1}{1:X8}{2}{3:O}1.51.5c{1:D300}",
                prefix,
                number,
                id,
                date
            );
            _ = await Assert.That(builder.ToStringAndClear()).IsEqualTo(expected);
        }
    }

    [Test]
    public async Task AppendInterpolated_EmptyFormatResult_Should_Not_Append_Indentation()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        builder.IncrementIndent();
        var zero = 0;

        _ = builder.AppendLine().AppendInterpolated($"{zero:#}");
        var empty = builder.ToString();
        _ = builder.AppendInterpolated($"{zero:#}{zero}{zero:#}|");

        _ = await Assert.That(empty).IsEqualTo("\n");
        _ = await Assert.That(builder.ToString()).IsEqualTo("\n    0|");
    }

    [Test]
    public async Task AppendInterpolated_ValueEndingWithLineBreak_Should_Indent_NextAppend()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        builder.IncrementIndent();
        var lineBreak = '\n';
        var number = 1;

        _ = builder.AppendInterpolated($"a{lineBreak}{number}{lineBreak}").AppendInterpolated($"{number}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    a\n1\n    1");
    }

    [Test]
    public async Task AppendInterpolated_Should_Reserve_ExpectedLength_Without_ChangingContent()
    {
        var builder = new CSharpCodeBuilder(16);
        builder.IncrementIndent();

        _ = new CSharpInterpolatedStringHandler(5000, 10, builder);
        var capacity = builder.Capacity;
        _ = new CSharpInterpolatedStringHandler(int.MaxValue, int.MaxValue, builder);

        _ = await Assert.That(capacity).IsGreaterThanOrEqualTo(5110);
        _ = await Assert.That(builder.Capacity).IsEqualTo(capacity);
        _ = await Assert.That(builder.Length).IsEqualTo(0);
        _ = await Assert.That(builder.Append("a").ToString()).IsEqualTo("    a");
    }

    [Test]
    public async Task AppendInterpolated_ValueClearingSameBuilder_Should_Not_Write_To_ReturnedMemory()
    {
        // No await before the end: the pool hands the returned array to the next builder on the same thread.
        var builder = new CSharpCodeBuilder(1000);
        var value = new ClearingValue(builder);

        _ = builder.AppendInterpolated($"before {value}|");
        var other = value.Other!.ToString();

        _ = await Assert.That(other).IsEqualTo(new string('o', 1000));
        _ = await Assert.That(builder.ToString()).IsEqualTo("value|");
    }

    private sealed class ClearingValue(CSharpCodeBuilder builder)
#if NET6_0_OR_GREATER
        : ISpanFormattable
#else
        : IFormattable
#endif
    {
        public CSharpCodeBuilder? Other { get; private set; }

        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            _ = builder.ToStringAndClear();
            Other = new CSharpCodeBuilder(1000).Append('o', 1000);
            return "value";
        }

#if NET6_0_OR_GREATER
        public bool TryFormat(
            Span<char> destination,
            out int charsWritten,
            ReadOnlySpan<char> format,
            IFormatProvider? provider
        )
        {
            var text = ToString(null, provider);
            charsWritten = text.Length;
            return text.TryCopyTo(destination);
        }
#endif
    }
}
