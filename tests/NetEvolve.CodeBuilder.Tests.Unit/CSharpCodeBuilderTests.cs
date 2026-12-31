namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.Threading.Tasks;
using NetEvolve.Extensions.TUnit;

[TestGroup(nameof(CSharpCodeBuilder))]
public partial class CSharpCodeBuilderTests
{
    private static byte[]? _allocated;

    [Test]
    public async Task MeasureAllocatedBytes_AllocationOnEveryCall_Should_BeReported()
    {
        var allocated = MeasureAllocatedBytes(() => _allocated = new byte[1]);

        _ = await Assert.That(allocated).IsGreaterThanOrEqualTo(100L * IntPtr.Size);
    }

    /// <summary>
    /// Returns the bytes that 100 calls allocate on the current thread, after one call that is not measured.
    /// </summary>
    /// <remarks>
    /// One reading is exact, because the project turns concurrent garbage collection off. Do not repeat the
    /// measurement or extend the warm-up: this would hide allocations of code that is not optimized yet.
    /// </remarks>
    private static long MeasureAllocatedBytes(Action action)
    {
        action();
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 100; i++)
        {
            action();
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
