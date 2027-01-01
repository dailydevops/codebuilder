#if NET8_0_OR_GREATER
namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Linq;
using System.Text;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task AppendFormat_CompositeFormat_Should_FormatAllArguments()
    {
        var german = CultureInfo.GetCultureInfo("de-DE");
        var one = CompositeFormat.Parse("{{{0:N1}}}");
        var two = CompositeFormat.Parse("{0:N1}|{1,3}");
        var three = CompositeFormat.Parse("{0:N1}|{1,3}|{2}");
        object?[] args = [1.5, "b", null];

        (Func<CSharpCodeBuilder, CSharpCodeBuilder> Call, string Expected)[] cases =
        [
            (b => b.AppendFormat(german, one, 1.5), "    {1,5}"),
            (b => b.AppendFormat(german, two, 1.5, "b"), "    1,5|  b"),
            (b => b.AppendFormat(german, three, 1.5, "b", 'c'), "    1,5|  b|c"),
            (b => b.AppendFormat(german, three, args), "    1,5|  b|"),
            (b => b.AppendFormat(null, CompositeFormat.Parse("{0}"), "a"), "    a"),
            (b => b.AppendFormat(null, CompositeFormat.Parse("{0}\n"), "a").Append("y"), "    a\n    y"),
            (b => b.AppendFormat(german, CompositeFormat.Parse(""), 1), ""),
        ];

        foreach (var (call, expected) in cases)
        {
            var builder = new CSharpCodeBuilder();
            builder.IncrementIndent();

            _ = await Assert.That(call(builder).ToString()).IsEqualTo(expected);
        }
    }

    [Test]
    public async Task AppendFormat_CompositeFormat_FailedCall_Should_NotModifyBuilder()
    {
        var format = CompositeFormat.Parse("partial {0} {5}");
        var provider = CultureInfo.InvariantCulture;

        await AssertFailedFormatKeepsState(b => b.AppendFormat(provider, format, 1));
        await AssertFailedFormatKeepsState(b => b.AppendFormat(provider, format, 1, 2));
        await AssertFailedFormatKeepsState(b => b.AppendFormat(provider, format, 1, 2, 3));
        await AssertFailedFormatKeepsState(b => b.AppendFormat(provider, format, 1, 2, 3, 4));
        await AssertFailedFormatKeepsState(b => b.AppendFormat(provider, (CompositeFormat)null!, 1));
    }

    [Test]
    public async Task AppendFormat_CompositeFormat_ArgumentReleasingBuffer_Should_AppendToNewBuffer()
    {
        var builder = new CSharpCodeBuilder();
        _ = builder.Append("content");
        var argument = new ReleasingArgument(builder);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, CompositeFormat.Parse("outer {0}"), argument);
        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "|outer {0}", argument);

        _ = await Assert.That(argument.Released).IsEqualTo("contentouter x");
        _ = await Assert.That(builder.ToString()).IsEqualTo("|outer x");
    }

    [Test]
    public async Task AppendLineFormat_CompositeFormat_Should_AppendLine()
    {
        var german = CultureInfo.GetCultureInfo("de-DE");
        var one = CompositeFormat.Parse("{0:N1}");
        var two = CompositeFormat.Parse("{0:N1}|{1}");
        var three = CompositeFormat.Parse("{0:N1}|{1}|{2}");
        object?[] args = [1.5, "b", 'c'];
        var builder = new CSharpCodeBuilder { NewLine = "\n" };

        // A null provider must not be taken for the format of AppendLineFormat(string, object, object).
        _ = builder
            .AppendLineFormat(null, CompositeFormat.Parse("{0}"), "a")
            .AppendLineFormat(german, one, 1.5)
            .AppendLineFormat(german, two, 1.5, "b")
            .AppendLineFormat(german, three, 1.5, "b", 'c')
            .AppendLineFormat(german, three, args);

        _ = await Assert.That(builder.ToString()).IsEqualTo("a\n1,5\n1,5|b\n1,5|b|c\n1,5|b|c\n");
    }

#if !TESTS_NATIVE_AOT // Reads attributes with reflection, which trimming does not support.
    // Without the priority, a null literal as format is ambiguous between string and CompositeFormat.
    [Test]
    [Arguments(nameof(CSharpCodeBuilder.AppendFormat))]
    [Arguments(nameof(CSharpCodeBuilder.AppendLineFormat))]
    public async Task AppendFormat_StringOverloadsWithProvider_Should_HavePriority(string method)
    {
        var priorities = typeof(CSharpCodeBuilder)
            .GetMethods()
            .Where(m => m.Name == method)
            .Where(m =>
                m.GetParameters() is [{ } first, { } second, ..]
                && first.ParameterType == typeof(IFormatProvider)
                && second.ParameterType == typeof(string)
            )
            .Select(m =>
                m.GetCustomAttributes(false)
                    .Where(a => a.GetType().Name == "OverloadResolutionPriorityAttribute")
                    .Select(a => a.GetType().GetProperty("Priority")?.GetValue(a))
                    .SingleOrDefault()
            )
            .ToArray();

        _ = await Assert.That(priorities).IsEquivalentTo(new object?[] { 1, 1, 1, 1 });
    }
#endif

    private sealed class ReleasingArgument(CSharpCodeBuilder builder)
    {
        public string Released { get; private set; } = "";

        public override string ToString()
        {
            Released += builder.ToStringAndClear();
            return "x";
        }
    }
}
#endif
