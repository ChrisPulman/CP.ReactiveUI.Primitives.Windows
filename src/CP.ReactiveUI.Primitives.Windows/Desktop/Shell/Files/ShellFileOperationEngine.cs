// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;
using NativeShellItem = Windows.Win32.UI.Shell.IShellItem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Runs file operations with the native object that Explorer uses.</summary>
/// <param name="createOperation">Creates the native object. This class releases it.</param>
internal sealed unsafe class ShellFileOperationEngine(Func<IntPtr> createOperation) : IShellFileOperationEngine
{
    /// <summary>The class of the native object: <c>CLSID_FileOperation</c>.</summary>
    private static readonly Guid ClassId = new("3AD05575-8857-4850-9277-11B85BDB8E09");

    /// <summary>Initializes a new instance of the <see cref="ShellFileOperationEngine"/> class.</summary>
    internal ShellFileOperationEngine()
        : this(CreateOperation)
    {
    }

    /// <inheritdoc />
    public ShellFileOperationResult Run(ShellFileOperationRequest request, IFileOperationMonitor? monitor)
    {
        var operation = (IFileOperation*)createOperation();
        try
        {
            var sink = new FileOperationSink(request.RefusesPermanentDeletion, monitor, static item => ShellItems.GetPath((NativeShellItem*)item));
            using var callback = new ComSink(sink, typeof(IFileOperationSink).GUID);
            uint registration;
            NativeError.ThrowIfFailed(operation->Advise((IFileOperationProgressSink*)callback.Pointer, &registration));
            try
            {
                Configure(operation, request);
                return Perform(operation, sink);
            }
            finally
            {
                _ = operation->Unadvise(registration);
            }
        }
        finally
        {
            _ = operation->Release();
        }
    }

    /// <summary>Passes the settings and the actions to Windows. Nothing is changed yet.</summary>
    /// <param name="operation">The native object.</param>
    /// <param name="request">The actions and rules.</param>
    /// <exception cref="NativeWin32Exception">Windows refuses a setting, or a file is missing.</exception>
    private static void Configure(IFileOperation* operation, ShellFileOperationRequest request)
    {
        var flags = request.GetNativeFlags(Environment.UserInteractive, WindowsVersion.IsWindows8OrLater);
        NativeError.ThrowIfFailed(operation->SetOperationFlags(flags));
        if (!request.Owner.IsNull)
        {
            NativeError.ThrowIfFailed(operation->SetOwnerWindow(request.Owner));
        }

        foreach (var item in request.Items)
        {
            Add(operation, item);
        }
    }

    /// <summary>Adds one action.</summary>
    /// <param name="operation">The native object.</param>
    /// <param name="item">The action.</param>
    /// <exception cref="NativeWin32Exception">A file is missing.</exception>
    private static void Add(IFileOperation* operation, ShellFileOperationItem item)
    {
        var source = ShellItems.Create(item.SourcePath);
        try
        {
            if (item.DestinationDirectory is null)
            {
                NativeError.ThrowIfFailed(AddInPlace(operation, item, source));
                return;
            }

            var destination = ShellItems.Create(item.DestinationDirectory);
            try
            {
                NativeError.ThrowIfFailed(AddTransfer(operation, item, source, destination));
            }
            finally
            {
                _ = destination->Release();
            }
        }
        finally
        {
            _ = source->Release();
        }
    }

    /// <summary>Adds an action that needs no destination.</summary>
    /// <param name="operation">The native object.</param>
    /// <param name="item">The action.</param>
    /// <param name="source">The file or folder.</param>
    /// <returns>The native result.</returns>
    private static HRESULT AddInPlace(IFileOperation* operation, ShellFileOperationItem item, NativeShellItem* source)
    {
        fixed (char* name = item.NewName.AsSpan())
        {
            return item.Action == ShellFileAction.Rename ? operation->RenameItem(source, name, null) : operation->DeleteItem(source, null);
        }
    }

    /// <summary>Adds an action with a destination.</summary>
    /// <param name="operation">The native object.</param>
    /// <param name="item">The action.</param>
    /// <param name="source">The file or folder.</param>
    /// <param name="destination">The destination folder.</param>
    /// <returns>The native result.</returns>
    private static HRESULT AddTransfer(IFileOperation* operation, ShellFileOperationItem item, NativeShellItem* source, NativeShellItem* destination)
    {
        // Without a new name the pointer is null, which keeps the name.
        fixed (char* name = item.NewName.AsSpan())
        {
            return item.Action == ShellFileAction.Copy
                ? operation->CopyItem(source, destination, name, null)
                : operation->MoveItem(source, destination, name, null);
        }
    }

    /// <summary>Runs the actions.</summary>
    /// <param name="operation">The native object.</param>
    /// <param name="sink">The object that collected the outcomes.</param>
    /// <returns>The outcome.</returns>
    private static ShellFileOperationResult Perform(IFileOperation* operation, FileOperationSink sink)
    {
        var status = operation->PerformOperations().Value;

        // Windows can return success after the user stopped the operation, so this answer is needed too.
        BOOL wasAborted = false;
        _ = operation->GetAnyOperationsAborted(&wasAborted);
        return new() { Items = sink.Items, ErrorCode = status, WasAborted = wasAborted || ShellCancellation.IsCancelled(status) };
    }

    /// <summary>Creates the native object.</summary>
    /// <returns>The object.</returns>
    /// <exception cref="NativeWin32Exception">COM cannot create the object.</exception>
    private static IntPtr CreateOperation()
    {
        var classId = ClassId;
        var interfaceId = IFileOperation.IID_Guid;
        void* operation;
        NativeError.ThrowIfFailed(PInvoke.CoCreateInstance(&classId, null, CLSCTX.CLSCTX_ALL, &interfaceId, &operation));
        return (IntPtr)operation;
    }
}
