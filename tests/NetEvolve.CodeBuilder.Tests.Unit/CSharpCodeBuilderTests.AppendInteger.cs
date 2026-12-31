namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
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
    public async Task Append_CharAndSmallIntegers_Should_BindToExpectedOverload()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        _ = builder.Append('x').Append('y', 2).AppendIf(true, 'x').AppendIf(true, 'y', 2);
        _ = builder.AppendLine('x').AppendLine('y', 2).AppendLineIf(true, 'x').AppendLineIf(true, 'y', 2);
        _ = builder.Append((byte)1).Append((short)-2).Append(uint.MaxValue).Append((char)('a' + 1));

        _ = await Assert.That(builder.ToString()).IsEqualTo("xyyxyyx\nyy\nx\nyy\n1-24294967295b");
    }

    [Test]
    public async Task Append_Integer_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 16);
        _ = builder.Append(int.MinValue).Append(long.MinValue);
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 100; i++)
        {
            _ = builder.Append(int.MinValue).Append(long.MinValue);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }
}
