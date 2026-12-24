// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Collections.Concurrent;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies values that depend on registry keys of the current user.</summary>
public sealed class CurrentUserKeysTests
{
    /// <summary>The name of the test value.</summary>
    private const string ValueName = "Level";

    /// <summary>Verifies missing keys are created, the current value comes first, and a change of each key and its subkeys is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValue_MissingKeys_ReportsChangesOfEachKeyAsync()
    {
        using var root = new TemporaryKey();
        var first = $@"{root.Path}\First";
        var second = $@"{root.Path}\Second";
        var values = new BlockingValues();
        using (CurrentUserKeys.ObserveValue(() => Read(first) + Read($@"{second}\Child"), first, second).Subscribe(values.Add))
        {
            await Assert.That(values.Take()).IsEqualTo(0);

            Write(first, One);
            await Assert.That(values.Take()).IsEqualTo(One);

            Write($@"{second}\Child", Two);
            await Assert.That(values.Take()).IsEqualTo(Three);
        }

        Write(first, Ten);
        using var key = Registry.CurrentUser.OpenSubKey(second);
        await Assert.That(key).IsNotNull();
        await Assert.That(values.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a key that cannot be created ends the stream with the Windows error, and the other keys are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValue_KeyCannotBeCreated_ReportsErrorAsync()
    {
        const int TooLong = 256;
        const int InvalidParameter = 87;
        using var root = new TemporaryKey();
        using var registry = new SingleReportRegistry();
        var invalid = new string('x', TooLong);
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var subscription = CurrentUserKeys.ObserveValue(static () => One, root.Path, invalid).Subscribe(observer);

        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(observer.Error.Message).IsNotEmpty();
        await Assert.That(registry.Registrations).IsEqualTo(1);
        await Assert.That(registry.Key!.IsClosed).IsTrue();
    }

    /// <summary>Verifies a key that cannot be watched ends the stream with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValue_KeyCannotBeWatched_ReportsErrorAsync()
    {
        using var root = new TemporaryKey();
        using var registry = new SingleReportRegistry { Result = Five };
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var subscription = CurrentUserKeys.ObserveValue(static () => One, root.Path).Subscribe(observer);

        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(observer.Values.Count).IsEqualTo(1);
    }

    /// <summary>Reads the test value of a key.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The value, or zero when it is missing.</returns>
    private static int Read(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(ValueName) is int value ? value : 0;
    }

    /// <summary>Writes the test value of a key.</summary>
    /// <param name="path">The path.</param>
    /// <param name="value">The value.</param>
    private static void Write(string path, int value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(path);
        key.SetValue(ValueName, value);
    }

    /// <summary>Hands values from the notification thread to the test.</summary>
    private sealed class BlockingValues
    {
        /// <summary>The longest time to wait for a notification.</summary>
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        /// <summary>The waiting values.</summary>
        private readonly ConcurrentQueue<int> _values = new();

        /// <summary>Gets the number of waiting values.</summary>
        internal int Count => _values.Count;

        /// <summary>Adds a value.</summary>
        /// <param name="value">The value.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Add(int value) => _values.Enqueue(value);

        /// <summary>Waits for the next value.</summary>
        /// <returns>The value, or null when none arrived in time.</returns>
        internal int? Take()
        {
            var value = 0;
            return SpinWait.SpinUntil(() => _values.TryDequeue(out value), Timeout) ? value : null;
        }
    }

    /// <summary>A path below the test key of the current user, which is deleted afterwards.</summary>
    private sealed class TemporaryKey : IDisposable
    {
        /// <summary>Gets the path. The key does not exist yet.</summary>
        internal string Path { get; } = $@"Software\CP.ReactiveUI.Primitives.Windows.Tests\{Guid.NewGuid():N}";

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(Path, throwOnMissingSubKey: false);
    }
}
