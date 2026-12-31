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
    [Arguments("a", "    ab")]
    [Arguments("\0", "    b")]
    [Arguments("\n", "|    b")]
    [Arguments("\r", "|    b")]
    [Arguments("\r\n", "|    b")]
    [Arguments("{", "    {|        b")]
    [Arguments("[", "    [|        b")]
    [Arguments("}", "}|b")]
    [Arguments("]", "]|b")]
    [Arguments("{}", "    {}b")]
    [Arguments("[]", "    []b")]
    [Arguments("};", "    };b")]
    public async Task Append_ShortString_Should_HandleOnlySpecialStrings(string value, string expected)
    {
        var builder = new CSharpCodeBuilder();
        builder.IncrementIndent();

        _ = builder.Append(value).Append("b");

        var actual = builder.ToString().Replace(Environment.NewLine, "|", StringComparison.Ordinal);
        _ = await Assert.That(actual).IsEqualTo(expected);
    }

    [Test]
    [Arguments("a", "a|")]
    [Arguments("\0", "|")]
    [Arguments("\n", "||")]
    [Arguments("\r", "||")]
    [Arguments("\r\n", "||")]
    [Arguments("{}", "{}|")]
    public async Task AppendLine_ShortString_Should_AppendLineTerminator(string value, string expected)
    {
        var builder = new CSharpCodeBuilder();

        _ = builder.AppendLine(value);

        var actual = builder.ToString().Replace(Environment.NewLine, "|", StringComparison.Ordinal);
        _ = await Assert.That(actual).IsEqualTo(expected);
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
