namespace NetEvolve.CodeBuilder.Tests.Unit;

using System;
using System.IO;
using System.Linq;
using System.Reflection;

public partial class CSharpCodeBuilderTests
{
    [Test]
    public async Task Readme_Should_Mention_Every_Public_Method(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var directory = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(directory, "README.md")))
        {
            directory = Path.GetDirectoryName(directory) ?? throw new FileNotFoundException("README.md not found.");
        }

        var readme = await File.ReadAllTextAsync(Path.Combine(directory, "README.md"), cancellationToken)
            .ConfigureAwait(false);
        var reference = readme[readme.IndexOf("API Reference", StringComparison.Ordinal)..];
        var missing = typeof(CSharpCodeBuilder)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<ObsoleteAttribute>() is null)
            .Select(m => m.Name)
            .Distinct(StringComparer.Ordinal)
            .Where(n =>
                !reference.Contains(n + "(", StringComparison.Ordinal)
                && !reference.Contains(n + "<", StringComparison.Ordinal)
            )
            .ToArray();

        _ = await Assert.That(missing).IsEmpty();
    }
}
