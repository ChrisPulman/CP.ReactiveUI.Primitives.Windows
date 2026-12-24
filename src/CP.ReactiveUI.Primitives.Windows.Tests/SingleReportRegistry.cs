// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using Microsoft.Win32.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the registry with one that keeps only the documented promise: a registration reports one later change.</summary>
internal sealed class SingleReportRegistry : IDisposable
{
    /// <summary>The synthetic key handle.</summary>
    private const int KeyHandle = 0x4321;

    /// <summary>Synchronizes the registration.</summary>
    private readonly Lock _gate = new();

    /// <summary>The scope that restores the registry functions.</summary>
    private readonly IDisposable _scope;

    /// <summary>The event of the active registration, or null while the key is not watched.</summary>
    private SafeWaitHandle? _registration;

    /// <summary>Initializes a new instance of the <see cref="SingleReportRegistry"/> class.</summary>
    internal SingleReportRegistry() =>
        _scope = Advapi32Api.OverrideOperationsForTesting(
            static (IntPtr _, out IntPtr sidString) =>
            {
                sidString = IntPtr.Zero;
                return false;
            },
            Register,
            Open,
            static (IntPtr _, TokenInformationClasses _, IntPtr _, int _, out int returnLength) =>
            {
                returnLength = 0;
                return false;
            });

    /// <summary>Gets or sets the result of the next registrations.</summary>
    internal int Result { get; set; }

    /// <summary>Gets the number of registrations.</summary>
    internal int Registrations { get; private set; }

    /// <summary>Gets the opened key.</summary>
    internal SafeRegistryHandle? Key { get; private set; }

    /// <summary>Gets a value indicating whether the key is watched.</summary>
    internal bool IsWatched
    {
        get
        {
            lock (_gate)
            {
                return _registration is not null;
            }
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _scope.Dispose();

    /// <summary>Changes the key. The change is lost when the key is not watched.</summary>
    internal void Change()
    {
        lock (_gate)
        {
            if (_registration is null or { IsClosed: true })
            {
                return;
            }

            using var signal = new EventWaitHandle(initialState: false, EventResetMode.AutoReset);
            var original = signal.SafeWaitHandle;
            signal.SafeWaitHandle = _registration;
            _ = signal.Set();
            signal.SafeWaitHandle = original;
            _registration = null;
        }
    }

    /// <summary>Opens a key.</summary>
    /// <param name="key">The parent key.</param>
    /// <param name="subKey">The path.</param>
    /// <param name="options">The options.</param>
    /// <param name="rights">The requested rights.</param>
    /// <param name="openedKey">Receives the key.</param>
    /// <returns>Zero for success.</returns>
    private int Open(IntPtr key, string subKey, RegistryOpenOptions options, RegistryKeySecurityAccessRights rights, out SafeRegistryHandle openedKey)
    {
        openedKey = new(new(KeyHandle), ownsHandle: false);
        Key = openedKey;
        return 0;
    }

    /// <summary>Watches the key until its next change.</summary>
    /// <param name="key">The key.</param>
    /// <param name="watchSubtree">Whether subkeys are watched.</param>
    /// <param name="filter">The reported changes.</param>
    /// <param name="eventHandle">The event to signal.</param>
    /// <param name="asynchronous">Whether the call returns at once.</param>
    /// <returns>The result.</returns>
    private int Register(SafeRegistryHandle key, bool watchSubtree, RegistryNotifyFilter filter, SafeWaitHandle eventHandle, bool asynchronous)
    {
        lock (_gate)
        {
            Registrations++;
            _registration = Result == 0 ? eventHandle : null;
            return Result;
        }
    }
}
