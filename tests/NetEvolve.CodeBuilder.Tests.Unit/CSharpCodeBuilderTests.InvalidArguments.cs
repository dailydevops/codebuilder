namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task Append_CharWithInvalidRepeatCount_Should_NotModifyBuilder(int repeatCount) =>
        await AssertNotModified(builder => builder.Append('x', repeatCount), nameof(repeatCount)).ConfigureAwait(false);

    [Test]
    [Arguments(-1, 1, "startIndex")]
    [Arguments(4, 0, "startIndex")]
    [Arguments(0, -1, "charCount")]
    [Arguments(1, 3, "charCount")]
    public async Task Append_CharArrayWithInvalidRange_Should_NotModifyBuilder(
        int startIndex,
        int count,
        string paramName
    ) =>
        await AssertNotModified(builder => builder.Append("abc".ToCharArray(), startIndex, count), paramName)
            .ConfigureAwait(false);

    [Test]
    [Arguments(-1, 1, "startIndex")]
    [Arguments(4, 0, "startIndex")]
    [Arguments(0, -1, "count")]
    [Arguments(1, 3, "count")]
    public async Task Append_StringWithInvalidRange_Should_NotModifyBuilder(
        int startIndex,
        int count,
        string paramName
    ) => await AssertNotModified(builder => builder.Append("abc", startIndex, count), paramName).ConfigureAwait(false);

    [Test]
    [Arguments(-1, 1)]
    [Arguments(4, 0)]
    [Arguments(0, -1)]
    [Arguments(1, 3)]
    public async Task Append_MemoryWithInvalidRange_Should_NotModifyBuilder(int startIndex, int count) =>
        await AssertNotModified(builder => builder.Append("abc".AsMemory(), startIndex, count), "start")
            .ConfigureAwait(false);

    [Test]
    [Arguments(-1, 0, "startIndex", "startIndex")]
    [Arguments(1, 0, "startIndex", "startIndex")]
    [Arguments(0, -1, "count", "charCount")]
    [Arguments(0, 1, "count", "charCount")]
    public async Task Append_EmptySourceWithInvalidRange_Should_NotModifyBuilder(
        int startIndex,
        int count,
        string paramName,
        string charParamName
    )
    {
        await AssertNotModified(builder => builder.Append("", startIndex, count), paramName).ConfigureAwait(false);
        await AssertNotModified(builder => builder.Append(Array.Empty<char>(), startIndex, count), charParamName)
            .ConfigureAwait(false);
        await AssertNotModified(builder => builder.Append(ReadOnlyMemory<char>.Empty, startIndex, count), "start")
            .ConfigureAwait(false);
        // The name comes from Span.Slice: none on .NET, "start" in System.Memory on .NET Framework.
#if NETFRAMEWORK
        const string? sliceParamName = "start";
#else
        const string? sliceParamName = null;
#endif
        await AssertNotModified(builder => builder.Append(ReadOnlySpan<char>.Empty, startIndex, count), sliceParamName)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task Append_EmptySourceWithValidRange_Should_NotModifyBuilder()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");
        var lengthBefore = builder.Length;

        _ = builder
            .Append("", 0, 0)
            .Append(Array.Empty<char>(), 0, 0)
            .Append(ReadOnlyMemory<char>.Empty, 0, 0)
            .Append(ReadOnlySpan<char>.Empty, 0, 0);

        _ = await Assert.That(builder.Length).IsEqualTo(lengthBefore);
    }

    private static async Task AssertNotModified(Action<CSharpCodeBuilder> append, string? paramName)
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("{");
        var lengthBefore = builder.Length;

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => append(builder));

        _ = await Assert.That(exception.ParamName).IsEqualTo(paramName);
        _ = await Assert.That(builder.Length).IsEqualTo(lengthBefore);
    }
}
