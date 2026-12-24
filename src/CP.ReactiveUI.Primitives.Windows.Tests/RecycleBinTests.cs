// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the Recycle Bin. No test empties the real one, because developers run these tests on their computers.</summary>
public sealed class RecycleBinTests
{
    /// <summary>A failure that is not a Windows error code: <c>E_UNEXPECTED</c>.</summary>
    private const int Unexpected = unchecked((int)0x8000FFFF);

    /// <summary>The Windows error for denied access, as an <c>HRESULT</c>.</summary>
    private const int AccessDeniedResult = unchecked((int)0x80070005);

    /// <summary>The Windows error for denied access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The size of the native structure in a 32-bit process.</summary>
    private const int SizeOf32Bit = 20;

    /// <summary>The size of the native structure in a 64-bit process.</summary>
    private const int SizeOf64Bit = 24;

    /// <summary>A number that needs all eight bytes.</summary>
    private const long LargeNumber = 0x0102_0304_0506_0708;

    /// <summary>Verifies the real Recycle Bins report numbers that are possible, or a Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInfo_Windows_ReportsContentOrErrorAsync()
    {
        foreach (var read in new Func<RecycleBinInfo>[] { RecycleBin.GetInfo, static () => RecycleBin.GetInfo(Path.GetTempPath()) })
        {
            try
            {
                var info = read();
                await Assert.That(info.ItemCount).IsGreaterThanOrEqualTo(0);
                await Assert.That(info.TotalBytes).IsGreaterThanOrEqualTo(0);
            }
            catch (NativeWin32Exception exception)
            {
                await Assert.That(exception.NativeErrorCode).IsNotEqualTo(0);
            }
        }
    }

    /// <summary>Verifies the native functions refuse a drive that does not exist, so that the test cannot delete anything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeApi_MissingDrive_DeletesNothingAsync()
    {
        var api = new WindowsRecycleBinApi();
        var missing = GetMissingDrive();
        var record = RecycleBinRecord.Create(IntPtr.Size);
        var query = api.Query(missing, record);
        var info = RecycleBinRecord.Read(record, IntPtr.Size);
        var empty = ComApartment.Run(ApartmentState.STA, () => api.Empty(IntPtr.Zero, missing, (uint)RecycleBinEmptyOptions.Silent));

        await Assert.That(query < 0 || info.ItemCount == 0).IsTrue();
        await Assert.That(empty).IsLessThanOrEqualTo(One);
        await Assert.That(api.IsInteractive).IsEqualTo(Environment.UserInteractive);
    }

    /// <summary>Verifies the layout of the native structure for both sizes of a pointer.</summary>
    /// <param name="pointerSize">The size of a pointer.</param>
    /// <param name="size">The size of the structure.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(sizeof(int), SizeOf32Bit)]
    [Arguments(sizeof(long), SizeOf64Bit)]
    public async Task Record_BothPointerSizes_HasNativeLayoutAsync(int pointerSize, int size)
    {
        var record = RecycleBinRecord.Create(pointerSize);
        BitConverter.GetBytes(LargeNumber).CopyTo(record, pointerSize);
        BitConverter.GetBytes((long)Two).CopyTo(record, size - sizeof(long));

        await Assert.That(record.Length).IsEqualTo(size);
        await Assert.That(BitConverter.ToInt32(record, 0)).IsEqualTo(size);
        await Assert.That(RecycleBinRecord.Read(record, pointerSize)).IsEqualTo(new() { ItemCount = Two, TotalBytes = LargeNumber });
    }

