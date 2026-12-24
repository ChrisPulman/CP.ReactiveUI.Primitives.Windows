// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records launches without starting anything. An identifier list is the number of its parse call.</summary>
internal sealed class FakeShellLaunchApi : IShellLaunchApi
{
    /// <summary>The native result for a denied access.</summary>
    internal const int AccessDeniedResult = unchecked((int)0x80070005);

    /// <summary>The native result for a missing file.</summary>
    private const int FileNotFoundResult = unchecked((int)0x80070002);

    /// <summary>Gets or sets the answer to a launch.</summary>
    internal ShellLaunchOutcome Outcome { get; set; } = new(IsStarted: true, ErrorCode: 0, ProcessId: 0);

    /// <summary>Gets the path that does not exist.</summary>
    internal string? FailingPath { get; init; }

    /// <summary>Gets the native result of opening a folder.</summary>
    internal int OpenResult { get; init; }

    /// <summary>Gets the launches.</summary>
    internal List<ShellLaunchRequest> Requests { get; } = [];

    /// <summary>Gets the apartments of the launches.</summary>
    internal List<ApartmentState> Apartments { get; } = [];

    /// <summary>Gets the parsed paths.</summary>
    internal List<string> ParsedPaths { get; } = [];

    /// <summary>Gets the lists that were released.</summary>
    internal List<int> Released { get; } = [];

    /// <summary>Gets the items of the last opened folder.</summary>
    internal List<int> SelectedItems { get; } = [];

    /// <summary>Gets the folder that was opened last.</summary>
    internal int OpenedFolder { get; private set; }

    /// <summary>Gets the number of created lists.</summary>
    internal int Created { get; private set; }

    /// <inheritdoc />
    public ShellLaunchOutcome Execute(ShellLaunchRequest request)
    {
        Requests.Add(request);
        Apartments.Add(Thread.CurrentThread.GetApartmentState());
        return Outcome;
    }

    /// <inheritdoc />
    public HRESULT ParseName(string path, out IntPtr identifierList)
    {
        ParsedPaths.Add(path);
        if (path == FailingPath)
        {
            identifierList = IntPtr.Zero;
            return new(FileNotFoundResult);
        }

        Created++;
        identifierList = new(Created);
        return new(0);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntPtr FindLastIdentifier(IntPtr identifierList) => new(identifierList.ToInt32() + Hundred);

    /// <inheritdoc />
    public HRESULT OpenFolder(IntPtr folder, IntPtr[] items)
    {
        OpenedFolder = folder.ToInt32();
        SelectedItems.AddRange(Array.ConvertAll(items, static item => item.ToInt32()));
        return new(OpenResult);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Free(IntPtr identifierList) => Released.Add(identifierList.ToInt32());
}
