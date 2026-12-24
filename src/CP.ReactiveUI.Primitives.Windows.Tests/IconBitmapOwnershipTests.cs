// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies which icon information members own the native bitmaps.</summary>
public sealed class IconBitmapOwnershipTests
{
    /// <summary>A synthetic bitmask bitmap handle.</summary>
    private static readonly IntPtr MaskHandle = new(0x1230);

    /// <summary>A synthetic color bitmap handle.</summary>
    private static readonly IntPtr ColorHandle = new(0x4560);

    /// <summary>Verifies that reading the bitmap properties never deletes a bitmap and disposal deletes each one once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconInfoEx_DeletesEachBitmapExactlyOnceAsync()
    {
        var deletedHandles = new List<IntPtr>();
        var previousApi = GdiSafeHandleApi.Swap(CreateRecordingOperations(deletedHandles));
        try
        {
            var iconInfo = CreateIconInfoEx();
            using (var mask = iconInfo.BitmaskBitmapHandle)
            {
                using var color = iconInfo.ColorBitmapHandle;
                await Assert.That(mask.UseNativeHandle(static handle => handle)).IsEqualTo(MaskHandle);
                await Assert.That(color.UseNativeHandle(static handle => handle)).IsEqualTo(ColorHandle);
            }

            iconInfo.BitmaskBitmapHandle.Dispose();
            iconInfo.ColorBitmapHandle.Dispose();
            await Assert.That(deletedHandles).IsEmpty();

            iconInfo.Dispose();
            iconInfo.Dispose();

            await Assert.That(deletedHandles).IsEquivalentTo([ColorHandle, MaskHandle]);
            await Assert.That(iconInfo.BitmaskBitmapHandle.IsInvalid).IsTrue();
            await Assert.That(iconInfo.ColorBitmapHandle.IsInvalid).IsTrue();
        }
        finally
        {
            _ = GdiSafeHandleApi.Swap(previousApi);
        }
    }

    /// <summary>Verifies that the create methods transfer the ownership of each bitmap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateMethods_ReturnOwningHandlesAsync()
    {
        var deletedHandles = new List<IntPtr>();
        var previousApi = GdiSafeHandleApi.Swap(CreateRecordingOperations(deletedHandles));
        try
        {
            var extendedIconInfo = CreateIconInfoEx();
            extendedIconInfo.CreateBitmaskBitmapHandle().Dispose();
            extendedIconInfo.CreateColorBitmapHandle().Dispose();

            await Assert.That(deletedHandles).IsEquivalentTo([MaskHandle, ColorHandle]);

            deletedHandles.Clear();
            var iconInfo = CreateIconInfo();
            iconInfo.BitmaskBitmapHandle.Dispose();
            iconInfo.ColorBitmapHandle.Dispose();
            await Assert.That(deletedHandles).IsEmpty();

            iconInfo.CreateBitmaskBitmapHandle().Dispose();
            iconInfo.CreateColorBitmapHandle().Dispose();
            await Assert.That(deletedHandles).IsEquivalentTo([MaskHandle, ColorHandle]);
        }
        finally
        {
            _ = GdiSafeHandleApi.Swap(previousApi);
        }
    }

    /// <summary>Verifies that assigned bitmap handles are stored in the native layout and stay with their owner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconInfo_StoresAssignedBitmapHandlesAsync()
    {
        const int maskOffset = Three * sizeof(int);
        var maskFieldOffset = AlignToPointer(maskOffset);
        var iconInfo = CreateIconInfo();
        var size = Marshal.SizeOf<IconInfo>();
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(iconInfo, buffer, fDeleteOld: false);

            await Assert.That(size).IsEqualTo(maskFieldOffset + (Two * IntPtr.Size));
            await Assert.That(Marshal.ReadIntPtr(buffer, maskFieldOffset)).IsEqualTo(MaskHandle);
            await Assert.That(Marshal.ReadIntPtr(buffer, maskFieldOffset + IntPtr.Size)).IsEqualTo(ColorHandle);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        await Assert.That(iconInfo).IsEqualTo(CreateIconInfo());
        iconInfo.ColorBitmapHandle = null;
        await Assert.That(iconInfo.ColorBitmapHandle.IsInvalid).IsTrue();
        await Assert.That(iconInfo).IsNotEqualTo(CreateIconInfo());
        iconInfo.BitmaskBitmapHandle = null;
        await Assert.That(iconInfo).IsEqualTo(default(IconInfo));
    }

    /// <summary>Verifies that a bitmap handle checks its state before it exposes the native value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SafeHBitmapHandle_UseNativeHandleRejectsInvalidUseAsync()
    {
        var bitmapHandle = new SafeHBitmapHandle(MaskHandle, ownsHandle: false);

        await Assert.That(() => bitmapHandle.UseNativeHandle<int>(null)).Throws<ArgumentNullException>();
        bitmapHandle.Dispose();
        await Assert.That(() => bitmapHandle.UseNativeHandle(static handle => handle)).Throws<ObjectDisposedException>();
    }

    /// <summary>Creates icon information with synthetic bitmap handles.</summary>
    /// <returns>The icon information.</returns>
    private static IconInfo CreateIconInfo()
    {
        using var mask = new SafeHBitmapHandle(MaskHandle, ownsHandle: false);
        using var color = new SafeHBitmapHandle(ColorHandle, ownsHandle: false);
        return new() { BitmaskBitmapHandle = mask, ColorBitmapHandle = color };
    }

    /// <summary>Creates extended icon information with synthetic bitmap handles.</summary>
    /// <returns>The extended icon information.</returns>
    private static IconInfoEx CreateIconInfoEx()
    {
        const int maskOffset = Four * sizeof(int);
        var buffer = Marshal.AllocHGlobal(Marshal.SizeOf<IconInfoEx>());
        try
        {
            Marshal.StructureToPtr(IconInfoEx.Create(), buffer, fDeleteOld: false);
            Marshal.WriteIntPtr(buffer, maskOffset, MaskHandle);
            Marshal.WriteIntPtr(buffer, maskOffset + IntPtr.Size, ColorHandle);
            return Marshal.PtrToStructure<IconInfoEx>(buffer);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Rounds a field offset up to the pointer alignment.</summary>
    /// <param name="offset">The field offset.</param>
    /// <returns>The aligned offset.</returns>
    private static int AlignToPointer(int offset) => (offset + IntPtr.Size - One) / IntPtr.Size * IntPtr.Size;

    /// <summary>Creates GDI operations that record deleted handles.</summary>
    /// <param name="deletedHandles">Receives the deleted handles.</param>
    /// <returns>The recording operations.</returns>
    private static GdiSafeHandleOperations CreateRecordingOperations(List<IntPtr> deletedHandles) =>
        new(
            handle =>
            {
                deletedHandles.Add(handle);
                return true;
            },
            static (_, _) => IntPtr.Zero,
            static (_, handle) => handle);
}
