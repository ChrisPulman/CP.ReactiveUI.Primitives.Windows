// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Describes one launch for the native call.</summary>
/// <param name="Target">The file, folder, program or address, or <see langword="null"/> when <see cref="Item"/> has the target.</param>
/// <param name="Verb">The action, or <see langword="null"/> for the default action of the target.</param>
/// <param name="Arguments">The command line arguments, which can be empty.</param>
/// <param name="WorkingDirectory">The working folder, or <see langword="null"/> for the current one.</param>
/// <param name="WindowState">The requested state of the window.</param>
/// <param name="OwnerHandle">The window that owns the dialogs, or zero.</param>
/// <param name="ShowsErrors">Whether Windows shows its own error messages.</param>
internal sealed record ShellLaunchRequest(
    string? Target,
    string? Verb,
    string Arguments,
    string? WorkingDirectory,
    ShowWindowCommands WindowState,
    long OwnerHandle,
    bool ShowsErrors)
{
    /// <summary>The verb that shows the property window of the target.</summary>
    private const string PropertiesVerb = "properties";

    /// <summary>SEE_MASK_IDLIST: the target is an identifier list.</summary>
    private const uint UseIdentifierList = 0x00000004;

    /// <summary>SEE_MASK_INVOKEIDLIST: the action comes from the shortcut menu of the target.</summary>
    private const uint InvokeIdentifierList = 0x0000000C;

    /// <summary>SEE_MASK_NOCLOSEPROCESS: Windows returns a handle of the process.</summary>
    private const uint NoCloseProcess = 0x00000040;

    /// <summary>SEE_MASK_NOASYNC: the call returns only after the launch, because the thread has no message loop or ends soon.</summary>
    private const uint NoAsync = 0x00000100;

    /// <summary>SEE_MASK_FLAG_NO_UI: Windows shows no error messages.</summary>
    private const uint NoErrorMessages = 0x00000400;

    /// <summary>Gets the identifier list of a file or folder, or zero when Windows looks for the target.</summary>
    internal IntPtr Item { get; init; }

    /// <summary>Gets the flags of the native call. Only the shortcut menu has the action for the property window.</summary>
    internal uint Mask => NoCloseProcess
        | NoAsync
        | (ShowsErrors ? 0 : NoErrorMessages)
        | (Item == IntPtr.Zero ? 0 : UseIdentifierList)
        | (string.Equals(Verb, PropertiesVerb, StringComparison.OrdinalIgnoreCase) ? InvokeIdentifierList : 0);
}