    /// <summary>Verifies the numbers come back, and that a path becomes the root of its drive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInfo_Path_ReadsRootOfDriveAsync()
    {
        var api = new FakeRecycleBinApi((0, Three, Hundred));
        using var scope = RecycleBin.OverrideApiForTesting(api);

        await Assert.That(RecycleBin.GetInfo()).IsEqualTo(new() { ItemCount = Three, TotalBytes = Hundred });
        await Assert.That(RecycleBin.GetInfo(@"C:\Users\Test\File.txt").ItemCount).IsEqualTo(Three);
        await Assert.That(api.QueriedPaths[0]).IsNull();
        await Assert.That(api.QueriedPaths[One]).IsEqualTo(@"C:\");
    }

    /// <summary>Verifies a failed read is reported with the Windows error code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetInfo_Failure_ThrowsAsync()
    {
        using var scope = RecycleBin.OverrideApiForTesting(new FakeRecycleBinApi((AccessDeniedResult, 0, 0)));
        var failure = await Assert.That(static () => RecycleBin.GetInfo()).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies an empty path is rejected before a call of Windows, because without a path everything would be deleted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_EmptyPath_ThrowAsync()
    {
        var api = new FakeRecycleBinApi((0, One, One));
        using var scope = RecycleBin.OverrideApiForTesting(api);

        _ = await Assert.That(static () => RecycleBin.GetInfo(" ")).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(static () => RecycleBin.GetInfo(null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(static () => RecycleBin.Empty(string.Empty, RecycleBinEmptyOptions.Silent, IntPtr.Zero)).ThrowsExactly<ArgumentException>();
        await Assert.That(api.QueriedPaths.Count + api.Deletions.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the stream starts with the current content and reports only changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveInfo_Changes_ReportsDifferentContentAsync()
    {
        var api = new FakeRecycleBinApi((0, One, One), (0, One, One), (0, Two, Two), (AccessDeniedResult, 0, 0));
        using var scope = RecycleBin.OverrideApiForTesting(api);
        var observer = new CoreInteropCoverageTests.RecordingObserver<RecycleBinInfo>();
        var ended = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = RecycleBin.ObserveInfo(TimeSpan.FromMilliseconds(One)).Subscribe(observer.OnNext, error => ended.TrySetResult(error));
        var failure = await TaskTimeout.WithinAsync(ended.Task, TimeSpan.FromSeconds(Thirty));

        await Assert.That(observer.Values.ConvertAll(static info => info.ItemCount)).IsEquivalentTo([(long)One, Two], CollectionOrdering.Matching);
        await Assert.That(((NativeWin32Exception)failure).NativeErrorCode).IsEqualTo(AccessDenied);
        _ = await Assert.That(static () => RecycleBin.ObserveInfo(TimeSpan.Zero)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the drive, the flags and the window reach Windows in a single-threaded apartment.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Empty_Items_CallsWindowsAsync()
    {
        var api = new FakeRecycleBinApi((0, One, One));
        using var scope = RecycleBin.OverrideApiForTesting(api);
        RecycleBin.Empty(RecycleBinEmptyOptions.Silent);
        await Task.Run(static () => RecycleBin.Empty(@"C:\Users", RecycleBinEmptyOptions.NoSound, new(Five)));

        await Assert.That(api.Deletions[0]).IsEqualTo((IntPtr.Zero, null, (uint)Seven, ApartmentState.STA));
        await Assert.That(api.Deletions[One]).IsEqualTo((new(Five), @"C:\", (uint)Four, ApartmentState.STA));
    }

    /// <summary>Verifies nothing happens without items. Windows would report that as an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Empty_NoItems_DoesNothingAsync()
    {
        var api = new FakeRecycleBinApi((0, 0, 0));
        using var scope = RecycleBin.OverrideApiForTesting(api);
        RecycleBin.Empty(RecycleBinEmptyOptions.Silent);

        await Assert.That(api.Deletions.Count).IsEqualTo(0);
    }

    /// <summary>Verifies which failures are errors: not when another process was faster, and not when the user declined.</summary>
    /// <param name="status">The native result.</param>
    /// <param name="itemsAfterwards">The number of items after the call.</param>
    /// <param name="error">The expected error code, or zero.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Unexpected, 0, 0)]
    [Arguments(Unexpected, One, Unexpected)]
    [Arguments(AccessDeniedResult, One, AccessDenied)]
    [Arguments(unchecked((int)0x800704C7), One, 0)]
    [Arguments(unchecked((int)0x80004004), One, 0)]
    [Arguments(unchecked((int)0x80270000), One, 0)]
    [Arguments(One, One, 0)]
    public async Task Empty_Failure_ThrowsOnlyWithItemsLeftAsync(int status, int itemsAfterwards, int error)
    {
        using var scope = RecycleBin.OverrideApiForTesting(new FakeRecycleBinApi((0, One, One), (0, itemsAfterwards, 0)) { EmptyStatus = status });
        var actual = 0;
        try
        {
            RecycleBin.Empty(RecycleBinEmptyOptions.Silent);
        }
        catch (NativeWin32Exception exception)
        {
            actual = exception.NativeErrorCode;
        }

        await Assert.That(actual).IsEqualTo(error);
    }

    /// <summary>Verifies a Recycle Bin that cannot be read is emptied anyway, and that the failure of Windows is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Empty_UnreadableContent_ReportsFailureAsync()
    {
        using var scope = RecycleBin.OverrideApiForTesting(new FakeRecycleBinApi((AccessDeniedResult, 0, 0)) { EmptyStatus = AccessDeniedResult });

        _ = await Assert.That(static () => RecycleBin.Empty(RecycleBinEmptyOptions.Silent)).ThrowsExactly<NativeWin32Exception>();
    }

    /// <summary>Verifies a process without a user cannot ask, because nobody could answer the dialog.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Empty_NoUser_NeedsNoConfirmationAsync()
    {
        var api = new FakeRecycleBinApi((0, One, One)) { IsInteractive = false };
        using var scope = RecycleBin.OverrideApiForTesting(api);

        _ = await Assert.That(static () => RecycleBin.Empty(RecycleBinEmptyOptions.NoProgress)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(api.Deletions.Count).IsEqualTo(0);
        RecycleBin.Empty(RecycleBinEmptyOptions.NoConfirmation);
        await Assert.That(api.Deletions.Count).IsEqualTo(One);
    }

    /// <summary>Finds the root of a drive that does not exist.</summary>
    /// <returns>The root.</returns>
    /// <exception cref="InvalidOperationException">All drive letters are in use.</exception>
    private static string GetMissingDrive()
    {
        var used = Array.ConvertAll(DriveInfo.GetDrives(), static drive => drive.Name);
        for (var letter = 'Z'; letter >= 'A'; letter--)
        {
            var root = $@"{letter}:\";
            if (Array.IndexOf(used, root) < 0)
            {
                return root;
            }
        }

        throw new InvalidOperationException("All drive letters are in use.");
    }
}
