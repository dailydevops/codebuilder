namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Linq;
using System.Threading.Tasks;

public partial class CSharpCodeBuilderTests
{
    // The lengths cross every step of the inline copy.
    [Test]
    public async Task Append_Should_Copy_TextOfEveryShortLength()
    {
        foreach (var length in Enumerable.Range(0, 70))
        {
            var text = new string(Enumerable.Range(0, length).Select(i => (char)('0' + i)).ToArray());

            var builder = new CSharpCodeBuilder().Append(text).Append(text.AsSpan()).Append('|');

            _ = await Assert.That(builder.ToString()).IsEqualTo(text + text + "|");
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Indentation_Should_Write_FourSpacesPerLevel([Matrix(1, 2, 4, 5, 70, 100)] int indentLevel)
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        for (var i = 0; i < indentLevel; i++)
        {
            builder.IncrementIndent();
        }

        _ = builder.AppendLine("abc").Append('d');

        var indentation = new string(' ', indentLevel * 4);
        _ = await Assert.That(builder.ToString()).IsEqualTo($"{indentation}abc\n{indentation}d");
    }
}
