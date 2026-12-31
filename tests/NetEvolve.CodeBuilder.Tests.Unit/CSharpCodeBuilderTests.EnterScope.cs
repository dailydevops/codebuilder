namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;

public partial class CSharpCodeBuilderTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnterScope_Nested_Should_Match_Scope_Output(bool useTabs)
    {
        var expected = new CSharpCodeBuilder { UseTabs = useTabs };
        using (expected.ScopeLine("public class MyClass"))
        {
            using (expected.ScopeLine(null))
            {
                using (expected.Scope())
                {
                    _ = expected.Append("DoWork();");
                }
            }

            using (expected.Scope()) { }
        }

        var builder = new CSharpCodeBuilder { UseTabs = useTabs };
        using (builder.EnterScopeLine("public class MyClass"))
        {
            using (builder.EnterScopeLine(null))
            {
                using (builder.EnterScope())
                {
                    _ = builder.Append("DoWork();");
                }
            }

            using (builder.EnterScope()) { }
        }

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected.ToString());
    }

    [Test]
    public async Task EnterScope_Exception_In_Body_Should_Close_Scope()
    {
        var builder = new CSharpCodeBuilder();

        try
        {
            using (builder.EnterScope())
            {
                throw new InvalidOperationException();
            }
        }
        catch (InvalidOperationException)
        {
            _ = builder.Append("after");
        }

        var newLine = Environment.NewLine;
        _ = await Assert.That(builder.ToString()).IsEqualTo($"{{{newLine}}}{newLine}after");
    }

    [Test]
    public async Task EnterScope_Dispose_CalledTwice_Should_AppendClosingBraceOnlyOnce()
    {
        var builder = new CSharpCodeBuilder();
        var scope = builder.EnterScope();

        scope.Dispose();
        scope.Dispose();

        _ = await Assert.That(builder.ToString()).IsEqualTo("{" + Environment.NewLine + "}" + Environment.NewLine);
    }

    [Test]
    public async Task EnterScope_Dispose_Copy_Should_AppendClosingBrace_As_Documented()
    {
        var expected = new CSharpCodeBuilder().Append('{').Append('}').Append('}').ToString();

        var builder = new CSharpCodeBuilder();
        var scope = builder.EnterScope();
        var copy = scope;
        scope.Dispose();
        copy.Dispose();

        _ = await Assert.That(builder.ToString()).IsEqualTo(expected);
    }

    [Test]
    public async Task EnterScope_Dispose_Inside_Using_Should_AppendClosingBraceOnlyOnce()
    {
        var builder = new CSharpCodeBuilder();

        using (var scope = builder.EnterScope())
        {
            scope.Dispose();
        }

        _ = await Assert.That(builder.ToString()).IsEqualTo("{" + Environment.NewLine + "}" + Environment.NewLine);
    }

    [Test]
    public async Task EnterScope_Dispose_Default_Should_Not_Throw() =>
        _ = await Assert.That(() => default(CSharpCodeBuilderScope).Dispose()).ThrowsNothing();

    [Test]
    public async Task EnterScope_Using_Should_NotAllocate()
    {
        var builder = new CSharpCodeBuilder(1 << 16);
        using (builder.EnterScopeLine("class A")) { }

        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 100; i++)
        {
            using (builder.EnterScopeLine("class A"))
            {
                using (builder.EnterScope()) { }
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        _ = await Assert.That(allocated).IsEqualTo(0L);
    }
}
