namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Buffers;

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments('\n')]
    [Arguments('\r')]
    public async Task Append_Char_RepeatedLineBreak_Should_IndentNextAppend(char lineBreak)
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        var result = builder.Append('{').Append(lineBreak, 2).Append("x").ToString();

        _ = await Assert.That(result).IsEqualTo($"{{\n    {lineBreak}{lineBreak}    x");
    }

    [Test]
    public async Task Append_Memory_ThrowingMemoryManager_Should_LeaveBuilderUnchanged()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        _ = builder.Append('{');
        var expected = builder.ToString();
        using var manager = new ThrowingMemoryManager();
        var memory = manager.Memory;

        _ = Assert.Throws<NotSupportedException>(() => builder.Append(memory));
        _ = Assert.Throws<NotSupportedException>(() => builder.Append(memory, 0, 1));

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task AppendXmlDocException_GenericAndNestedTypes_Should_UseCrefSyntax()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        var result = builder
            .AppendXmlDocException<GenericException<int>>("a")
            .AppendXmlDocException<NestedException>("b")
            .AppendXmlDocException<Outer<int>.Inner>("c")
            .AppendXmlDocException<Outer<int>.GenericInner<string, int>>("d")
            .ToString();

        _ = await Assert
            .That(result)
            .IsEqualTo(
                "/// <exception cref=\"CSharpCodeBuilderTests.GenericException{T}\">a</exception>\n"
                    + "/// <exception cref=\"CSharpCodeBuilderTests.NestedException\">b</exception>\n"
                    + "/// <exception cref=\"CSharpCodeBuilderTests.Outer{TOuter}.Inner\">c</exception>\n"
                    + "/// <exception cref=\"CSharpCodeBuilderTests.Outer{TOuter}.GenericInner{TKey, TValue}\">d</exception>\n"
            );
    }

    // Only their names are used.
#pragma warning disable CA1032, CA1812, RCS1194
    private sealed class GenericException<T> : Exception;

    private sealed class NestedException : Exception;

    private static class Outer<TOuter>
    {
        public sealed class Inner : Exception;

        public sealed class GenericInner<TKey, TValue> : Exception;
    }
#pragma warning restore CA1032, CA1812, RCS1194

    private sealed class ThrowingMemoryManager : MemoryManager<char>
    {
        public override Span<char> GetSpan() => throw new NotSupportedException();

        public override Memory<char> Memory => CreateMemory(1);

        public override MemoryHandle Pin(int elementIndex = 0) => throw new NotSupportedException();

        public override void Unpin() { }

        protected override void Dispose(bool disposing) { }
    }
}
