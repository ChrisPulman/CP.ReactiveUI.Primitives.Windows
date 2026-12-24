// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the icon messages and the window-class fallback used to find a window icon.</summary>
public sealed class WindowIconFallbackTests
{
    /// <summary>A synthetic window handle.</summary>
    private static readonly IntPtr WindowHandle = new(FortyTwo);

    /// <summary>Verifies that a window that answers without an icon falls back to its window-class icons.</summary>
    /// <param name="messageSucceeds">A value indicating whether the window answers the icon messages.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task FindIconHandle_QueriesClassIconsWhenWindowHasNoIconAsync(bool messageSucceeds)
    {
        var messageParameters = new List<IntPtr>();
        var classIndices = new List<ClassLongIndex>();
        var operations = CreateOperations(
            (IntPtr _, WindowsMessages _, IntPtr wordParameter, out IntPtr result) =>
            {
                messageParameters.Add(wordParameter);
                result = IntPtr.Zero;
                return messageSucceeds;
            },
            (_, classIndex) =>
            {
                classIndices.Add(classIndex);
                return IntPtr.Zero;
            });

        var smallIcon = operations.FindIconHandle(WindowHandle, useLargeIcons: false);
        var largeIcon = operations.FindIconHandle(WindowHandle, useLargeIcons: true);

        await Assert.That(smallIcon).IsEqualTo(IntPtr.Zero);
        await Assert.That(largeIcon).IsEqualTo(IntPtr.Zero);
        await Assert.That(string.Join(",", messageParameters)).IsEqualTo("2,0,1,1,0,1");
        await Assert.That(string.Join(",", classIndices)).IsEqualTo(string.Join(
            ",",
            ClassLongIndex.SmallIconHandle,
            ClassLongIndex.SmallIconHandle,
            ClassLongIndex.IconHandle,
            ClassLongIndex.IconHandle,
            ClassLongIndex.SmallIconHandle,
            ClassLongIndex.IconHandle));
    }

    /// <summary>Verifies that the icon of the window wins over the icon of its class, and that the class icon is used without one.</summary>
    /// <param name="messageResult">The icon handle that the window returns.</param>
    /// <param name="expectedHandle">The expected icon handle.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Seven, Seven)]
    [Arguments(Zero, Nine)]
    public async Task FindIconHandle_PrefersWindowIconOverClassIconAsync(int messageResult, int expectedHandle)
    {
        var operations = CreateOperations(
            (IntPtr _, WindowsMessages _, IntPtr _, out IntPtr result) =>
            {
                result = new(messageResult);
                return true;
            },
            static (_, _) => new(Nine));

        await Assert.That(operations.FindIconHandle(WindowHandle, useLargeIcons: false)).IsEqualTo(new(expectedHandle));
        await Assert.That(operations.FindIconHandle(WindowHandle, useLargeIcons: true)).IsEqualTo(new(expectedHandle));
    }

    /// <summary>Creates window operations with the supplied message and window-class lookups.</summary>
    /// <param name="trySendMessage">The icon message operation.</param>
    /// <param name="getClassLong">The window-class lookup.</param>
    /// <returns>The window operations.</returns>
    private static IconWindowOperations CreateOperations(
        TrySendIconMessage trySendMessage,
        Func<IntPtr, ClassLongIndex, IntPtr> getClassLong) =>
        new()
        {
            CreateWindow = static _ => throw new InvalidOperationException("Window creation was not expected."),
            GetClassLong = getClassLong,
            GetProcessById = static _ => throw new InvalidOperationException("Process lookup was not expected."),
            GetProcessId = static _ => Zero,
            GetProcessPath = static _ => null,
            GetProcessesByName = static _ => [],
            GetTopWindows = static () => [],
            IsApp = static _ => false,
            TrySendMessage = trySendMessage,
        };
}
