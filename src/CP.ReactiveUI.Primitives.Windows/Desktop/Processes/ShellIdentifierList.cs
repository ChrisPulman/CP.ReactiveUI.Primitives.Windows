// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Owns the identifier list of a file or folder.</summary>
internal sealed class ShellIdentifierList : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The native functions that release the list.</summary>
    private readonly IShellLaunchApi _api;

    /// <summary>Initializes a new instance of the <see cref="ShellIdentifierList"/> class.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="path">The full path of a file or folder that exists.</param>
    internal ShellIdentifierList(IShellLaunchApi api, string path)
        : base(ownsHandle: true)
    {
        _api = api;
        NativeError.ThrowIfFailed(api.ParseName(path, out var list));
        SetHandle(list);
    }

    /// <summary>Gets the list, which is valid until this object is disposed.</summary>
    internal IntPtr List => handle;

    /// <summary>Gets the last identifier of the list, which is valid until this object is disposed.</summary>
    internal IntPtr LastIdentifier => _api.FindLastIdentifier(handle);

    /// <summary>Releases the list.</summary>
    /// <returns><see langword="true"/>, because the native function reports no failure.</returns>
    protected override bool ReleaseHandle()
    {
        _api.Free(handle);
        return true;
    }
}
