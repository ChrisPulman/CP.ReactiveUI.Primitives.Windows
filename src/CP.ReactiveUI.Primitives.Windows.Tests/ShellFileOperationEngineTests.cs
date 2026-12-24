// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using TUnit.Assertions.Enums;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using NativeShellItem = Windows.Win32.UI.Shell.IShellItem;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the calls of the native object for file operations. No test of this class changes a file.</summary>
public sealed class ShellFileOperationEngineTests
{
    /// <summary>An unspecified native failure: <c>E_FAIL</c>.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>The result that stops an operation: <c>E_ABORT</c>.</summary>
    private const int Aborted = unchecked((int)0x80004004);

    /// <summary>The result of an operation that the user stopped.</summary>
    private const int UserCancelled = unchecked((int)0x80270000);

    /// <summary>The step that runs the operation.</summary>
    private const string PerformStep = "PerformOperations";

    /// <summary>A file.</summary>
    private const string Source = @"C:\Data\a.txt";

    /// <summary>A folder.</summary>
    private const string Folder = @"C:\Backup";

    /// <summary>A new name.</summary>
    private const string NewName = "b.txt";

    /// <summary>Verifies all actions reach Windows with their items and names, and that every reference is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_AllActions_CallsWindowsAsync()
    {
        using var native = new NativeOperation();
        var request = new ShellFileOperationBuilder()
            .Copy(Source, Folder)
            .Copy(Source, Folder, NewName)
            .Move(Source, Folder)
            .Move(Source, Folder, NewName)
            .Rename(Source, NewName)
            .Delete(Source)
            .WithOptions(ShellFileOperationOptions.NoConfirmation | ShellFileOperationOptions.NoErrorDialogs)
            .WithOwner(new(Five))
            .CreateRequest();
        var result = native.Run(request, null);

        await Assert.That(native.Calls).IsEquivalentTo(
        [
            "Advise",
            $"SetOperationFlags {(uint)request.GetNativeFlags(Environment.UserInteractive, WindowsVersion.IsWindows8OrLater)}",
            "SetOwnerWindow 5",
            $"CopyItem {Source} {Folder} ",
            $"CopyItem {Source} {Folder} {NewName}",
            $"MoveItem {Source} {Folder} ",
            $"MoveItem {Source} {Folder} {NewName}",
            $"RenameItem {Source} {NewName}",
            $"DeleteItem {Source}",
            PerformStep,
            "GetAnyOperationsAborted",
            "Unadvise 42",
        ],
        CollectionOrdering.Matching);
        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(native.References).IsEqualTo(0);
    }

