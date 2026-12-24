// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if !NETFRAMEWORK
using System.Runtime.InteropServices.Marshalling;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies managed objects that Windows calls through COM.</summary>
#if NETFRAMEWORK
public sealed class ComSinkTests
#else
public sealed partial class ComSinkTests
#endif
{
    /// <summary>The identifier of the interface that COM calls when a thread enters or leaves an apartment.</summary>
    private static readonly Guid SpyId = new("00000034-0000-0000-C000-000000000046");

    /// <summary>Verifies a native call through the function table reaches the object with its arguments, and its result comes back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_NativeCall_ReachesObjectAsync()
    {
        var spy = new InitializeSpy();
        using var sink = new ComSink(spy, SpyId);

        await Assert.That(CallPostInitialize(sink.Pointer, InitializeSpy.Rejected, Three)).IsEqualTo(InitializeSpy.Rejected);
        await Assert.That(CallPostInitialize(sink.Pointer, 0, Four)).IsEqualTo(0);
        await Assert.That(spy.References).IsEquivalentTo([Three, Four], CollectionOrdering.Matching);
    }

    /// <summary>Verifies Windows itself calls the object, here when a thread enters and leaves an apartment.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_RegisteredWithWindows_IsCalledAsync()
    {
        var spy = new InitializeSpy();
        var entered = ComApartment.Run(ApartmentState.STA, () =>
        {
            using var sink = new ComSink(spy, SpyId);
            Marshal.ThrowExceptionForHR(NativeMethods.CoRegisterInitializeSpy(sink.Pointer, out var cookie));
            try
            {
                return ComApartment.Run(ApartmentState.STA, () => spy.References.Count);
            }
            finally
            {
                Marshal.ThrowExceptionForHR(NativeMethods.CoRevokeInitializeSpy(cookie));
            }
        });

        await Assert.That(entered).IsEqualTo(1);
        await Assert.That(spy.Exits).IsEqualTo(1);
    }

    /// <summary>Verifies the pointer holds one reference, which the first disposal releases.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_Twice_ReleasesOneReferenceAsync()
    {
        var sink = new ComSink(new InitializeSpy(), SpyId);
        var references = Marshal.AddRef(sink.Pointer);
        sink.Dispose();
        sink.Dispose();

        await Assert.That(references).IsEqualTo(Two);
        await Assert.That(Marshal.Release(sink.Pointer)).IsEqualTo(0);
    }

    /// <summary>Verifies an interface that the object does not have is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_MissingInterface_ThrowsAsync() =>
        await Assert.That(static () => new ComSink(new InitializeSpy(), Guid.NewGuid())).Throws<InvalidCastException>();

    /// <summary>Calls the second method of the interface as native code does.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <param name="result">The result of the initialization.</param>
    /// <param name="references">The number of initializations.</param>
    /// <returns>The native status.</returns>
    private static unsafe int CallPostInitialize(IntPtr pointer, int result, uint references)
    {
        const int Slot = 4;
        var method = (delegate* unmanaged[Stdcall]<IntPtr, int, uint, uint, int>)(*(void***)pointer)[Slot];
        return method(pointer, result, 0U, references);
    }

    /// <summary>Records the calls of COM.</summary>
#if NETFRAMEWORK
    [ComVisible(true)]
    internal sealed class InitializeSpy : IInitializeSpy
#else
    [GeneratedComClass]
    internal sealed partial class InitializeSpy : IInitializeSpy
#endif
    {
        /// <summary>An initialization result that this object returns unchanged, like every other result.</summary>
        internal const int Rejected = unchecked((int)0x80010106);

        /// <summary>Gets the number of initializations after each one.</summary>
        internal List<int> References { get; } = [];

        /// <summary>Gets the number of times that the thread left the apartment.</summary>
        internal int Exits { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int PreInitialize(uint apartment, uint references) => 0;

        /// <inheritdoc />
        public int PostInitialize(int result, uint apartment, uint references)
        {
            References.Add(checked((int)references));
            return result;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int PreUninitialize(uint references) => 0;

        /// <inheritdoc />
        public int PostUninitialize(uint references)
        {
            Exits++;
            return 0;
        }
    }

#if NETFRAMEWORK
    /// <summary>The native functions of this test.</summary>
    private static class NativeMethods
    {
        /// <summary>Registers an object that COM calls when this thread enters or leaves an apartment.</summary>
        /// <param name="spy">The interface pointer.</param>
        /// <param name="cookie">Receives the identifier of the registration.</param>
        /// <returns>The native status.</returns>
        [DllImport("ole32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int CoRegisterInitializeSpy(IntPtr spy, out ulong cookie);

        /// <summary>Ends a registration.</summary>
        /// <param name="cookie">The identifier of the registration.</param>
        /// <returns>The native status.</returns>
        [DllImport("ole32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int CoRevokeInitializeSpy(ulong cookie);
    }
#else
    /// <summary>The native functions of this test.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Registers an object that COM calls when this thread enters or leaves an apartment.</summary>
        /// <param name="spy">The interface pointer.</param>
        /// <param name="cookie">Receives the identifier of the registration.</param>
        /// <returns>The native status.</returns>
        [LibraryImport("ole32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int CoRegisterInitializeSpy(IntPtr spy, out ulong cookie);

        /// <summary>Ends a registration.</summary>
        /// <param name="cookie">The identifier of the registration.</param>
        /// <returns>The native status.</returns>
        [LibraryImport("ole32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int CoRevokeInitializeSpy(ulong cookie);
    }
#endif
}
