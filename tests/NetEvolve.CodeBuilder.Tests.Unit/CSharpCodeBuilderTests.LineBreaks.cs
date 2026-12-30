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
    public async Task Append_TextOverloadsWithEmbeddedLineBreaks_Should_IndentEveryNonEmptyLine()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        _ = builder
            .Append("a\r\n\r\nb\n")
            .Append("c\nd".ToCharArray())
            .Append("\ne".AsSpan())
            .Append("\nf".AsMemory())
            .Append("\ng", 0, 2)
            .AppendFormat("\n{0}", "h\ni");

        _ = await Assert
            .That(Normalize(builder))
            .IsEqualTo("{\n    a\n\n    b\n    c\n    d\n    e\n    f\n    g\n    h\n    i");
    }

#if NET6_0_OR_GREATER
    [Test]
    public async Task AppendInterpolated_WithEmbeddedLineBreaks_Should_IndentEveryLine()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        _ = builder.AppendInterpolated($"a\n{"b\n"}{"c"}");

        _ = await Assert.That(Normalize(builder)).IsEqualTo("{\n    a\n    b\n    c");
    }
#endif
}
