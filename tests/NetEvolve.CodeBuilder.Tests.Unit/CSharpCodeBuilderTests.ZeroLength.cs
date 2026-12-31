namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Threading.Tasks;

// Calls without a provider are a subject of these tests.
#pragma warning disable CA1305, MA0011

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments("char repeat")]
    [Arguments("char array slice")]
    [Arguments("char pointer")]
    [Arguments("memory slice")]
    [Arguments("span slice")]
    [Arguments("string slice")]
    [Arguments("format")]
    [Arguments("format with provider")]
    [Arguments("format single argument")]
    [Arguments("format two arguments")]
    [Arguments("format three arguments")]
    public async Task Append_ZeroLength_Should_NotWriteIndentation(string overload)
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        AppendNothing(builder, overload);
        _ = builder.AppendLine();

        _ = await Assert.That(builder.ToString().Replace("\r\n", "\n", StringComparison.Ordinal)).IsEqualTo("{\n\n");
    }

    private static unsafe void AppendNothing(CSharpCodeBuilder builder, string overload)
    {
        switch (overload)
        {
            case "char repeat":
                _ = builder.Append('x', 0);
                break;
            case "char array slice":
                _ = builder.Append("abc".ToCharArray(), 1, 0);
                break;
            case "char pointer":
                fixed (char* pointer = "abc")
                {
                    _ = builder.Append(pointer, 0);
                }

                break;
            case "memory slice":
                _ = builder.Append("abc".AsMemory(), 1, 0);
                break;
            case "span slice":
                _ = builder.Append("abc".AsSpan(), 1, 0);
                break;
            case "string slice":
                _ = builder.Append("abc", 1, 0);
                break;
            case "format":
                _ = builder.AppendFormat(CultureInfo.InvariantCulture, "");
                break;
            case "format with provider":
                _ = builder.AppendFormat((IFormatProvider?)null, "{0}", "");
                break;
            case "format two arguments":
                _ = builder.AppendFormat(CultureInfo.InvariantCulture, "{0}{1}", null, "");
                break;
            case "format three arguments":
                _ = builder.AppendFormat(CultureInfo.InvariantCulture, "{0}{1}{2}", null, "", null);
                break;
            default:
                _ = builder.AppendFormat("{0}", (object?)null);
                break;
        }
    }
}
