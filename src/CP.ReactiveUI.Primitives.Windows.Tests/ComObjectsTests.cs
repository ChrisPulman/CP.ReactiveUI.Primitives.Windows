// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Interop.Com;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies COM activation, wrapping, and release against real COM classes.</summary>
[NotInParallel]
public sealed class ComObjectsTests
{
    /// <summary>Identifies the <c>Scripting.Dictionary</c> class that ships with Windows.</summary>
    private static readonly Guid DictionaryClass = new("EE09B103-97E0-11CF-978F-00A02463E06F");

    /// <summary>Identifies a class that no computer registers.</summary>
    private static readonly Guid UnregisteredClass = new("7F1E9A0B-34C5-4F0E-9B5D-6A7C8D9E0F10");

    /// <summary>Verifies that a created object is a COM object that can be released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateInstance_ReturnsAReleasableComObjectAsync()
    {
        var instance = ComObjects.CreateInstance(DictionaryClass);

        await Assert.That(ComObjects.IsComObject(instance)).IsTrue();
        await Assert.That(ComObjects.Release(instance)).IsEqualTo(0);
    }

    /// <summary>Verifies that an unregistered class reports its native failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateInstance_WithAnUnregisteredClass_ThrowsAsync() =>
        await Assert.That(static () => ComObjects.CreateInstance(UnregisteredClass)).Throws<COMException>();

    /// <summary>Verifies that managed objects are not treated as COM objects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsComObject_WithAManagedObject_ReturnsFalseAsync() =>
        await Assert.That(ComObjects.IsComObject(new())).IsFalse();

    /// <summary>Verifies that a COM pointer can be wrapped by the runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task FromUnknown_WrapsAComPointerAsync() => VerifyWrapperAsync(ComObjects.FromUnknown);

#if NET
    /// <summary>Verifies that a COM pointer can be wrapped without the COM support built into the runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task FromUnknown_WithoutBuiltInCom_WrapsAComPointerAsync() =>
        VerifyWrapperAsync(static unknown => ComObjects.FromUnknown(unknown, useBuiltInCom: false));

    /// <summary>Verifies that built-in COM is available to a normal .NET application.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsBuiltInComSupported_InAJitProcess_ReturnsTrueAsync() =>
        await Assert.That(ComObjects.IsBuiltInComSupported).IsTrue();

    /// <summary>Verifies that built-in COM needs a runtime which can create code and an application which does not turn it off.</summary>
    /// <param name="isDynamicCodeSupported">Whether the runtime can create code.</param>
    /// <param name="hasSwitch">Whether the application sets the switch.</param>
    /// <param name="isEnabled">The value of the switch.</param>
    /// <param name="expected">Whether built-in COM is available.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false, false, true)]
    [Arguments(true, true, true, true)]
    [Arguments(true, true, false, false)]
    [Arguments(false, false, false, false)]
    [Arguments(false, true, true, false)]
    public async Task CanUseBuiltInCom_DependsOnTheRuntimeAndTheSwitchAsync(bool isDynamicCodeSupported, bool hasSwitch, bool isEnabled, bool expected) =>
        await Assert.That(ComObjects.CanUseBuiltInCom(isDynamicCodeSupported, hasSwitch, isEnabled)).IsEqualTo(expected);

#endif
    /// <summary>Verifies that wrapping keeps the caller's reference and releases its own.</summary>
    /// <param name="wrap">Wraps a COM pointer.</param>
    /// <returns>A task representing the asynchronous verification.</returns>
    private static async Task VerifyWrapperAsync(Func<IntPtr, object> wrap)
    {
        var source = Activator.CreateInstance(Type.GetTypeFromCLSID(DictionaryClass));
        var unknown = Marshal.GetIUnknownForObject(source);
        try
        {
            var wrapper = wrap(unknown);

            await Assert.That(ComObjects.IsComObject(wrapper)).IsTrue();
            await Assert.That(ComObjects.Release(wrapper)).IsGreaterThanOrEqualTo(0);
        }
        finally
        {
            await Assert.That(Marshal.Release(unknown)).IsGreaterThanOrEqualTo(0);
        }
    }
}
