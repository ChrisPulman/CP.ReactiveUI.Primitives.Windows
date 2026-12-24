// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>Calls Windows Security Center.</summary>
internal sealed class WindowsSecurityCenterApi : ISecurityCenterApi
{
    /// <inheritdoc />
    /// <remarks>S_OK is an answer. S_FALSE means that the service does not run, and a failure means that Windows has no Security Center.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int? GetHealth(uint provider) => Invoke(() => SecurityCenterNative.GetHealth(provider, out var health) == 0 ? health : (int?)null);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IDisposable? Register(Action changed) =>
        Invoke(() => SecurityCenterRegistration.Create(changed, SecurityCenterNative.Register, SecurityCenterNative.Unregister));

    /// <summary>Calls Security Center. Windows Server can be without its library.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns>The result, or null without the library.</returns>
    internal static T? Invoke<T>(Func<T?> call)
    {
        try
        {
            return call();
        }
        catch (DllNotFoundException)
        {
            return default;
        }
    }
}
