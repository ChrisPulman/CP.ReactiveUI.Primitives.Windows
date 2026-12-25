// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Handles the references and texts that the audio functions of Windows return.</summary>
internal static unsafe class AudioReference
{
    /// <summary>Releases an optional reference.</summary>
    /// <param name="reference">The reference, or null.</param>
    internal static void Release(IUnknown* reference)
    {
        if (reference is not null)
        {
            _ = reference->Release();
        }
    }

    /// <summary>Gets another interface of an object.</summary>
    /// <param name="source">The object.</param>
    /// <param name="interfaceId">The interface.</param>
    /// <returns>The new reference.</returns>
    internal static void* Query(IUnknown* source, Guid interfaceId)
    {
        void* result;
        NativeError.ThrowIfFailed(source->QueryInterface(&interfaceId, &result));
        return result;
    }

    /// <summary>Copies and frees a string that Windows allocated.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The copy.</returns>
    internal static string Take(PWSTR text)
    {
        var result = text.ToString();
        PInvoke.CoTaskMemFree(text.Value);
        return result;
    }
}
