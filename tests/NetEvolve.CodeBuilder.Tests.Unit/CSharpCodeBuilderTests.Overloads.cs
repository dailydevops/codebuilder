namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments(null, "")]
    [Arguments("", "")]
    [Arguments("a", "    a")]
    [Arguments("a\r\nb\n\nc", "    a\n    b\n\n    c")]
    [Arguments("a\n", "    a\n")]
    [Arguments("a\r", "    a\r")]
    public async Task AppendText_String_Should_LeaveLastLineOpen(string? text, string expected)
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        builder.IncrementIndent();

        _ = builder.AppendText(text);

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendInterpolated_SpanWithAlignment_Should_Pad()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        builder.IncrementIndent();

        _ = builder.AppendLineInterpolated(
            $"{"ab".AsSpan(), 4}|{"ab".AsSpan(), -4}|{"abc".AsSpan(), 2}|{ReadOnlySpan<char>.Empty, 2}|"
        );
        // An empty span without a width must not indent the empty line.
        _ = builder.AppendLineInterpolated($"{ReadOnlySpan<char>.Empty, 0}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("      ab|ab  |abc|  |\n\n");
    }

    [Test]
    public async Task AppendLines_SpanWithAlignment_Should_Pad()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        builder.IncrementIndent();

        _ = builder.AppendLines($"{"ab".AsSpan(), 4}|{"ab".AsSpan(), -4}|{"a\nb".AsSpan(), 4}|");

        _ = await Assert.That(builder.ToString()).IsEqualTo("      ab|ab  | a\n    b|\n");
    }

    [Test]
    public async Task AppendInterpolatedIf_True_Should_AppendLikeAppendInterpolated()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        builder.IncrementIndent();

        _ = builder.AppendInterpolatedIf(true, $"a{1.5}").AppendLineInterpolatedIf(true, $"b{2}");

        _ = await Assert.That(builder.ToString()).IsEqualTo("    a1.5b2\n");
    }

    [Test]
    public async Task AppendInterpolatedIf_False_Should_NotEvaluateValues()
    {
        var builder = new CSharpCodeBuilder();
        var evaluations = 0;

        _ = builder
            .AppendInterpolatedIf(false, $"a{++evaluations}")
            .AppendLineInterpolatedIf(false, $"b{++evaluations}");

        _ = await Assert.That(evaluations).IsEqualTo(0);
        _ = await Assert.That(builder.Length).IsEqualTo(0);
    }
}
