// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com.StructuredStorage;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell.PropertiesSystem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
#endif

/// <summary>
/// Reads and writes values of a shell property store, which windows, shortcuts and jump list items have. The caller owns the store,
/// and commits it when the store needs that.
/// </summary>
internal static unsafe class PropertyStoreAccess
{
    /// <summary>Writes a text. The store copies it.</summary>
    /// <param name="store">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">The text, or null to remove the value.</param>
    internal static void SetText(IPropertyStore* store, PROPERTYKEY key, string? value)
    {
        fixed (char* text = value)
        {
            PROPVARIANT variant = default;
            variant.Anonymous.Anonymous.vt = value is null ? VARENUM.VT_EMPTY : VARENUM.VT_LPWSTR;
            variant.Anonymous.Anonymous.Anonymous.pwszVal = text;
            NativeError.ThrowIfFailed(store->SetValue(key, variant));
        }
    }

    /// <summary>Writes a flag.</summary>
    /// <param name="store">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">Whether the flag is set. <see langword="false"/> removes the value.</param>
    internal static void SetFlag(IPropertyStore* store, PROPERTYKEY key, bool value)
    {
        PROPVARIANT variant = default;
        variant.Anonymous.Anonymous.vt = value ? VARENUM.VT_BOOL : VARENUM.VT_EMPTY;
        variant.Anonymous.Anonymous.Anonymous.boolVal = VARIANT_BOOL.VARIANT_TRUE;
        NativeError.ThrowIfFailed(store->SetValue(key, variant));
    }

    /// <summary>Reads a text.</summary>
    /// <param name="store">The property store.</param>
    /// <param name="key">The property.</param>
    /// <returns>The text, or null when the property has no text.</returns>
    internal static string? GetText(IPropertyStore* store, PROPERTYKEY key)
    {
        NativeError.ThrowIfFailed(store->GetValue(key, out var variant));
        try
        {
            return variant.Anonymous.Anonymous.vt == VARENUM.VT_LPWSTR ? variant.Anonymous.Anonymous.Anonymous.pwszVal.ToString() : null;
        }
        finally
        {
            _ = PInvoke.PropVariantClear(ref variant);
        }
    }
}
