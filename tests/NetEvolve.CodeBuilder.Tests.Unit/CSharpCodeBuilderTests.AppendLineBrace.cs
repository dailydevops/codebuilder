namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments("{")]
    [Arguments("}")]
    [Arguments("[")]
    [Arguments("]")]
    public async Task AppendLine_BraceString_Should_AppendExactlyOneLineTerminator(string brace)
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendLine(brace);

        _ = await Assert.That(builder.ToString()).IsEqualTo(brace + Environment.NewLine);
    }

    [Test]
    [Arguments('{')]
    [Arguments('}')]
    [Arguments('[')]
    [Arguments(']')]
    public async Task AppendLine_BraceChar_Should_AppendExactlyOneLineTerminator(char brace)
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendLine(brace);

        _ = await Assert.That(builder.ToString()).IsEqualTo(brace + Environment.NewLine);
    }
}
