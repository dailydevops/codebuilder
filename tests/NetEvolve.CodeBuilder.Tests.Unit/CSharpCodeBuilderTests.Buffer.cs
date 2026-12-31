namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Globalization;
using System.Linq;
using System.Text;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task ToStringAndClear_Should_Return_Content_And_Reset_Builder()
    {
        var builder = new CSharpCodeBuilder { NewLine = "\n" };
        _ = builder.Append("{").Append("first");

        var result = builder.ToStringAndClear();

        _ = await Assert.That(result).IsEqualTo("{\n    first");
        _ = await Assert.That(builder.Length).IsEqualTo(0);
        _ = await Assert.That(builder.Capacity).IsEqualTo(0);
        _ = await Assert.That(builder.ToString()).IsEqualTo(string.Empty);
        _ = await Assert.That(builder.ToStringAndClear()).IsEqualTo(string.Empty);
        _ = await Assert.That(builder.Clear().EnsureCapacity(0).Append("second").ToString()).IsEqualTo("second");
    }

    [Test]
    public async Task ToStringAndClear_Repeated_Should_Not_Share_Memory_Between_Builders()
    {
        // No await before the end: the pool hands an array that was returned twice to the same thread twice.
        var first = new CSharpCodeBuilder(1000);
        _ = first.Append('a', 1000);
        var text = first.ToStringAndClear();
        _ = first.ToStringAndClear();
        _ = first.Append('a', 1000);

        var second = new CSharpCodeBuilder(1000).Append('b', 1000);
        var third = new CSharpCodeBuilder(1000).Append('c', 1000);
        var results = new[] { text, first.ToString(), second.ToString(), third.ToString() };

        _ = await Assert.That(results[0]).IsEqualTo(new string('a', 1000));
        _ = await Assert.That(results[1]).IsEqualTo(new string('a', 1000));
        _ = await Assert.That(results[2]).IsEqualTo(new string('b', 1000));
        _ = await Assert.That(results[3]).IsEqualTo(new string('c', 1000));
    }

    [Test]
    public async Task Spare_Memory_Should_Not_Be_Shared_Between_Builders()
    {
        // No await before the end: the spare array belongs to the thread.
        var released = new CSharpCodeBuilder();
        _ = released.ToStringAndClear();
        _ = released.ToStringAndClear();
        var first = new CSharpCodeBuilder().Append('a');
        var second = new CSharpCodeBuilder().Append('b');

        // Released on another thread, which then hands the array to its own builders only.
        CSharpCodeBuilder? third = null;
        var thread = new System.Threading.Thread(() =>
        {
            _ = second.ToStringAndClear();
            third = new CSharpCodeBuilder().Append('c');
        });
        thread.Start();
        thread.Join();
        var fourth = new CSharpCodeBuilder().Append('d');
        _ = second.Append('e');

        // Growth gives the small array back as well.
        _ = first.Append('a', 1000);
        var fifth = new CSharpCodeBuilder().Append('f');
        var results = new[] { first, second, third!, fourth, fifth }.Select(b => b.ToString()).ToArray();

        _ = await Assert.That(results[0]).IsEqualTo(new string('a', 1001));
        _ = await Assert.That(results[1]).IsEqualTo("e");
        _ = await Assert.That(results[2]).IsEqualTo("c");
        _ = await Assert.That(results[3]).IsEqualTo("d");
        _ = await Assert.That(results[4]).IsEqualTo("f");
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(300)]
    public async Task Append_AllLengths_Should_Equal_StringBuilder(int initialCapacity)
    {
        var source = new char[5000];
        for (var i = 0; i < source.Length; i++)
        {
            source[i] = (char)('0' + (i % 75));
        }

        var text = new string(source);
        var builder = new CSharpCodeBuilder(initialCapacity);
        var expected = new StringBuilder();
        for (var round = 0; round < 2; round++)
        {
            for (var length = 1; length < 70; length++)
            {
                AppendAll(length);
            }

            AppendAll(300);
            AppendAll(4900);
            _ = await Assert.That(builder.Length).IsEqualTo(expected.Length);
            _ = await Assert.That(builder.ToStringAndClear()).IsEqualTo(expected.ToString());
            _ = expected.Clear();
        }

        unsafe void AppendAll(int length)
        {
            var part = text.Substring(9, length);
            _ = builder
                .Append(text, 3, length)
                .Append(source, 5, length)
                .Append(text.AsSpan(7, length))
                .Append(part)
                .Append('-', length)
                .Append('+');
            fixed (char* pointer = text)
            {
                _ = builder.Append(pointer + 11, length);
            }

            _ = expected
                .Append(text, 3, length)
                .Append(text, 5, length)
                .Append(text, 7, length)
                .Append(text, 9, length)
                .Append('-', length)
                .Append('+')
                .Append(text, 11, length);
        }
    }

    [Test]
    public async Task Append_OneRepeatedCharacter_With_Full_Buffer_Should_Grow()
    {
        var builder = new CSharpCodeBuilder();
        var text = new string('a', builder.Capacity);

        _ = builder.Append(text).Append('x', 1).Append('y');

        _ = await Assert.That(builder.ToString()).IsEqualTo(text + "xy");
    }

    [Test]
    public async Task Append_ExceedingMaximumLength_Should_Throw_And_Keep_Content()
    {
        var builder = new CSharpCodeBuilder().Append("abc");

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => builder.Append('x', int.MaxValue));

        _ = await Assert.That(builder.Append("def").ToString()).IsEqualTo("abcdef");
    }

    [Test]
    public async Task AppendFormat_ArgumentUsingSameBuilder_Should_Keep_Both_Texts()
    {
        var builder = new CSharpCodeBuilder();
        var argument = new ReentrantArgument(builder);

        _ = builder.AppendFormat(CultureInfo.InvariantCulture, "outer {0}", argument);

        _ = await Assert.That(builder.ToString()).IsEqualTo("[inner 1]outer value");
    }

    private sealed class ReentrantArgument(CSharpCodeBuilder builder)
    {
        public override string ToString()
        {
            _ = builder.AppendFormat(CultureInfo.InvariantCulture, "[inner {0}]", 1);
            return "value";
        }
    }
}
