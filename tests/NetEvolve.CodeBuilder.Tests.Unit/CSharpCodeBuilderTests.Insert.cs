namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Text;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task Insert_AllPositions_Should_Equal_StringBuilder()
    {
        // Lengths around the capacity of 256 cover the move inside the buffer and the growth.
        foreach (var contentLength in new[] { 0, 1, 100, 255, 256 })
        {
            foreach (var count in new[] { 1, 3, 100, 156, 157, 2000 })
            {
                var content = CreateText('a', contentLength);
                var text = CreateText('A', count);
                for (var index = 0; index <= contentLength; index++)
                {
                    var builder = new CSharpCodeBuilder(256).Append(content);

                    var result = builder.Insert(index, text).ToStringAndClear();

                    _ = await Assert.That(result).IsEqualTo(new StringBuilder(content).Insert(index, text).ToString());
                }
            }
        }

        static string CreateText(char first, int length)
        {
            var text = new char[length];
            for (var i = 0; i < length; i++)
            {
                text[i] = (char)(first + (i % 26));
            }

            return new string(text);
        }
    }

    [Test]
    public async Task Insert_WithGrowth_Should_Not_Share_Memory_Between_Builders()
    {
        // No await before the end: the pool hands an array that was returned twice to the same thread twice.
        var first = new CSharpCodeBuilder(1000).Append('a', 1000);
        _ = first.Insert(0, new string('x', 1000)).Insert(0, "y");
        var second = new CSharpCodeBuilder(1000).Append('b', 1000);
        var third = new CSharpCodeBuilder(1000).Append('c', 1000);
        var results = new[] { first.ToString(), second.ToString(), third.ToString() };

        _ = await Assert.That(results[0]).IsEqualTo("y" + new string('x', 1000) + new string('a', 1000));
        _ = await Assert.That(results[1]).IsEqualTo(new string('b', 1000));
        _ = await Assert.That(results[2]).IsEqualTo(new string('c', 1000));
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task Insert_NullOrEmpty_Should_Not_Change_Builder(string? value)
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" }
            .Append("{")
            .Insert(0, value)
            .Insert(2, value);

        _ = await Assert.That(builder.Append("x").ToString()).IsEqualTo("{\n    x");
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => builder.Insert(100, value));
    }

    [Test]
    [Arguments(-1)]
    [Arguments(4)]
    [Arguments(int.MinValue)]
    [Arguments(int.MaxValue)]
    public async Task Insert_InvalidIndex_Should_Throw_And_Keep_Content(int index)
    {
        var builder = new CSharpCodeBuilder().Append("abc");

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => builder.Insert(index, "x"));

        _ = await Assert.That(exception!.ParamName).IsEqualTo("index");
        _ = await Assert.That(builder.Append("def").ToString()).IsEqualTo("abcdef");
    }

    [Test]
    [Arguments("{")]
    [Arguments("}")]
    [Arguments("\n")]
    [Arguments("\0")]
    [Arguments("a\nb")]
    public async Task Insert_AtLineStart_Should_Insert_Text_Unchanged(string value)
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" }.Append("{");

        _ = builder.Insert(builder.Length, value);

        _ = await Assert.That(builder.ToString()).IsEqualTo("{\n" + value);
    }

    [Test]
    [Arguments("{", 0, "x\n", "x\n{\n    y")]
    [Arguments("{", 0, "x", "x{\n    y")]
    [Arguments("{", 1, "x", "{x\n    y")]
    [Arguments("{", 2, "x", "{\nxy")]
    [Arguments("{", 2, "x\n", "{\nx\n    y")]
    [Arguments("a", 0, "x\n", "x\nay")]
    [Arguments("a", 1, "x", "axy")]
    [Arguments("a", 1, "x\r", "ax\r        y")]
    public async Task Insert_Should_Track_LineBreak_Only_At_End(
        string content,
        int index,
        string value,
        string expected
    )
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" }.Append(content);
        if (content is "a")
        {
            builder.IncrementIndent();
            builder.IncrementIndent();
        }

        _ = builder.Insert(index, value).Append("y");

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("x", "xy")]
    [Arguments("x\n", "x\n    y")]
    public async Task Insert_EmptyBuilder_Should_Count_As_End(string value, string expected)
    {
        var released = new CSharpCodeBuilder();
        _ = released.ToStringAndClear();
        foreach (var builder in new[] { new CSharpCodeBuilder(), released })
        {
            builder.IncrementIndent();

            _ = await Assert.That(builder.Insert(0, value).Append("y").ToString()).IsEqualTo(expected);
        }
    }
}
