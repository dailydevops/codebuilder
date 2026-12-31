namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;

// Calls without a provider are a subject of these tests.
#pragma warning disable CA1305, MA0011

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task NewLine_Default_Should_Be_EnvironmentNewLine() =>
        _ = await Assert.That(new CSharpCodeBuilder().NewLine).IsEqualTo(Environment.NewLine);

    [Test]
    [Arguments("\n")]
    [Arguments("\r\n")]
    [Arguments("\r")]
    public async Task NewLine_Set_Should_Be_Used_By_Every_Method(string newLine)
    {
        var builder = new CSharpCodeBuilder { NewLine = newLine };

        _ = builder.AppendXmlDocSummary("First\nSecond").AppendLine("class A");
        using (builder.Scope())
        {
            _ = builder.Append("int a;").Append('\n').Append("int b;").Append("\r\n").Append("int[] c =").AppendLine();
            _ = builder.Append("[").Append("1").Append("]").AppendFormat("int {0};", "d").AppendLine();
        }

        string[] expected =
        [
            "/// <summary>",
            "/// First",
            "/// Second",
            "/// </summary>",
            "class A",
            "{",
            "    int a;",
            "    int b;",
            "    int[] c =",
            "    [",
            "        1",
            "    ]",
            "    int d;",
            "}",
            "",
        ];
        _ = await Assert.That(builder.ToString()).IsEqualTo(string.Join(newLine, expected));
    }

    [Test]
    public async Task NewLine_ChangedBetweenAppends_Should_Apply_To_Following_Lines()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        _ = builder.AppendLine("a").AppendLine();

        builder.NewLine = "\r\n";
        _ = builder.AppendLine("b").AppendLine();

        builder.NewLine = "\r";
        _ = builder.AppendLine("c").AppendLine();

        _ = await Assert.That(builder.ToString()).IsEqualTo("a\n\nb\r\n\r\nc\r\r");
    }

    [Test]
    public async Task NewLine_Clear_Should_Keep_Value()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        _ = builder.AppendLine("a").Clear().AppendLine("b");

        _ = await Assert.That(builder.ToString()).IsEqualTo("b\n");
    }

    [Test]
    public async Task NewLine_Null_Should_Throw_And_Keep_Value()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        _ = Assert.Throws<ArgumentNullException>(() => builder.NewLine = null!);
        _ = await Assert.That(builder.NewLine).IsEqualTo("\n");
    }

    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments("\n\n")]
    [Arguments("\n\r")]
    [Arguments(";\n")]
    public async Task NewLine_Invalid_Should_Throw_And_Keep_Value(string newLine)
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        _ = Assert.Throws<ArgumentException>(() => builder.NewLine = newLine);
        _ = await Assert.That(builder.NewLine).IsEqualTo("\n");
    }
}
