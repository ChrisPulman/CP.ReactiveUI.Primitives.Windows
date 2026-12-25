// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the options of the file system monitor.</summary>
public sealed class FileSystemMonitorOptionsTests
{
    /// <summary>The watched folder.</summary>
    private const string Folder = @"C:\Import";

    /// <summary>A name pattern.</summary>
    private const string Pattern = "*.csv";

    /// <summary>The smallest buffer.</summary>
    private const int MinimumBufferSize = 4096;

    /// <summary>The largest buffer.</summary>
    private const int MaximumBufferSize = 65_536;

    /// <summary>Verifies the values of new options.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_SetsDocumentedDefaultsAsync()
    {
        var options = new FileSystemMonitorOptions("Import");

        await Assert.That(options.Directory).IsEqualTo(Path.GetFullPath("Import"));
        await Assert.That(options.Filters.Count).IsEqualTo(0);
        await Assert.That(options.IncludesSubdirectories).IsFalse();
        await Assert.That(options.NotifyFilters)
            .IsEqualTo(NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size);
        await Assert.That(options.BufferSize).IsEqualTo(MaximumBufferSize);
        await Assert.That(options.RetryInterval).IsEqualTo(TimeSpan.FromSeconds(Five));
        _ = await Assert.That(static () => new FileSystemMonitorOptions(null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(static () => new FileSystemMonitorOptions(" ")).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Verifies each method changes a copy, keeps the other values, and does not use the array of the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithMethods_ChangeCopyAsync()
    {
        var first = new FileSystemMonitorOptions(Folder);
        string[] patterns = [Pattern, "*.txt"];
        var second = first.WithFilters(patterns).WithSubdirectories().WithNotifyFilters(NotifyFilters.Security).WithBufferSize(MinimumBufferSize);
        var third = second.WithRetryInterval(TimeSpan.FromSeconds(One));
        patterns[0] = "changed";

        await Assert.That(first.Filters.Count).IsEqualTo(0);
        await Assert.That(first.IncludesSubdirectories).IsFalse();
        await Assert.That(third.Directory).IsEqualTo(Folder);
        await Assert.That(third.Filters).IsEquivalentTo([Pattern, "*.txt"]);
        await Assert.That(third.IncludesSubdirectories).IsTrue();
        await Assert.That(third.NotifyFilters).IsEqualTo(NotifyFilters.Security);
        await Assert.That(third.BufferSize).IsEqualTo(MinimumBufferSize);
        await Assert.That(third.RetryInterval).IsEqualTo(TimeSpan.FromSeconds(One));
        await Assert.That(second.RetryInterval).IsEqualTo(TimeSpan.FromSeconds(Five));
        await Assert.That(third.WithFilters().Filters.Count).IsEqualTo(0);
        await Assert.That(third.WithBufferSize(MaximumBufferSize).BufferSize).IsEqualTo(MaximumBufferSize);
    }

    /// <summary>Verifies wrong values are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithMethods_WrongValues_ThrowAsync()
    {
        var options = new FileSystemMonitorOptions(Folder);

        _ = await Assert.That(() => options.WithFilters(null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(() => options.WithFilters(Pattern, null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(() => options.WithFilters(string.Empty)).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(() => options.WithFilters(Pattern, @"Sub\*.csv")).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(() => options.WithFilters("Sub/*.csv")).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(() => options.WithNotifyFilters(0)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(() => options.WithNotifyFilters((NotifyFilters)OneHundredTwentyEight)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(() => options.WithBufferSize(MinimumBufferSize - 1)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(() => options.WithBufferSize(MaximumBufferSize + 1)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(() => options.WithRetryInterval(TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the patterns against the rules of Windows.</summary>
    /// <param name="name">The name.</param>
    /// <param name="pattern">The pattern.</param>
    /// <param name="isMatch">Whether the name matches.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a.csv", Pattern, true)]
    [Arguments("a.CSV", Pattern, true)]
    [Arguments("a.csvx", Pattern, false)]
    [Arguments("a.csv.csv", Pattern, true)]
    [Arguments("a.csv.csx", Pattern, false)]
    [Arguments("a.csv", "A.CSV", true)]
    [Arguments("a.csv", "a", false)]
    [Arguments("a", "a.csv", false)]
    [Arguments("README", "*.*", true)]
    [Arguments("a.b", "*.*", true)]
    [Arguments("README", "*", true)]
    [Arguments("report1.txt", "report?.txt", true)]
    [Arguments("report.txt", "report?.txt", false)]
    [Arguments("ab", "a*b*", true)]
    [Arguments("axxbyybz", "a*b?", true)]
    [Arguments("axxbyyb", "a*b?", false)]
    [Arguments("a**", "a**", true)]
    [Arguments("mississippi", "*iss*ip*", true)]
    [Arguments("b.csv", "a*", false)]
    public async Task WildcardPattern_FollowsWindowsRulesAsync(string name, string pattern, bool isMatch) =>
        await Assert.That(WildcardPattern.IsMatch(name.AsSpan(), pattern)).IsEqualTo(isMatch);
}
