namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    private static string Normalize(CSharpCodeBuilder builder) =>
        builder.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);

    [Test]
    public async Task Append_StringWithEmbeddedLineBreak_Should_IndentFollowingAppend()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        _ = builder.Append("a\n").Append("x");

        _ = await Assert.That(Normalize(builder)).IsEqualTo("{\n    a\n    x");
    }

    [Test]
    public async Task Append_TextOverloadsEndingWithLineBreak_Should_IndentNextAppendOnly()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        _ = builder
            .Append("a\nb\n")
            .Append("c\n".ToCharArray())
            .Append("d\n".AsSpan())
            .Append("e\n".AsMemory())
            .Append("f\n", 0, 2)
            .AppendFormat("{0}\n", "g")
            .Append("h");

        _ = await Assert.That(Normalize(builder)).IsEqualTo("{\n    a\nb\n    c\n    d\n    e\n    f\n    g\n    h");
    }

    [Test]
    public async Task Append_StringEndingWithCarriageReturn_Should_IndentNextAppend()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        _ = builder.Append("a\r").Append("x");

        _ = await Assert.That(Normalize(builder)).IsEqualTo("{\n    a\r    x");
    }

    [Test]
    public async Task AppendFormat_EmptyResultOnEmptyBuilder_Should_AppendNothing()
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendFormat("{0}", string.Empty).Append("x");

        _ = await Assert.That(builder.ToString()).IsEqualTo("x");
    }

#if NET6_0_OR_GREATER
    [Test]
    public async Task AppendInterpolated_SpanEndingWithLineBreak_Should_IndentNextAppend()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        _ = builder.AppendInterpolated($"{"a\n".AsSpan()}").Append("x");

        _ = await Assert.That(Normalize(builder)).IsEqualTo("{\n    a\n    x");
    }

    [Test]
    public async Task AppendInterpolated_EndingWithLineBreak_Should_IndentNextAppendOnly()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        _ = builder.AppendInterpolated($"a\n{"b\n"}c").Append("d").AppendInterpolated($"{"e\n"}").Append("f");

        _ = await Assert.That(Normalize(builder)).IsEqualTo("{\n    a\nb\ncde\n    f");
    }
#endif
}
