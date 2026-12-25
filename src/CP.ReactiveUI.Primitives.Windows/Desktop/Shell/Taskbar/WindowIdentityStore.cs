// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Enums;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com.StructuredStorage;
using Windows.Win32.UI.Shell.PropertiesSystem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Reads, writes and removes the values that a window has for the taskbar.</summary>
internal static unsafe class WindowIdentityStore
{
    /// <summary>The values in the order of their removal. Windows reacts to a change of the ID, so the ID is the first one here and the last one of a write.</summary>
    private static readonly PROPERTYKEY[] Keys =
    [
        PInvoke.PKEY_AppUserModel_ID,
        PInvoke.PKEY_AppUserModel_RelaunchCommand,
        PInvoke.PKEY_AppUserModel_RelaunchDisplayNameResource,
        PInvoke.PKEY_AppUserModel_RelaunchIconResource,
        PInvoke.PKEY_AppUserModel_PreventPinning,
    ];

    /// <summary>The object that removes the current values, by window. A later write replaces it, so the disposal of an older object keeps the new values.</summary>
    private static readonly ConcurrentDictionary<IntPtr, WrittenIdentity> Owners = new();

    /// <summary>Uses a property store.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="store">The property store.</param>
    /// <returns>The result.</returns>
    private delegate T StoreCall<out T>(IPropertyStore* store);

    /// <summary>Reads the ID of a window.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="windowHandle">The window.</param>
    /// <returns>The ID, or null when the window has none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string? Read(IAppIdentityApi api, IntPtr windowHandle) =>
        Use(api, windowHandle, static store => PropertyStoreAccess.GetText(store, PInvoke.PKEY_AppUserModel_ID));

    /// <summary>Writes the values of a window. When Windows refuses one of them, the window has none of them after that.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="windowHandle">The window.</param>
    /// <param name="identity">The values.</param>
    /// <returns>An object that removes the values, unless a later write replaced them.</returns>
    internal static IDisposable Write(IAppIdentityApi api, IntPtr windowHandle, WindowAppIdentity identity)
    {
        WrittenIdentity written = new(api, windowHandle);
        _ = Use(api, windowHandle, store =>
        {
            Owners[windowHandle] = written;
            try
            {
                Write(store, identity);
                return true;
            }
            catch
            {
                _ = Remove(store);
                _ = written.TryRelease();
                throw;
            }
        });
        return written;
    }

    /// <summary>Uses the property store of a window in a single-threaded apartment and releases it.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="api">Calls Windows.</param>
    /// <param name="windowHandle">The window.</param>
    /// <param name="call">Uses the property store.</param>
    /// <returns>The result.</returns>
    /// <exception cref="NativeWin32Exception">There is no such window, or Windows does not allow the access.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static T Use<T>(IAppIdentityApi api, IntPtr windowHandle, StoreCall<T> call) => ComApartment.Run(ApartmentState.STA, () =>
    {
        // Windows does not document what the functions do without a window.
        if (!api.IsWindow(windowHandle))
        {
            throw new NativeWin32Exception((int)Win32Error.InvalidWindowHandle);
        }

        NativeError.ThrowIfFailed(api.GetWindowStore(windowHandle, out var store));
        try
        {
            return call(store);
        }
        finally
        {
            _ = store->Release();
        }
    });

    /// <summary>
    /// Writes all values. Windows ignores a change of the pinning while the window has an ID. So an earlier ID is removed first, and the new one
    /// is the last value.
    /// </summary>
    /// <param name="store">The property store.</param>
    /// <param name="identity">The values.</param>
    private static void Write(IPropertyStore* store, WindowAppIdentity identity)
    {
        PropertyStoreAccess.SetText(store, PInvoke.PKEY_AppUserModel_ID, null);
        PropertyStoreAccess.SetFlag(store, PInvoke.PKEY_AppUserModel_PreventPinning, identity.PreventsPinning);
        PropertyStoreAccess.SetText(store, PInvoke.PKEY_AppUserModel_RelaunchCommand, identity.RelaunchCommand);
        PropertyStoreAccess.SetText(store, PInvoke.PKEY_AppUserModel_RelaunchDisplayNameResource, identity.RelaunchDisplayName);
        PropertyStoreAccess.SetText(store, PInvoke.PKEY_AppUserModel_RelaunchIconResource, identity.RelaunchIcon);
        PropertyStoreAccess.SetText(store, PInvoke.PKEY_AppUserModel_ID, identity.ApplicationId);
    }

    /// <summary>Removes all values. A value that cannot be removed does not stop the removal of the others.</summary>
    /// <param name="store">The property store.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool Remove(IPropertyStore* store)
    {
        PROPVARIANT empty = default;
        foreach (var key in Keys)
        {
            _ = store->SetValue(key, empty);
        }

        return true;
    }

    /// <summary>Removes the values of one write.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="windowHandle">The window, which does not need to exist any more.</param>
    private sealed class WrittenIdentity(IAppIdentityApi api, IntPtr windowHandle) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            if (!TryRelease())
            {
                return;
            }

            try
            {
                _ = Use(api, windowHandle, Remove);
            }
            catch (NativeWin32Exception)
            {
                // Windows removed the values together with the window.
            }
        }

        /// <summary>Gives up the values.</summary>
        /// <returns><see langword="true"/> for the first call, when no later write replaced the values.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool TryRelease() => ((ICollection<KeyValuePair<IntPtr, WrittenIdentity>>)Owners).Remove(new(windowHandle, this));
    }
}