    /// <summary>Verifies a failure of each step before the operation is an exception, and that every reference is released.</summary>
    /// <param name="step">The step that fails.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Advise")]
    [Arguments("SetOperationFlags")]
    [Arguments("SetOwnerWindow")]
    [Arguments("CopyItem")]
    [Arguments("DeleteItem")]
    public async Task Run_FailedStep_ThrowsAsync(string step)
    {
        using var native = new NativeOperation { FailedStep = step };
        var request = new ShellFileOperationBuilder().Copy(Source, Folder).Delete(Source).WithOwner(new(Five)).CreateRequest();
        var failure = await Assert.That(() => native.Run(request, null)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(Failure);
        await Assert.That(native.Calls).DoesNotContain(PerformStep);
        await Assert.That(native.References).IsEqualTo(0);
    }

    /// <summary>Verifies a failed or stopped operation is an outcome and not an exception.</summary>
    /// <param name="status">The result of the operation.</param>
    /// <param name="wasStopped">The answer of Windows whether something was stopped.</param>
    /// <param name="wasAborted">The expected answer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, false, false)]
    [Arguments(0, true, true)]
    [Arguments(Failure, false, false)]
    [Arguments(UserCancelled, false, true)]
    public async Task Run_Status_IsReportedAsync(int status, bool wasStopped, bool wasAborted)
    {
        using var native = new NativeOperation { Status = status, WasStopped = wasStopped };
        var result = native.Run(new ShellFileOperationBuilder().Delete(Source).CreateRequest(), null);

        await Assert.That(result.ErrorCode).IsEqualTo(status);
        await Assert.That(result.WasAborted).IsEqualTo(wasAborted);
    }

    /// <summary>Verifies Windows can call the sink through its COM pointer, and that the item paths are read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_NativeCallbacks_ReachMonitorAsync()
    {
        using var native = new NativeOperation { OnPerform = Notify };
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellFileOperationProgress>();
        var request = new ShellFileOperationBuilder().Copy(Source, Folder).CreateRequest();
        using var subscription = new ShellFileOperationSubscription(request, new ShellFileOperationEngine(static () => default), observer);
        var result = native.Run(request, subscription);

        await Assert.That(result.Items.Count).IsEqualTo(One);
        await Assert.That(result.Items[0].Action).IsEqualTo(ShellFileAction.Copy);
        await Assert.That(result.Items[0].SourcePath).IsEqualTo(Source);
        await Assert.That(result.Items[0].ResultPath).IsEqualTo(Folder);
        await Assert.That(observer.Values.ConvertAll(static progress => progress.Kind)).IsEquivalentTo(
        [
            ShellFileOperationProgressKind.Started,
            ShellFileOperationProgressKind.Progress,
            ShellFileOperationProgressKind.ItemCompleted,
        ],
        CollectionOrdering.Matching);
    }

    /// <summary>
    /// Verifies an item that cannot go to the Recycle Bin stays, and that this rule does not stop a move to another drive, which deletes its
    /// source at the end.
    /// </summary>
    /// <param name="hasDeletion">Whether the operation contains a deletion.</param>
    /// <param name="mode">The delete mode.</param>
    /// <param name="status">The expected answer to Windows.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, ShellDeleteMode.RecycleOnly, Aborted)]
    [Arguments(false, ShellDeleteMode.RecycleOnly, 0)]
    [Arguments(true, ShellDeleteMode.RecycleIfPossible, 0)]
    [Arguments(true, ShellDeleteMode.Permanent, 0)]
    public async Task Run_PermanentDeletion_IsRefusedAsync(bool hasDeletion, ShellDeleteMode mode, int status)
    {
        var answer = -1;
        using var native = new NativeOperation { OnPerform = operation => answer = AskForDeletion(operation) };
        var builder = new ShellFileOperationBuilder().Move(Source, Folder).WithDeleteMode(mode);
        var request = (hasDeletion ? builder.Delete(Source) : builder).CreateRequest();
        _ = native.Run(request, null);

        await Assert.That(answer).IsEqualTo(status);
    }

    /// <summary>Asks the sink whether an item may be deleted permanently.</summary>
    /// <param name="native">The native object.</param>
    /// <returns>The answer.</returns>
    private static unsafe int AskForDeletion(NativeOperation native)
    {
        try
        {
            ((IFileOperationProgressSink*)native.Sink)->PreDeleteItem(0, (NativeShellItem*)native.GetItem(Source));
            return 0;
        }
        catch (COMException refusal)
        {
            return refusal.HResult;
        }
    }

    /// <summary>Calls the sink like Windows does.</summary>
    /// <param name="native">The native object.</param>
    private static unsafe void Notify(NativeOperation native)
    {
        var sink = (IFileOperationProgressSink*)native.Sink;
        var source = (NativeShellItem*)native.GetItem(Source);
        var folder = (NativeShellItem*)native.GetItem(Folder);
        sink->StartOperations();
        sink->UpdateProgress(Two, One);
        sink->PreCopyItem(0, source, folder, null);
        sink->PostCopyItem(0, source, folder, null, default, folder);
        sink->FinishOperations(default);
    }

    /// <summary>A native object for file operations with items that exist only in memory.</summary>
    private sealed unsafe class NativeOperation : IDisposable
    {
        /// <summary>The number that the native object gives to the registration.</summary>
        private const uint Registration = 42;

        /// <summary>The number of methods in the native interface.</summary>
        private const int SlotCount = 23;

        /// <summary>The number of methods in the native interface of an item.</summary>
        private const int ItemSlotCount = 8;

        /// <summary>The position of the method that reads the name of an item.</summary>
        private const int GetDisplayNameSlot = 5;

        /// <summary>The native object.</summary>
        private readonly ComObjectStub _operation;

        /// <summary>The items by path.</summary>
        private readonly Dictionary<string, ComObjectStub> _items = [];

        /// <summary>Restores the creation of items.</summary>
        private readonly IDisposable _creation;

        /// <summary>Initializes a new instance of the <see cref="NativeOperation"/> class.</summary>
        internal NativeOperation()
        {
            AdviseCall advise = Advise;
            NumberCall unadvise = (_, registration) => Record("Unadvise", $" {registration}");
            NumberCall setFlags = (_, flags) => Record("SetOperationFlags", $" {flags}");
            PointerCall setOwner = (_, window) => Record("SetOwnerWindow", $" {window}");
            RenameCall rename = (_, item, name, _) => Record("RenameItem", $" {GetPath(item)} {new string(name)}");
            TransferCall move = (_, item, folder, name, _) => Record("MoveItem", $" {GetPath(item)} {GetPath(folder)} {new string(name)}");
            TransferCall copy = (_, item, folder, name, _) => Record("CopyItem", $" {GetPath(item)} {GetPath(folder)} {new string(name)}");
            PointersCall delete = (_, item, _) => Record("DeleteItem", $" {GetPath(item)}");
            SimpleCall perform = Perform;
            AnswerCall wasStopped = GetAnyOperationsAborted;
            _operation = new(
                IFileOperation.IID_Guid,
                SlotCount,
                (Three, advise),
                (Four, unadvise),
                (Five, setFlags),
                (Nine, setOwner),
                (Twelve, rename),
                (Fourteen, move),
                (Sixteen, copy),
                (Eighteen, delete),
                (TwentyOne, perform),
                (TwentyTwo, wasStopped));
            foreach (var path in new[] { Source, Folder })
            {
                GetNameCall getName = (_, _, name) =>
                {
                    *name = Marshal.StringToCoTaskMemUni(path);
                    return 0;
                };
                _items.Add(path, new(NativeShellItem.IID_Guid, ItemSlotCount, (GetDisplayNameSlot, getName)));
            }

            _creation = ShellItems.OverrideCreateForTesting(CreateItem);
        }

        /// <summary>Calls a method without arguments.</summary>
        /// <param name="self">The object.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SimpleCall(IntPtr self);

        /// <summary>Calls a method with a number.</summary>
        /// <param name="self">The object.</param>
        /// <param name="value">The number.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int NumberCall(IntPtr self, uint value);

        /// <summary>Calls a method with a pointer.</summary>
        /// <param name="self">The object.</param>
        /// <param name="value">The pointer.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int PointerCall(IntPtr self, IntPtr value);

        /// <summary>Calls a method with two pointers.</summary>
        /// <param name="self">The object.</param>
        /// <param name="first">The first pointer.</param>
        /// <param name="second">The second pointer.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int PointersCall(IntPtr self, IntPtr first, IntPtr second);

        /// <summary>Registers a sink.</summary>
        /// <param name="self">The object.</param>
        /// <param name="sink">The sink.</param>
        /// <param name="registration">Receives the number of the registration.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int AdviseCall(IntPtr self, IntPtr sink, uint* registration);

        /// <summary>Answers a question.</summary>
        /// <param name="self">The object.</param>
        /// <param name="answer">Receives the answer.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int AnswerCall(IntPtr self, BOOL* answer);

        /// <summary>Renames an item.</summary>
        /// <param name="self">The object.</param>
        /// <param name="item">The item.</param>
        /// <param name="name">The name.</param>
        /// <param name="sink">The sink of the item.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int RenameCall(IntPtr self, IntPtr item, char* name, IntPtr sink);

        /// <summary>Copies or moves an item.</summary>
        /// <param name="self">The object.</param>
        /// <param name="item">The item.</param>
        /// <param name="folder">The destination.</param>
        /// <param name="name">The name.</param>
        /// <param name="sink">The sink of the item.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int TransferCall(IntPtr self, IntPtr item, IntPtr folder, char* name, IntPtr sink);

        /// <summary>Reads the name of an item.</summary>
        /// <param name="self">The item.</param>
        /// <param name="kind">The kind of the name.</param>
        /// <param name="name">Receives the name.</param>
        /// <returns>The native status.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetNameCall(IntPtr self, int kind, IntPtr* name);

        /// <summary>Gets the step that fails.</summary>
        internal string? FailedStep { get; init; }

        /// <summary>Gets the result of the operation.</summary>
        internal int Status { get; init; }

        /// <summary>Gets a value indicating whether something was stopped.</summary>
        internal bool WasStopped { get; init; }

        /// <summary>Gets the work while the operation runs.</summary>
        internal Action<NativeOperation>? OnPerform { get; init; }

        /// <summary>Gets the calls.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets the registered sink.</summary>
        internal IntPtr Sink { get; private set; }

        /// <summary>Gets the number of references that the code under test did not release.</summary>
        internal int References
        {
            get
            {
                var count = _operation.References;
                foreach (var item in _items.Values)
                {
                    count += item.References - One;
                }

                return count;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _creation.Dispose();
            _operation.Dispose();
            foreach (var item in _items.Values)
            {
                item.Dispose();
            }
        }

        /// <summary>Runs an operation with this object.</summary>
        /// <param name="request">The operation.</param>
        /// <param name="monitor">Receives the reports, or null.</param>
        /// <returns>The outcome.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ShellFileOperationResult Run(ShellFileOperationRequest request, IFileOperationMonitor? monitor) =>
            new ShellFileOperationEngine(() => _operation.Pointer).Run(request, monitor);

        /// <summary>Gets an item without a new reference.</summary>
        /// <param name="path">The path.</param>
        /// <returns>The item.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IntPtr GetItem(string path) => _items[path].Pointer;

        /// <summary>Reads the path of an item.</summary>
        /// <param name="item">The item.</param>
        /// <returns>The path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static string? GetPath(IntPtr item) => ShellItems.GetPath((NativeShellItem*)item);

        /// <summary>Creates an item that the code under test releases.</summary>
        /// <param name="path">The path.</param>
        /// <returns>The item.</returns>
        private IntPtr CreateItem(string path)
        {
            var item = GetItem(path);
            _ = Marshal.AddRef(item);
            return item;
        }

        /// <summary>Records a call.</summary>
        /// <param name="step">The method.</param>
        /// <param name="arguments">The arguments.</param>
        /// <returns>The native status.</returns>
        private int Record(string step, string arguments)
        {
            Calls.Add(step + arguments);
            return step == FailedStep ? Failure : 0;
        }

        /// <summary>Registers a sink.</summary>
        /// <param name="self">The object.</param>
        /// <param name="sink">The sink.</param>
        /// <param name="registration">Receives the number of the registration.</param>
        /// <returns>The native status.</returns>
        private int Advise(IntPtr self, IntPtr sink, uint* registration)
        {
            Sink = sink;
            *registration = Registration;
            return Record("Advise", string.Empty);
        }

        /// <summary>Runs the operation.</summary>
        /// <param name="self">The object.</param>
        /// <returns>The native status.</returns>
        private int Perform(IntPtr self)
        {
            _ = Record(PerformStep, string.Empty);
            OnPerform?.Invoke(this);
            return Status;
        }

        /// <summary>Tells whether something was stopped.</summary>
        /// <param name="self">The object.</param>
        /// <param name="answer">Receives the answer.</param>
        /// <returns>The native status.</returns>
        private int GetAnyOperationsAborted(IntPtr self, BOOL* answer)
        {
            *answer = WasStopped;
            return Record("GetAnyOperationsAborted", string.Empty);
        }
    }
}
