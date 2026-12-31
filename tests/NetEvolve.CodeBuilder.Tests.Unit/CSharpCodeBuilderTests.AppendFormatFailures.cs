namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Runtime.CompilerServices;

// The provider-less and malformed-format calls are the subject of these tests.
#pragma warning disable CA1305, CA2241, MA0011

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments(null)]
    [Arguments("{")]
    [Arguments("partial {0} {5}")]
    public async Task AppendFormat_FailedCall_Should_NotModifyBuilder(string? format)
    {
        Action<CSharpCodeBuilder>[] calls =
        [
            builder => builder.AppendFormat(format!, 1),
            builder => builder.AppendFormat(format!, 1, 2),
            builder => builder.AppendFormat(format!, 1, 2, 3),
            builder => builder.AppendFormat(format!, 1, 2, 3, 4),
            builder => builder.AppendFormat(CultureInfo.InvariantCulture, format!, 1),
            builder => builder.AppendFormat(CultureInfo.InvariantCulture, format!, 1, 2),
            builder => builder.AppendFormat(CultureInfo.InvariantCulture, format!, 1, 2, 3),
            builder => builder.AppendLineFormat(format!, 1),
            builder => builder.AppendLineFormat(format!, 1, 2),
            builder => builder.AppendLineFormat(format!, 1, 2, 3),
            builder => builder.AppendLineFormat(CultureInfo.InvariantCulture, format!, 1),
            builder => builder.AppendLineFormat(CultureInfo.InvariantCulture, format!, 1, 2),
            builder => builder.AppendLineFormat(CultureInfo.InvariantCulture, format!, 1, 2, 3),
        ];

        foreach (var call in calls)
        {
            await AssertFailedFormatKeepsState(call);
        }
    }

    [Test]
    public async Task AppendFormat_FailedFormattable_Should_NotModifyBuilder()
    {
        var formattable = FormattableStringFactory.Create("partial {0} {5}", 1);

        await AssertFailedFormatKeepsState(builder => builder.AppendFormat(formattable));
        await AssertFailedFormatKeepsState(builder => builder.AppendLineFormat(formattable));
    }

    private static async Task AssertFailedFormatKeepsState(Action<CSharpCodeBuilder> call)
    {
        // Once at the start of an indented line, once in the middle of a line.
        foreach (var prefix in new[] { "x\n", "x" })
        {
            var builder = new CSharpCodeBuilder();
            _ = builder.Append(prefix);
            builder.IncrementIndent();

            _ = Assert.Throws<Exception>(() => call(builder));

            _ = await Assert.That(builder.ToString()).IsEqualTo(prefix);

            var expected = prefix[prefix.Length - 1] == '\n' ? prefix + "    x" : prefix + "x";
            _ = await Assert.That(builder.Append("x").ToString()).IsEqualTo(expected);
        }
    }
}
