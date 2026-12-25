// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com.StructuredStorage;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell;
using FileTime = System.Runtime.InteropServices.ComTypes.FILETIME;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads properties of shell items. Call it in a single-threaded apartment.</summary>
internal static unsafe class ShellPropertyReader
{
    /// <summary>The native result for a name that is no property (<c>TYPE_E_ELEMENTNOTFOUND</c>).</summary>
    private const int UnknownName = unchecked((int)0x8002802B);

    /// <summary>The native result for an item without the property (<c>ERROR_NOT_FOUND</c>).</summary>
    private const int NotFound = unchecked((int)0x80070490);

    /// <summary>The number of bits in the lower part of a time.</summary>
    private const int LowPartBits = 32;

    /// <summary>Reads a value that exists.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>The native result.</returns>
    private delegate HRESULT ValueReader<T>(IShellItem2* item, PROPERTYKEY* key, out T value);

    /// <summary>Finds the key of a property.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="parameterName">The name of the parameter that has the name.</param>
    /// <returns>The key.</returns>
    /// <exception cref="ArgumentException">Windows does not know the name.</exception>
    internal static PROPERTYKEY GetKey(string name, string parameterName)
    {
        var result = PInvoke.PSGetPropertyKeyFromName(name, out var key);
        return result.Value >= 0 ? key : throw CreateNameException(name, parameterName, result.Value);
    }

    /// <summary>Creates the exception for a name without a key.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="parameterName">The name of the parameter that has the name.</param>
    /// <param name="result">The native result.</param>
    /// <returns>The exception.</returns>
    internal static Exception CreateNameException(string name, string parameterName, int result) =>
        result == UnknownName ? new ArgumentException($"Windows does not know the property '{name}'.", parameterName) : NativeError.Create(result);

    /// <summary>Reads a text.</summary>
    /// <param name="path">The path.</param>
    /// <param name="key">The property.</param>
    /// <returns>The text, or null when the item does not have the property.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string? ReadText(string path, PROPERTYKEY key) => Read<string?>(path, key, static (item, key, out value) =>
    {
        PWSTR text = default;
        var result = item->GetString(key, &text);
        value = Marshal.PtrToStringUni((IntPtr)text.Value);
        PInvoke.CoTaskMemFree(text.Value);
        return result;
    });

    /// <summary>Reads a whole number.</summary>
    /// <param name="path">The path.</param>
    /// <param name="key">The property.</param>
    /// <returns>The number, or null when the item does not have the property.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static long? ReadNumber(string path, PROPERTYKEY key) => Read<long?>(path, key, static (item, key, out value) =>
    {
        ulong number = 0;
        var result = item->GetUInt64(key, &number);
        value = checked((long)number);
        return result;
    });

    /// <summary>Reads a time.</summary>
    /// <param name="path">The path.</param>
    /// <param name="key">The property.</param>
    /// <returns>The time in UTC, or null when the item does not have the property.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static DateTimeOffset? ReadTime(string path, PROPERTYKEY key) => Read<DateTimeOffset?>(path, key, static (item, key, out value) =>
    {
        FileTime time = default;
        var result = item->GetFileTime(key, &time);
        value = new DateTimeOffset(DateTime.FromFileTimeUtc(((long)time.dwHighDateTime << LowPartBits) | unchecked((uint)time.dwLowDateTime)));
        return result;
    });

    /// <summary>Reads a value.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="path">The path.</param>
    /// <param name="key">The property.</param>
    /// <param name="read">Reads a value that exists.</param>
    /// <returns>The value, or the default when the item does not have the property.</returns>
    /// <exception cref="Win32Exception">The item does not exist, or the value cannot be read.</exception>
    private static T? Read<T>(string path, PROPERTYKEY key, ValueReader<T> read)
    {
        var item = ShellItems.Create(path);
        try
        {
            NativeError.ThrowIfFailed(item->QueryInterface<IShellItem2>(out var properties));
            try
            {
                if (!HasValue(properties, &key))
                {
                    return default;
                }

                NativeError.ThrowIfFailed(read(properties, &key, out var value));
                return value;
            }
            finally
            {
                _ = properties->Release();
            }
        }
        finally
        {
            _ = item->Release();
        }
    }

    /// <summary>
    /// Checks whether an item has a property. The methods for one type convert an empty value, or fail, and the documentation does not say which.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="key">The property.</param>
    /// <returns><see langword="true"/> when there is a value.</returns>
    /// <exception cref="Win32Exception">The property cannot be read.</exception>
    private static bool HasValue(IShellItem2* item, PROPERTYKEY* key)
    {
        PROPVARIANT value = default;
        var result = item->GetProperty(key, &value);
        if (result.Value == NotFound)
        {
            return false;
        }

        NativeError.ThrowIfFailed(result);
        var hasValue = value.Anonymous.Anonymous.vt != VARENUM.VT_EMPTY;
        _ = PInvoke.PropVariantClear(&value);
        return hasValue;
    }
}
