namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments(0L)]
    [Arguments(9L)]
    [Arguments(10L)]
    [Arguments(-1L)]
    [Arguments(1234L)]
    [Arguments((long)int.MaxValue)]
    [Arguments((long)int.MinValue)]
    [Arguments(long.MaxValue)]
    [Arguments(long.MinValue)]
    public async Task Append_Integer_Should_MatchInvariantString(long value)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);
        var line = text + Environment.NewLine;
        var builder = new CSharpCodeBuilder();

        _ = builder.Append(value).AppendLine(value).AppendIf(true, value).AppendLineIf(true, value);
        _ = builder.AppendIf(false, value).AppendLineIf(false, value);
        var expected = text + line + text + line;

        if (value is >= int.MinValue and <= int.MaxValue)
        {
            var number = (int)value;
            _ = builder.Append(number).AppendLine(number).AppendIf(true, number).AppendLineIf(true, number);
            _ = builder.AppendIf(false, number).AppendLineIf(false, number);
            expected += expected;
        }

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task Append_Integer_Should_IgnoreCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NegativeSign = "minus";
        string result;

        try
        {
            CultureInfo.CurrentCulture = culture;
            result = new CSharpCodeBuilder().Append(-1).Append(-2L).ToString();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        _ = await Assert.That(result).IsEqualTo("-1-2");
    }

    [Test]
    public async Task Append_Integer_Should_IndentOnlyAtLineStart()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        _ = builder.Append('{').Append(1).AppendLine(2L).Append(-3);

        _ = await Assert.That(builder.ToString()).IsEqualTo("{\n    12\n    -3");
    }

    [Test]
    public async Task Append_IntegerAroundPowersOfTen_Should_MatchInvariantString()
    {
        var builder = new CSharpCodeBuilder();
        var expected = new StringBuilder();

        for (var power = 1L; ; power *= 10)
        {
            foreach (var value in new[] { power - 1, power, 1 - power, -power })
            {
                _ = builder.Append(value).AppendInterpolated($"|{value}|");
                _ = builder.AppendFormat(CultureInfo.InvariantCulture, "{0}|", value);
                var text = value.ToString(CultureInfo.InvariantCulture);
                _ = expected.Append(text).Append('|').Append(text).Append('|').Append(text).Append('|');
            }

            if (power == 1_000_000_000_000_000_000L)
            {
                break;
            }
        }

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected.ToString());
    }

    [Test]
    [Arguments(0L)]
    [Arguments(-12345L)]
    [Arguments(long.MaxValue)]
    [Arguments(long.MinValue)]
    public async Task Append_Integer_WithLittleSpace_Should_KeepContent(long value)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);

        for (var free = 0; free <= 25; free++)
        {
            var midLine = new CSharpCodeBuilder(64);
            var content = new string('x', midLine.Capacity - free);
            _ = midLine.Append(content).Append(value).Append('y');

            var lineStart = new CSharpCodeBuilder(64) { NewLine = "\n" };
            lineStart.IncrementIndent();
            var line = new string('x', lineStart.Capacity - free - 5);
            _ = lineStart.Append(line).AppendLine().AppendInterpolated($"{value}y");

            _ = await Assert.That(midLine.ToString()).IsEqualTo(content + text + "y");
            _ = await Assert.That(lineStart.ToString()).IsEqualTo("    " + line + "\n    " + text + "y");
        }
    }

    [Test]
    public async Task Append_CharAndSmallIntegers_Should_BindToExpectedOverload()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        _ = builder.Append('x').Append('y', 2).AppendIf(true, 'x').AppendIf(true, 'y', 2);
        _ = builder.AppendLine('x').AppendLine('y', 2).AppendLineIf(true, 'x').AppendLineIf(true, 'y', 2);
        _ = builder.Append((byte)1).Append((short)-2).Append(uint.MaxValue).Append((char)('a' + 1));

        _ = await Assert.That(builder.ToString()).IsEqualTo("xyyxyyx\nyy\nx\nyy\n1-24294967295b");
    }

    [Test]
    public async Task Append_ValueConvertibleToStringAndInt_Should_BindToString()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        var value = new StringAndInt();

        _ = builder.Append(value).AppendIf(true, value).AppendLine(value).AppendLineIf(true, value);

        _ = await Assert.That(builder.ToString()).IsEqualTo("textTexttextTexttextText\ntextText\n");
    }

    private readonly struct StringAndInt
    {
        public static implicit operator string(StringAndInt _) => "textText";

        public static implicit operator int(StringAndInt _) => 1;
    }

    [Test]
    public async Task Append_Integer_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 16);

        var allocated = MeasureAllocatedBytes(() => builder.Append(int.MinValue).Append(long.MinValue));
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }
}
