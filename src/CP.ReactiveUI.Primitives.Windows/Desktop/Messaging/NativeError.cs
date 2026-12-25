// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif

/// <summary>Turns a failed <c>HRESULT</c> into a <see cref="NativeWin32Exception"/>, unlike <c>HRESULT.ThrowOnFailure()</c>, whose exception type depends on the code.</summary>
internal static class NativeError
{
    /// <summary>The bits of an <c>HRESULT</c> that hold the severity and the facility.</summary>
    private const int FacilityMask = unchecked((int)0xFFFF0000);

    /// <summary>The upper bits of an <c>HRESULT</c> that carries a Windows error code.</summary>
    private const int Win32Facility = unchecked((int)0x80070000);

    /// <summary>The bits of an <c>HRESULT</c> that hold the code.</summary>
    private const int CodeMask = 0xFFFF;

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>Throws when a native call failed. A success status, such as <c>S_FALSE</c>, does nothing.</summary>
    /// <param name="result">The native result.</param>
    /// <exception cref="NativeWin32Exception">The native call failed.</exception>
    internal static void ThrowIfFailed(HRESULT result)
    {
        if (result.Value < 0)
        {
            throw Create(result.Value);
        }
    }

    /// <summary>Creates the exception for a native failure.</summary>
    /// <param name="result">The failed <c>HRESULT</c>, or a Windows error code.</param>
    /// <returns>The exception, whose error code is the Windows error when the result carries one.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static NativeWin32Exception Create(int result) => new(ToErrorCode(result));

    /// <summary>Gets the Windows error code that a result carries, for example 2 for 0x80070002.</summary>
    /// <param name="result">The <c>HRESULT</c>.</param>
    /// <returns>The Windows error code, or the unchanged result when it comes from another facility.</returns>
    internal static int ToErrorCode(int result) => (result & FacilityMask) == Win32Facility ? result & CodeMask : result;

    /// <summary>Gets the Windows error code of an exception with which .NET reports a failure of the registry.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The Windows error code. The exception for a key that this process may not read carries none, so the code is then 5 (<c>ERROR_ACCESS_DENIED</c>).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ToErrorCode(Exception exception) => exception is System.Security.SecurityException ? AccessDenied : ToErrorCode(exception.HResult);
}
