// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using NativeShellItem = Windows.Win32.UI.Shell.IShellItem;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies shell items of files and folders.</summary>
public sealed class ShellItemsTests
{
    /// <summary>The number of slots in the method table of a shell item.</summary>
    private const int SlotCount = 8;

    /// <summary>The slot of the method that reads a name.</summary>
    private const int GetDisplayNameSlot = 5;

    /// <summary>The native result for an item without a path.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>Reads a name.</summary>
    /// <param name="self">The shell item.</param>
    /// <param name="kind">The kind of name.</param>
    /// <param name="name">Receives the name.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetDisplayNameCall(IntPtr self, uint kind, out IntPtr name);

    /// <summary>Verifies the path of an existing folder and of a file in it comes back. Windows can expand a short name in it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_ExistingPath_RoundTripsAsync()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"Shell items {Guid.NewGuid():N}"));
        var file = Path.Combine(folder.FullName, "File 5.txt");
        CreateFile(file);
        try
        {
            var folderPath = RoundTrip(folder.FullName);
            var filePath = RoundTrip(file);

            await Assert.That(Path.GetFileName(folderPath)).IsEqualTo(folder.Name);
            await Assert.That(Path.GetFileName(filePath)).IsEqualTo("File 5.txt");
            await Assert.That(Path.GetDirectoryName(filePath)).IsEqualTo(folderPath);
            await Assert.That(File.Exists(filePath)).IsTrue();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Verifies a relative path starts at the current directory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_RelativePath_UsesFullPathAsync()
    {
        List<string> paths = [];
        using (ShellItems.OverrideCreateForTesting(path =>
        {
            paths.Add(path);
            return IntPtr.Zero;
        }))
        {
            await Assert.That(RoundTrip("relative.txt")).IsNull();
        }

        await Assert.That(paths[0]).IsEqualTo(Path.Combine(Directory.GetCurrentDirectory(), "relative.txt"));
        await Assert.That(RoundTrip(Path.GetTempPath())).IsNotNull();
    }

    /// <summary>Verifies a missing file is reported with its Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_MissingPath_ThrowsAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.missing");
        var failure = await Assert.That(() => RoundTrip(path)).Throws<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(Two);
    }

    /// <summary>Verifies an item that is not in the file system has no path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetPath_ItemWithoutPath_ReturnsNullAsync()
    {
        GetDisplayNameCall refuse = static (IntPtr _, uint _, out IntPtr name) =>
        {
            name = IntPtr.Zero;
            return InvalidArgument;
        };
        using var item = new ComObjectStub(NativeShellItem.IID_Guid, SlotCount, (GetDisplayNameSlot, refuse));

        await Assert.That(ReadPath(item.Pointer)).IsNull();
        await Assert.That(item.References).IsEqualTo(1);
    }

    /// <summary>Creates an empty file.</summary>
    /// <param name="path">The path.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void CreateFile(string path) => File.Create(path).Dispose();

    /// <summary>Creates the item of a path, reads its path, and releases it.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The path of the item.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? RoundTrip(string path) => ComApartment.Run(ApartmentState.STA, () => ReadAndRelease(path));

    /// <summary>Creates the item of a path, reads its path, and releases it.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The path of the item.</returns>
    private static unsafe string? ReadAndRelease(string path)
    {
        var item = ShellItems.Create(path);
        try
        {
            return ShellItems.GetPath(item);
        }
        finally
        {
            if (item is not null)
            {
                _ = item->Release();
            }
        }
    }

    /// <summary>Reads the path of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The path, or null.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe string? ReadPath(IntPtr item) => ShellItems.GetPath((NativeShellItem*)item);
}
