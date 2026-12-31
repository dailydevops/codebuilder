namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Threading.Tasks;

// Calls without a provider are a subject of these tests.
#pragma warning disable CA1305, MA0011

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
    public async Task Append_SubsetOverloads_Should_TrackLastCharacterOfSubset()
    {
        const string text = "\na\nb\n";
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");

        // The first subset ends with a line break, the second one ends right before a line break.
        _ = builder
            .Append(text, 1, 2)
            .Append(text, 3, 1)
            .Append(text.ToCharArray(), 1, 2)
            .Append(text.ToCharArray(), 3, 1)
            .Append(text.AsSpan(), 1, 2)
            .Append(text.AsSpan(), 3, 1)
            .Append(text.AsMemory(), 1, 2)
            .Append(text.AsMemory(), 3, 1);
        AppendPointer(builder, text);
        _ = builder.Append("x");

        _ = await Assert.That(Normalize(builder)).IsEqualTo("{\n    a\n    ba\n    ba\n    ba\n    ba\n    bx");

        static unsafe void AppendPointer(CSharpCodeBuilder builder, string text)
        {
            fixed (char* pointer = text)
            {
                _ = builder.Append(pointer + 1, 2).Append(pointer + 3, 1);
            }
        }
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
