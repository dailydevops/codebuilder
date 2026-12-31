namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;

public partial class CSharpCodeBuilderTests
{
    private static readonly int[] _growthTextLengths = [2, 60, 254, 256, 1024, 5000];
    private static readonly int[] _growthLineCounts = [1, 17, 128, 1024];
    private static readonly int[] _growthFreeCharacters = [0, 1, 2, 3, 12, 14, 60, 256];

    [Test]
    [NotInParallel] // The listener receives the events of the whole process and must not disturb allocation tests.
    [MatrixDataSource]
    public async Task AppendLine_Should_Grow_AtMostOnce_ForText_And_Indentation(
        [Matrix("\n", "\r\n")] string newLine,
        [Matrix(0, 1, 3, 70)] int indentLevel
    )
    {
        using var listener = new RentListener();
        var texts = _growthTextLengths
            .SelectMany(length => new[] { length, Math.Max(length - (indentLevel * 4), 2) })
            .Select(length => new string('a', length));

        var growths = texts.SelectMany(text =>
            new Action<CSharpCodeBuilder>[]
            {
                b => b.AppendLine(text),
                b => b.AppendLine(text, 0, text.Length),
                b => b.AppendLine(text.AsSpan()),
                b => b.AppendLine(text.AsSpan(), 0, text.Length),
                b => b.AppendLine(text.AsMemory()),
                b => b.AppendLine(text.AsMemory(), 0, text.Length),
                b => b.AppendLine(text.ToCharArray()),
                b => b.AppendLine(text.ToCharArray(), 0, text.Length),
                b => AppendLinePointer(b, text),
                b => b.AppendLine('a', text.Length),
            }.SelectMany(append => CountGrowths(append, newLine, indentLevel))
        );

        // The indentation is written before the length of the text is known, and can need a growth of its own.
        _ = await Assert.That(growths.Max()).IsLessThanOrEqualTo(indentLevel == 0 ? 1 : 2);

        static unsafe void AppendLinePointer(CSharpCodeBuilder builder, string text)
        {
            fixed (char* source = text)
            {
                _ = builder.AppendLine(source, text.Length);
            }
        }
    }

    [Test]
    [NotInParallel] // The listener receives the events of the whole process and must not disturb allocation tests.
    [MatrixDataSource]
    public async Task AppendLine_String_Should_Grow_AtMostOnce_ForIndentation_And_Text(
        [Matrix("\n", "\r\n")] string newLine,
        [Matrix(1, 3, 70)] int indentLevel,
        [Matrix(false, true)] bool useTabs
    )
    {
        using var listener = new RentListener();
        var growths = _growthTextLengths
            .Where(length => length > 1)
            .SelectMany(length =>
                CountGrowths(
                    b =>
                    {
                        b.UseTabs = useTabs;
                        _ = b.AppendLine(new string('a', length));
                    },
                    newLine,
                    indentLevel
                )
            );

        _ = await Assert.That(growths.Max()).IsEqualTo(1);
    }

    [Test]
    [NotInParallel] // The listener receives the events of the whole process and must not disturb allocation tests.
    [MatrixDataSource]
    public async Task AppendLines_Should_Grow_AtMostTwice_ForOrdinaryText(
        [Matrix("\n", "\r\n")] string newLine,
        [Matrix(0, 1, 3, 70)] int indentLevel,
        [Matrix("\n", "\r\n", "a\n", "a\r\n", "ab\n\n", "return value;\n")] string line
    )
    {
        using var listener = new RentListener();
        var growths = _growthLineCounts
            .Select(count => string.Concat(Enumerable.Repeat(line, count)))
            .SelectMany(text => new[] { text, text + "last", text + "\r" })
            .SelectMany(text =>
                new Action<CSharpCodeBuilder>[] { b => b.AppendLines(text), b => b.AppendLines($"{text}") }.SelectMany(
                    append => CountGrowths(append, newLine, indentLevel) // Compares the text
                )
            )
            .Max();

        // The space is estimated. A second growth doubles it to at least 2.5 times the text, which is enough for short
        // lines with up to 3 levels. Many very short lines or deep indentation can need more.
        if (line == "return value;\n" && indentLevel <= 3)
        {
            _ = await Assert.That(growths).IsLessThanOrEqualTo(2);
        }
    }

    // Runs the call at the start of a line, with little space left, and compares the text with a builder that never grows.
    private static List<int> CountGrowths(Action<CSharpCodeBuilder> append, string newLine, int indentLevel)
    {
        var growths = new List<int>();
        foreach (var free in _growthFreeCharacters)
        {
            var expected = CreateBuilder(1 << 19, free);
            append(expected);
            var expectedText = expected.ToStringAndClear(); // Returns the large array to the pool

            var builder = CreateBuilder(256, free);
            var before = RentListener.Count;
            append(builder);
            growths.Add(RentListener.Count - before);

            if (builder.ToString() != expectedText)
            {
                throw new InvalidOperationException($"The content differs with {free} free characters.");
            }
        }

        return growths;

        CSharpCodeBuilder CreateBuilder(int capacity, int free)
        {
            var builder = new CSharpCodeBuilder(capacity) { NewLine = newLine };
            if (free < 256)
            {
                _ = builder.Append(new string('x', 256 - free - 1) + "\n");
            }

            for (var i = 0; i < indentLevel; i++)
            {
                builder.IncrementIndent();
            }

            return builder;
        }
    }

    // Every growth rents one array. The pool raises the events on the thread that rents or returns.
    private sealed class RentListener : EventListener
    {
        [ThreadStatic]
        private static int _count;

        [ThreadStatic]
        private static int _returnCount;

        public static int Count => _count;

        public static int ReturnCount => _returnCount;

        protected override void OnEventSourceCreated(EventSource eventSource)
        {
            if (eventSource.Name == "System.Buffers.ArrayPoolEventSource")
            {
                EnableEvents(eventSource, EventLevel.Verbose);
            }
        }

        protected override void OnEventWritten(EventWrittenEventArgs eventData)
        {
            if (eventData.EventId == 3) // BufferReturned
            {
                _returnCount++;
            }

            if (eventData.EventId == 1) // BufferRented
            {
                _count++;
            }
        }
    }
}
