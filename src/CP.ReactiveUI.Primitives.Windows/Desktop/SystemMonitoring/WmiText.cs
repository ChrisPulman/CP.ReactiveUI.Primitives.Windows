// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns one native automation string.</summary>
internal readonly record struct WmiText : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="WmiText"/> struct.</summary>
    /// <param name="text">The text to copy.</param>
    internal unsafe WmiText(string text)
    {
        fixed (char* characters = text)
        {
            Value = PInvoke.SysAllocStringLen(characters, checked((uint)text.Length));
        }
    }

    /// <summary>Gets the native string, which is valid until disposal.</summary>
    internal BSTR Value { get; }

    /// <summary>Frees the native string.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => PInvoke.SysFreeString(Value);
}
