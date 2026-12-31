namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task AppendInterpolated_Primitives_Should_MatchInvariantStringFormat()
    {
        object[][] rows =
        [
            [false, 'a', (byte)0, sbyte.MinValue, short.MinValue, (ushort)0, 0u, 0ul, 0, 0L],
            [
                true,
                '\n',
                byte.MaxValue,
                sbyte.MaxValue,
                short.MaxValue,
                ushort.MaxValue,
                uint.MaxValue,
                ulong.MaxValue,
                int.MinValue,
                long.MinValue,
            ],
        ];

        foreach (var row in rows)
        {
            var (flag, letter, b, sb) = ((bool)row[0], (char)row[1], (byte)row[2], (sbyte)row[3]);
            var (s, us, ui, ul, i, l) = (
                (short)row[4],
                (ushort)row[5],
                (uint)row[6],
                (ulong)row[7],
                (int)row[8],
                (long)row[9]
            );
            var single = new CSharpCodeBuilder { NewLine = "\n" };
            var lines = new CSharpCodeBuilder { NewLine = "\n" };

            _ = single.AppendInterpolated(
                $"{flag}{flag, 7}{flag, -7:X}|{letter}{letter, 3}{letter, -3:X}|{b}{b, 30}{b:X2}|{sb}{sb, -30}|{s}{s, 8}|{us}{us, -8}|{ui}{ui, 12}|{ul}{ul, -25}{ul, 100}|{i, 14}{i, -14:D3}|{l, 25}"
            );
            _ = lines.AppendText(
                $"{flag}{flag, 7}{flag, -7:X}|{letter}{letter, 3}{letter, -3:X}|{b}{b, 30}{b:X2}|{sb}{sb, -30}|{s}{s, 8}|{us}{us, -8}|{ui}{ui, 12}|{ul}{ul, -25}{ul, 100}|{i, 14}{i, -14:D3}|{l, 25}"
            );

            var expected = string.Format(
                CultureInfo.InvariantCulture,
                "{0}{0,7}{0,-7:X}|{1}{1,3}{1,-3:X}|{2}{2,30}{2:X2}|{3}{3,-30}|{4}{4,8}|{5}{5,-8}|{6}{6,12}|{7}{7,-25}{7,100}|{8,14}{8,-14:D3}|{9,25}",
                row
            );
            _ = await Assert.That(single.ToString()).IsEqualTo(expected);
            _ = await Assert.That(lines.ToString()).IsEqualTo(expected);
        }
    }

    // Only this build formats these values itself. The .NET 8 and later formatting boxes them until it is optimized.
#if TESTS_NETSTANDARD_BUILD
    [Test]
#if DEBUG && NETFRAMEWORK
    [Skip("Unoptimized code boxes value types.")]
#endif
    public async Task AppendInterpolated_Primitives_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 20);
        var (flag, letter, small) = (true, 'a', (byte)200);
        var (s, us, ui, ul, i) = ((short)-12345, (ushort)54321, uint.MaxValue, ulong.MaxValue, int.MinValue);

        var allocated = MeasureAllocatedBytes(() =>
            builder
                .AppendInterpolated($"{flag}{letter}{small}{s}{us}{ui}{ul}{letter, 3}{ul, 25}{i, -14}")
                .AppendText($"{flag}{letter}{small}{s}{us}{ui}{ul}{letter, 3}{ul, 25}{i, -14}")
        );
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }
#endif

    [Test]
    public async Task AppendInterpolated_ToStringValueLargerThanStackBuffer_Should_Format_Once()
    {
        var builder = new CSharpCodeBuilder();
        var value = new CountingValue(new string('x', 300));

        _ = builder.AppendInterpolated($"{value}").AppendText($"{value}");

        _ = await Assert.That(value.Calls).IsEqualTo(2);
        _ = await Assert.That(builder.Length).IsEqualTo(600);
    }

    [Test]
    public async Task AppendFormat_LargeResult_Should_Not_Keep_Format_Buffer()
    {
        var builder = new CSharpCodeBuilder(1 << 22);
        var format = "{0}" + new string('x', 10_000);
        object value = 'v';

        var allocated = MeasureAllocatedBytes(() => builder.AppendFormat(CultureInfo.InvariantCulture, format, value));

        _ = await Assert.That(allocated).IsGreaterThanOrEqualTo(100L * 10_000 * sizeof(char));
    }

    // Fails without the doubling on .NET Framework only: the pool of modern .NET rounds these sizes up itself.
    [Test]
    public async Task EnsureCapacity_Growing_Should_AtLeastDouble_Capacity()
    {
        var builder = new CSharpCodeBuilder().EnsureCapacity(2_000_000);
        var capacity = builder.Capacity;

        _ = builder.EnsureCapacity(capacity + 1);

        _ = await Assert.That(builder.Capacity).IsGreaterThanOrEqualTo(capacity * 2);
    }

    private sealed class CountingValue(string text)
    {
        public int Calls { get; private set; }

        public override string ToString()
        {
            Calls++;
            return text;
        }
    }
}
