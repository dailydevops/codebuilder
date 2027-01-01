namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Buffers;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task Append_PointerLongerThanMaximum_Should_Throw_And_Keep_Content()
    {
        var builder = new CSharpCodeBuilder().Append("abc");

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => AppendTooLong(builder));

        _ = await Assert.That(builder.ToString()).IsEqualTo("abc");

        static unsafe void AppendTooLong(CSharpCodeBuilder target)
        {
            fixed (char* pointer = "x")
            {
                _ = target.Append(pointer, int.MaxValue);
            }
        }
    }

    [Test]
    [NotInParallel] // The listener receives the events of the whole process and must not disturb allocation tests.
    public async Task ToStringAndClear_Should_Return_Memory_To_Pool()
    {
        using var listener = new RentListener();
        var builder = new CSharpCodeBuilder(1000);
        var before = RentListener.ReturnCount;

        _ = builder.ToStringAndClear();
        var returned = RentListener.ReturnCount - before;

        _ = await Assert.That(returned).IsEqualTo(1);
    }

    [Test]
    public async Task Growth_Should_Double_Capacity()
    {
        // The pool rounds up to powers of two, which hides the doubling from the public members for every practical size.
        var method = typeof(CodeBuilderBase).GetMethod(
            "GetCapacityFor",
            BindingFlags.Instance | BindingFlags.NonPublic
        )!;
        var builder = new CSharpCodeBuilder(1024);

        var capacity = (int)method.Invoke(builder, [1, "count"])!;

        _ = await Assert.That(capacity).IsEqualTo(builder.Capacity * 2);
    }

#if NET6_0_OR_GREATER
    [Test]
    public async Task AppendInterpolated_StructClearingSameBuilder_Should_Not_Write_To_ReturnedMemory()
    {
        // No await before the end: the pool hands the returned array to the next builder on the same thread.
        var builder = new CSharpCodeBuilder(1000);
        var inner = new ClearingValue(builder);

        _ = builder.AppendInterpolated($"before {new ClearingStruct(inner)}|");
        var other = inner.Other!.ToString();

        _ = await Assert.That(other).IsEqualTo(new string('o', 1000));
        _ = await Assert.That(builder.ToString()).IsEqualTo("value|");
    }

    private readonly struct ClearingStruct(ClearingValue inner) : ISpanFormattable
    {
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            inner.ToString(format, formatProvider);

        public bool TryFormat(
            Span<char> destination,
            out int charsWritten,
            ReadOnlySpan<char> format,
            IFormatProvider? provider
        ) => inner.TryFormat(destination, out charsWritten, format, provider);
    }
#endif

    [Test]
    public async Task AppendLines_Interpolated_LongValues_Should_MatchStringFormat()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        var number = 1;
        var text = new System.Text.StringBuilder(new string('x', 300)).Append('\n').Append('y', 300);

        _ = builder.AppendText($"{number:D300}|{text}");

        var expected = string.Format(CultureInfo.InvariantCulture, "{0:D300}|{1}", number, text);
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendLines_Interpolated_AlignmentWithoutFormat_Should_MatchStringFormat()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        var number = 42;
        var text = "ab";
        var fraction = 1.5;

        _ = builder.AppendText(
            $"{number, 6}|{number, -6}|{text, 6}|{text, -6}|{fraction, 6}|{fraction, -6}|{text, 1}|"
        );

        var expected = string.Format(
            CultureInfo.InvariantCulture,
            "{0,6}|{0,-6}|{1,6}|{1,-6}|{2,6}|{2,-6}|{1,1}|",
            number,
            text,
            fraction
        );
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

#if TESTS_NETSTANDARD_BUILD
    // The netstandard2.0 build searches with its own loop on .NET Framework only, which no test on Linux would reach.
    [Test]
    public async Task ScanForLineTerminator_Should_Match_IndexOfAny()
    {
        var scan = typeof(CSharpCodeBuilder).GetMethod(
            "ScanForLineTerminator",
            BindingFlags.Static | BindingFlags.NonPublic
        )!;
        char[] terminators = ['\r', '\n', '\u0085', '\u2028', '\u2029'];
        var mismatches = 0;

        // Characters on both sides of the quick check, with and without a terminator at every position.
        foreach (var filler in new[] { 'a', '\t', 'é' })
        {
            for (var length = 0; length <= 13; length++)
            {
                var plain = new string(filler, length);
                Compare(plain);
                for (var position = 0; position < length; position++)
                {
                    foreach (var terminator in terminators)
                    {
                        Compare(plain.Remove(position, 1).Insert(position, terminator.ToString()));
                    }
                }
            }
        }

        _ = await Assert.That(mismatches).IsEqualTo(0);

        void Compare(string value)
        {
            for (var start = 0; start <= value.Length; start++)
            {
                mismatches += (int)scan.Invoke(null, [value, start])! == value.IndexOfAny(terminators, start) ? 0 : 1;
            }
        }
    }
#endif
}
