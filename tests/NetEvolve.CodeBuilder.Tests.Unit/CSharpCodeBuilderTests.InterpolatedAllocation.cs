namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
#if !TESTS_NETSTANDARD_BUILD // netstandard2.0 has no ISpanFormattable: these values are formatted as strings.
    [Test]
#if DEBUG
    [Skip("Unoptimized code boxes value types.")]
#endif
    public async Task AppendInterpolated_SpanFormattable_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var value = 123456;

        var allocated = MeasureAllocatedBytes(() =>
            builder.AppendInterpolated($"{value}{value:X}{value, 10}{value, -10:X}")
        );
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }
#endif

    [Test]
#if DEBUG && !TESTS_NETSTANDARD_BUILD
    [Skip("Unoptimized code boxes value types.")]
#endif
    public async Task AppendInterpolated_IntegersAndAlignedStrings_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var number = int.MinValue;
        var big = long.MinValue;
        var text = "text";

        var allocated = MeasureAllocatedBytes(() =>
            builder.AppendLineInterpolated($"{number}{big}{text, 10}{text, -10}")
        );
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }

#if !TESTS_NETSTANDARD_BUILD
    [Test]
#if DEBUG
    [Skip("Unoptimized code boxes value types.")]
#endif
    public async Task AppendInterpolated_NullableValues_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        int? number = 123456;
        Guid? id = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e");
        int? nothing = null;

        // No Guid in AppendLines: .NET itself boxes it, nullable or not, until its formatting code is optimized.
        var allocated = MeasureAllocatedBytes(() =>
            builder
                .AppendInterpolated($"{number}{id:N}{number, 10}{number, -10:X}{nothing}{nothing, 10:X}")
                .AppendLines($"{number}{number, 10}{number, -10:X}{nothing}{nothing, 10:X}")
        );
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }
#endif

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AppendInterpolated_NullableValues_Should_MatchInvariantStringFormat(bool isNull)
    {
        int? number = isNull ? null : 42;
        double? fraction = isNull ? null : 1.5;
        DayOfWeek? day = isNull ? null : DayOfWeek.Friday;
        bool? flag = isNull ? null : true;
        var single = new CSharpCodeBuilder();
        var lines = new CSharpCodeBuilder();

        _ = single.AppendInterpolated(
            $"{number}|{number:X4}|{number, 6}|{number, -6:X4}|{fraction, 5}|{day}|{day, 8}|{day, 3:D}|{flag}|{flag, -6:X}|"
        );
        _ = lines.AppendText(
            $"{number}|{number:X4}|{number, 6}|{number, -6:X4}|{fraction, 5}|{day}|{day, 8}|{day, 3:D}|{flag}|{flag, -6:X}|"
        );

        var expected = string.Format(
            CultureInfo.InvariantCulture,
            "{0}|{0:X4}|{0,6}|{0,-6:X4}|{1,5}|{2}|{2,8}|{2,3:D}|{3}|{3,-6:X}|",
            number,
            fraction,
            day,
            flag
        );
        _ = await Assert.That(single.ToString()).IsEqualTo(expected);
        _ = await Assert.That(lines.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    [Arguments((long)int.MaxValue)]
    [Arguments((long)int.MinValue)]
    [Arguments(long.MaxValue)]
    [Arguments(long.MinValue)]
    public async Task AppendInterpolated_Integer_Should_MatchInvariantString(long value)
    {
        var builder = new CSharpCodeBuilder();
        var number = unchecked((int)value);

        _ = builder.AppendInterpolated($"{value}|{number}|").AppendInterpolated($"{value:D}|{number:D}");

        var expected = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{0}|{1}", value, number);
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("")]
    [Arguments("ab")]
    [Arguments("abcd")]
    [Arguments("abcde")]
    public async Task AppendInterpolated_AlignedString_Should_MatchStringFormat(string text)
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendInterpolated($"{text, 4}|{text, -4}|{text, 40}|{text, -40}|{text, 1}|{text, -1}|");

        var expected = string.Format(CultureInfo.InvariantCulture, "{0,4}|{0,-4}|{0,40}|{0,-40}|{0,1}|{0,-1}|", text);
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendInterpolated_IntegerOrAlignedString_Should_IndentOnlyAtStart()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        builder.IncrementIndent();
        var number = 1;
        var text = "b";
        var line = "c\n";

        _ = builder.AppendLineInterpolated($"{number}\n{number}").AppendLineInterpolated($"{text, 2}\n{text, 2}");
        _ = builder.AppendInterpolated($"{line, -3}").AppendInterpolated($"{line, 3}").AppendInterpolated($"{number}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    1\n1\n     b\n b\n    c\n  c\n    1");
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
