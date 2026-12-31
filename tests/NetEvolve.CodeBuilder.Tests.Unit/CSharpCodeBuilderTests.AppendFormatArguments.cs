namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;

// The provider-less calls are the subject of these tests.
#pragma warning disable CA1305, MA0011

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task AppendFormat_OneToThreeArguments_Should_KeepMeaningOfExistingCalls()
    {
        var german = CultureInfo.GetCultureInfo("de-DE");
        object?[] two = [1.5, "b"];
        object?[] three = [1.5, "b", "c"];
        string[] strings = ["a", "b"];

        (Func<CSharpCodeBuilder, CSharpCodeBuilder> Call, string Expected)[] cases =
        [
            // Null arguments
            (b => b.AppendFormat("{0}|{1}", null, null), "|"),
            (b => b.AppendFormat("{0}|{1}|{2}", null, null, null), "||"),
            (b => b.AppendFormat(german, "{0}|{1}", null, null), "|"),
            (b => b.AppendFormat(german, "{0}|{1}|{2}", null, null, null), "||"),
            // An explicit array supplies the arguments
            (b => b.AppendFormat("{0}|{1}", two), "1.5|b"),
            (b => b.AppendFormat("{0}|{1}|{2}", three), "1.5|b|c"),
            (b => b.AppendFormat("{0}|{1}", strings), "a|b"),
            (b => b.AppendFormat(german, "{0}|{1}", two), "1,5|b"),
            (b => b.AppendFormat(null, "{0}|{1}", strings), "a|b"),
            (b => b.AppendFormat(german, "{0}", new object?[] { 1.5 }), "1,5"),
            (b => b.AppendFormat(german, "{0}|{1}", strings), "a|b"),
            (b => b.AppendFormat(german, "{0}|", (object?)null), "|"),
            // An array followed by another argument is a single argument
            (b => b.AppendFormat("{0}|{1}", two, "x"), "System.Object[]|x"),
            // A provider as first argument, also as a null literal, is never the format
            (b => b.AppendFormat(german, "{0}", 1.5), "1,5"),
            (b => b.AppendFormat(german, "{0}|{1}", 1.5, "b"), "1,5|b"),
            (b => b.AppendFormat(german, "{0}|{1}|{2}", 1.5, "b", "c"), "1,5|b|c"),
            (b => b.AppendFormat(null, "{0}", "a"), "a"),
            (b => b.AppendFormat(null, "{0}", (object?)null), ""),
            (b => b.AppendFormat(null, "{0}|{1}", "a", "b"), "a|b"),
            (b => b.AppendFormat(null, "{0}|{1}|{2}", "a", "b", "c"), "a|b|c"),
            // A string after the format is an argument
            (b => b.AppendFormat("{0}|{1}", "{1}", 1.5), "{1}|1.5"),
            (b => b.AppendFormat("{0}|{1}|{2}", "{1}", 1.5, "c"), "{1}|1.5|c"),
            // The same with a line terminator
            (b => b.AppendLineFormat("{0}|{1}", null, 1.5), "|1.5\n"),
            (b => b.AppendLineFormat("{0}|{1}|{2}", "a", null, 1.5), "a||1.5\n"),
            (b => b.AppendLineFormat("{0}|{1}", two), "1.5|b\n"),
            (b => b.AppendLineFormat(german, "{0}", 1.5), "1,5\n"),
            (b => b.AppendLineFormat(null, "{0}", "a"), "a\n"),
            (b => b.AppendLineFormat(german, "{0}|{1}", two), "1,5|b\n"),
            (b => b.AppendLineFormat(german, "{0}|{1}", 1.5, "b"), "1,5|b\n"),
            (b => b.AppendLineFormat(german, "{0}|{1}|{2}", 1.5, "b", "c"), "1,5|b|c\n"),
            (b => b.AppendLineFormat(null, "{0}|{1}", "a", "b"), "a|b\n"),
        ];

        foreach (var (call, expected) in cases)
        {
            var result = call(new CSharpCodeBuilder()).ToString();

            _ = await Assert
                .That(result.Replace(Environment.NewLine, "\n", StringComparison.Ordinal))
                .IsEqualTo(expected);
        }
    }

    [Test]
    public async Task AppendFormat_OneToThreeArguments_Should_NotAllocateParamsArray()
    {
        var provider = CultureInfo.InvariantCulture;
        Action<CSharpCodeBuilder>[] calls =
        [
            b => b.AppendFormat("{0}{1}", "x", "y"),
            b => b.AppendFormat("{0}{1}{2}", "x", "y", "z"),
            b => b.AppendFormat(provider, "{0}", "x"),
            b => b.AppendFormat(provider, "{0}{1}", "x", "y"),
            b => b.AppendFormat(provider, "{0}{1}{2}", "x", "y", "z"),
            b => b.AppendLineFormat("{0}{1}", "x", "y"),
            b => b.AppendLineFormat("{0}{1}{2}", "x", "y", "z"),
            b => b.AppendLineFormat(provider, "{0}", "x"),
            b => b.AppendLineFormat(provider, "{0}{1}", "x", "y"),
            b => b.AppendLineFormat(provider, "{0}{1}{2}", "x", "y", "z"),
        ];

        foreach (var call in calls)
        {
            var builder = new CSharpCodeBuilder(1 << 16);
            call(builder);
            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var i = 0; i < 100; i++)
            {
                call(builder);
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            _ = await Assert.That(allocated).IsEqualTo(0L);
        }
    }
}
