namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments('}')]
    [Arguments(']')]
    public async Task Append_ClosingCharMidLine_Should_StartNewLine(char closing)
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.Append("{").Append("x").Append(closing);

        var expected = $"{{{Environment.NewLine}    x{Environment.NewLine}{closing}{Environment.NewLine}";
        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }
}
