// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the keyboard layouts and the layout of the foreground application.</summary>
[NotInParallel]
public sealed class KeyboardLayoutsTests
{
    /// <summary>The input locale identifier of English (United States).</summary>
    private const long English = 0x04090409;

    /// <summary>The language identifier of English (United States).</summary>
    private const int EnglishLanguage = 0x0409;

    /// <summary>The input locale identifier of a German layout with a negative handle.</summary>
    private const long German = unchecked((int)0xF0010407);

    /// <summary>The language identifier of German (Germany).</summary>
    private const int GermanLanguage = 0x0407;

    /// <summary>The time between two checks.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(1D);

    /// <summary>Checks the language of a layout.</summary>
    /// <param name="handle">The input locale identifier.</param>
    /// <param name="languageId">The language identifier.</param>
    /// <param name="culture">The name of the culture, or null.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(English, EnglishLanguage, "en-US")]
    [Arguments(German, GermanLanguage, "de-DE")]
    [Arguments(0L, 0, null)]
    [Arguments(0xFFFFL, 0xFFFF, null)]
    public async Task Layout_HasTheLanguageOfTheLowWordAsync(long handle, int languageId, string? culture)
    {
        KeyboardLayout layout = new(handle);

        await Assert.That(layout.LanguageId).IsEqualTo(languageId);
        await Assert.That(layout.Culture?.Name).IsEqualTo(culture);
    }

    /// <summary>Checks that the layout of the foreground thread is read, and that a missing window or layout is no result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetActive_NeedsAWindowAndALayoutAsync()
    {
        const uint ForegroundThread = 7U;
        var threadId = 0U;
        var handle = English;
        List<uint> threads = [];
        using var scope = KeyboardLayouts.OverrideOperationsForTesting(new(() => threadId, GetLayout, static () => []));

        await Assert.That(KeyboardLayouts.TryGetActive(out var withoutWindow)).IsFalse();
        await Assert.That(withoutWindow).IsEqualTo(default(KeyboardLayout));
        await Assert.That(threads).IsEmpty();

        threadId = ForegroundThread;
        await Assert.That(KeyboardLayouts.TryGetActive(out var active)).IsTrue();
        await Assert.That(active).IsEqualTo(new(English));
        handle = 0L;
        await Assert.That(KeyboardLayouts.TryGetActive(out _)).IsFalse();
        await Assert.That(threads).IsEquivalentTo([ForegroundThread, ForegroundThread], CollectionOrdering.Matching);

        long GetLayout(uint thread)
        {
            threads.Add(thread);
            return handle;
        }
    }

    /// <summary>Checks that a check without a result is no value, and that the same layout after it is no change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveActive_ReportsTheFirstLayoutAndEachChangeAsync()
    {
        long[] handles = [English, 0L, English, German];
        var reads = Zero;
        using var scope = KeyboardLayouts.OverrideOperationsForTesting(new(static () => One, _ => ReadNext(), static () => []));
        var changed = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        List<KeyboardLayout> layouts = [];
        using var subscription = KeyboardLayouts.ObserveActive(Interval).Subscribe(layout =>
        {
            layouts.Add(layout);
            if (layout.Handle == German)
            {
                _ = changed.TrySetResult(layouts.Count);
            }
        });
        _ = await TaskTimeout.WithinAsync(changed.Task, TimeSpan.FromSeconds(Thirty));

        await Assert.That(layouts).IsEquivalentTo([new KeyboardLayout(English), new KeyboardLayout(German)], CollectionOrdering.Matching);

        long ReadNext()
        {
            var index = Math.Min(reads, handles.Length - One);
            reads++;
            return handles[index];
        }
    }

    /// <summary>Checks the stream without an interval, an interval that is too short, and the installed layouts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveActive_UsesTheDefaultIntervalOrRejectsAnInvalidOneAsync()
    {
        using var scope = KeyboardLayouts.OverrideOperationsForTesting(new(static () => One, static _ => German, static () => [English, German]));

        await Assert.That(await FirstSample.ReadAsync(KeyboardLayouts.ObserveActive())).IsEqualTo(new(German));
        await Assert.That(KeyboardLayouts.GetInstalled()).IsEquivalentTo([new KeyboardLayout(English), new KeyboardLayout(German)], CollectionOrdering.Matching);
        await Assert.That(static () => KeyboardLayouts.ObserveActive(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>().WithParameterName("interval");
        await Assert.That(static () => KeyboardLayouts.OverrideOperationsForTesting(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the layouts of this computer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInstalled_OnThisComputer_HasLayoutsWithALanguageAsync()
    {
        var installed = KeyboardLayouts.GetInstalled();
        var hasActive = KeyboardLayouts.TryGetActive(out var active);

        await Assert.That(installed.Count).IsGreaterThan(Zero);
        await Assert.That(installed[Zero].LanguageId).IsNotEqualTo(Zero);
        await Assert.That(hasActive).IsEqualTo(active.Handle != 0L);
    }

    /// <summary>Checks the layout of this thread, and that the foreground thread can be read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetLayout_OfTheCallingThread_HasALanguageAsync()
    {
        _ = KeyboardLayoutNative.GetForegroundThread();
        KeyboardLayout layout = new(KeyboardLayoutNative.GetLayout(0U));

        await Assert.That(layout.LanguageId).IsNotEqualTo(Zero);
    }
}
