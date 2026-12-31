namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task ToString_Empty_Should_Return_Empty_String()
    {
        var builder = new CSharpCodeBuilder();

        var result = builder.ToString();

        _ = await Assert.That(result).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task ToString_WithContent_Should_Return_Content()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("Hello World");

        var result = builder.ToString();

        _ = await Assert.That(result).IsEqualTo("Hello World");
    }

    [Test]
    public async Task ToString_WithMultipleAppends_Should_Return_All_Content()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("Hello").Append(" ").Append("World");

        var result = builder.ToString();

        _ = await Assert.That(result).IsEqualTo("Hello World");
    }

    [Test]
    public async Task ToString_WithIndentation_Should_Return_Content_With_Indentation()
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();
        _ = builder.AppendLine().Append("Hello");

        var result = builder.ToString();

        _ = await Assert.That(result).IsEqualTo(Environment.NewLine + "    Hello");
    }

    [Test]
    public async Task ToString_WithTabs_Should_Return_Content_With_Tab_Indentation()
    {
        var builder = new CSharpCodeBuilder { UseTabs = true };
        builder.IncrementIndent();
        _ = builder.AppendLine().Append("Hello");

        var result = builder.ToString();

        _ = await Assert.That(result).IsEqualTo(Environment.NewLine + "\tHello");
    }

    [Test]
    public async Task ToString_AfterClear_Should_Return_Empty_String()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("Hello World");
        _ = builder.Clear();

        var result = builder.ToString();

        _ = await Assert.That(result).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task ToString_Multiple_Calls_Should_Return_Same_Result()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("Hello World");

        var result1 = builder.ToString();
        var result2 = builder.ToString();

        _ = await Assert.That(result1).IsEqualTo("Hello World");
        _ = await Assert.That(result2).IsEqualTo("Hello World");
        _ = await Assert.That(result1).IsEqualTo(result2);
    }

    [Test]
    [Arguments(0, 5, "Hello")]
    [Arguments(0, 4, "Hell")]
    [Arguments(1, 3, "ell")]
    [Arguments(0, 0, "")]
    [Arguments(5, 0, "")]
    public async Task ToString_WithRange_Should_Return_Part_And_Keep_Content(
        int startIndex,
        int length,
        string expected
    )
    {
        var builder = new CSharpCodeBuilder().Append("Hello");

        _ = await Assert.That(builder.ToString(startIndex, length)).IsEqualTo(expected);
        _ = await Assert.That(builder.ToString()).IsEqualTo("Hello");
    }

    [Test]
    [Arguments(-1, 0, "startIndex")]
    [Arguments(6, 0, "startIndex")]
    [Arguments(0, -1, "length")]
    [Arguments(0, 6, "length")]
    [Arguments(5, 1, "length")]
    [Arguments(1, int.MaxValue, "length")]
    public async Task ToString_WithInvalidRange_Should_Throw(int startIndex, int length, string parameterName)
    {
        var builder = new CSharpCodeBuilder(100).Append("Hello");

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => builder.ToString(startIndex, length));

        _ = await Assert.That(exception!.ParamName).IsEqualTo(parameterName);
    }
}
