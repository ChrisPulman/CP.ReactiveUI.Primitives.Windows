// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the settings of a file operation and its reports, without a change of any file.</summary>
public sealed class ShellFileOperationBuilderTests
{
    /// <summary>A file.</summary>
    private const string Source = @"C:\Data\a.txt";

    /// <summary>A folder.</summary>
    private const string Folder = @"C:\Backup";

    /// <summary>A new name.</summary>
    private const string NewName = "b.txt";

    /// <summary>The flags of an operation without a window.</summary>
    private const int SilentFlags = 0x100614;

    /// <summary>The error of a stopped operation: <c>E_ABORT</c>.</summary>
    private const int Aborted = unchecked((int)0x80004004);

    /// <summary>The result of an item that the user skipped: <c>COPYENGINE_S_USER_IGNORED</c>.</summary>
    private const int Skipped = 0x00270005;

    /// <summary>Verifies the defaults, the full paths, and that later changes do not reach a request.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateRequest_CopiesActionsAsync()
    {
        var builder = new ShellFileOperationBuilder().Copy(Source, Folder).Copy(Source, Folder, NewName);
        var first = builder.CreateRequest();
        _ = builder.Move(Source, @"C:\Data\..\Backup").Move(Source, Folder, NewName).Rename(Source, NewName).Delete("relative.txt")
            .WithDeleteMode(ShellDeleteMode.Permanent).WithOptions(ShellFileOperationOptions.RenameOnCollision).WithoutUserInterface().WithOwner(new(Five));
        var second = builder.CreateRequest();

        await Assert.That(first.Items.Length).IsEqualTo(Two);
        await Assert.That(first.DeleteMode).IsEqualTo(ShellDeleteMode.RecycleOnly);
        await Assert.That(first.Options).IsEqualTo(ShellFileOperationOptions.NoConfirmCreateFolder);
        await Assert.That(first.Owner.IsNull).IsTrue();
        await Assert.That(second.Items).IsEquivalentTo(
        [
            new ShellFileOperationItem(ShellFileAction.Copy, Source, Folder, null),
            new ShellFileOperationItem(ShellFileAction.Copy, Source, Folder, NewName),
            new ShellFileOperationItem(ShellFileAction.Move, Source, Folder, null),
            new ShellFileOperationItem(ShellFileAction.Move, Source, Folder, NewName),
            new ShellFileOperationItem(ShellFileAction.Rename, Source, null, NewName),
            new ShellFileOperationItem(ShellFileAction.Delete, Path.GetFullPath("relative.txt"), null, null),
        ],
        CollectionOrdering.Matching);
        await Assert.That(second.DeleteMode).IsEqualTo(ShellDeleteMode.Permanent);
        await Assert.That((int)second.Options).IsEqualTo(SilentFlags | (int)ShellFileOperationOptions.RenameOnCollision);
        await Assert.That(second.Owner == new HWND(new IntPtr(Five))).IsTrue();
    }

    /// <summary>Verifies wrong arguments and an empty operation are rejected at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WrongArguments_ThrowAsync()
    {
        var builder = new ShellFileOperationBuilder();

        _ = await Assert.That(() => builder.Copy(string.Empty, Folder)).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(() => builder.Move(Source, null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(() => builder.Rename(Source, " ")).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(() => builder.Copy(Source, Folder, @"Sub\b.txt")).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(() => builder.Move(Source, Folder, "Sub/b.txt")).ThrowsExactly<ArgumentException>();
        _ = await Assert.That(() => builder.Delete(null!)).ThrowsExactly<ArgumentNullException>();
        _ = await Assert.That(() => builder.WithDeleteMode((ShellDeleteMode)Three)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(builder.Execute).ThrowsExactly<InvalidOperationException>();
        _ = await Assert.That(builder.Observe).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Verifies the options have the values of the native flags.</summary>
    /// <param name="options">The option.</param>
    /// <param name="flag">The native flag.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ShellFileOperationOptions.HideProgress, FILEOPERATION_FLAGS.FOF_SILENT)]
    [Arguments(ShellFileOperationOptions.RenameOnCollision, FILEOPERATION_FLAGS.FOF_RENAMEONCOLLISION)]
    [Arguments(ShellFileOperationOptions.NoConfirmation, FILEOPERATION_FLAGS.FOF_NOCONFIRMATION)]
    [Arguments(ShellFileOperationOptions.NoConfirmCreateFolder, FILEOPERATION_FLAGS.FOF_NOCONFIRMMKDIR)]
    [Arguments(ShellFileOperationOptions.NoErrorDialogs, FILEOPERATION_FLAGS.FOF_NOERRORUI)]
    [Arguments(ShellFileOperationOptions.NoSecurityAttributes, FILEOPERATION_FLAGS.FOF_NOCOPYSECURITYATTRIBS)]
    [Arguments(ShellFileOperationOptions.NoRecursion, FILEOPERATION_FLAGS.FOF_NORECURSION)]
    [Arguments(ShellFileOperationOptions.NoConnectedItems, FILEOPERATION_FLAGS.FOF_NO_CONNECTED_ELEMENTS)]
    [Arguments(ShellFileOperationOptions.PreferHardLink, FILEOPERATION_FLAGS.FOFX_PREFERHARDLINK)]
    [Arguments(ShellFileOperationOptions.ShowElevationPrompt, FILEOPERATION_FLAGS.FOFX_SHOWELEVATIONPROMPT)]
    [Arguments(ShellFileOperationOptions.StopOnFirstError, FILEOPERATION_FLAGS.FOFX_EARLYFAILURE)]
    [Arguments(ShellFileOperationOptions.PreserveFileExtensions, FILEOPERATION_FLAGS.FOFX_PRESERVEFILEEXTENSIONS)]
    [Arguments(ShellFileOperationOptions.KeepNewerFile, FILEOPERATION_FLAGS.FOFX_KEEPNEWERFILE)]
    [Arguments(ShellFileOperationOptions.KeepSecurityOnMove, FILEOPERATION_FLAGS.FOFX_MOVEACLSACROSSVOLUMES)]
    public async Task Options_AreNativeFlagsAsync(ShellFileOperationOptions options, object flag) =>
        await Assert.That(Convert.ToInt64(options, CultureInfo.InvariantCulture)).IsEqualTo(Convert.ToInt64(flag, CultureInfo.InvariantCulture));

    /// <summary>Verifies the flags that the delete mode, a missing user, and an old Windows version add.</summary>
    /// <param name="mode">The delete mode.</param>
    /// <param name="hasDeletion">Whether the operation deletes something.</param>
    /// <param name="options">The options.</param>
    /// <param name="isInteractive">Whether a user can answer.</param>
    /// <param name="isWindows8OrLater">Whether Windows is new enough.</param>
    /// <param name="flags">The expected flags.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ShellDeleteMode.RecycleOnly, true, ShellFileOperationOptions.None, true, true, 0x20084040U)]
    [Arguments(ShellDeleteMode.RecycleOnly, true, ShellFileOperationOptions.NoConfirmation, true, true, 0x20080050U)]
    [Arguments(ShellDeleteMode.RecycleIfPossible, false, ShellFileOperationOptions.HideProgress, true, false, 0x4044U)]
    [Arguments(ShellDeleteMode.RecycleIfPossible, true, ShellFileOperationOptions.None, false, false, 0x654U)]
    [Arguments(ShellDeleteMode.Permanent, true, ShellFileOperationOptions.None, true, true, 0U)]
    [Arguments(ShellDeleteMode.Permanent, false, ShellFileOperationOptions.None, false, true, 0x654U)]
    public async Task NativeFlags_FollowRulesAsync(
        ShellDeleteMode mode,
        bool hasDeletion,
        ShellFileOperationOptions options,
        bool isInteractive,
        bool isWindows8OrLater,
        uint flags)
    {
        var action = hasDeletion ? ShellFileAction.Delete : ShellFileAction.Copy;
        var request = new ShellFileOperationRequest([new(action, Source, null, null)], mode, options, default);

        await Assert.That((uint)request.GetNativeFlags(isInteractive, isWindows8OrLater)).IsEqualTo(flags);
    }

    /// <summary>Verifies the operation runs in a single-threaded apartment and returns the outcome.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_ReturnsOutcomeAsync()
    {
        var result = new ShellFileOperationResult();
        var engine = new FakeFileOperationEngine(_ => result);
        var actual = new ShellFileOperationBuilder().Delete(Source).Execute(engine);

        await Assert.That(actual).IsSameReferenceAs(result);
        await Assert.That(engine.Requests.Count).IsEqualTo(One);
        await Assert.That(engine.Apartment).IsEqualTo(ApartmentState.STA);
    }

    /// <summary>Verifies an operation is successful only when each item is done.</summary>
    /// <param name="itemError">The result of the item.</param>
    /// <param name="error">The result of the operation.</param>
    /// <param name="wasAborted">Whether something was stopped.</param>
    /// <param name="isSuccess">The expected outcome.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, false, true)]
    [Arguments(One, One, false, true)]
    [Arguments(Aborted, 0, false, false)]
    [Arguments(Skipped, 0, false, false)]
    [Arguments(0, Aborted, false, false)]
    [Arguments(0, 0, true, false)]
    public async Task IsSuccess_NeedsEveryItemAsync(int itemError, int error, bool wasAborted, bool isSuccess)
    {
        var item = new ShellFileItemResult { ErrorCode = itemError };
        var result = new ShellFileOperationResult { Items = [item], ErrorCode = error, WasAborted = wasAborted };

        await Assert.That(result.IsSuccess).IsEqualTo(isSuccess);
    }

    /// <summary>Verifies the reports arrive in their order, and that each subscription runs the operation again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ReportsProgressAsync()
    {
        var result = new ShellFileOperationResult();
        var engine = new FakeFileOperationEngine(monitor =>
        {
            monitor!.Report(new() { Kind = ShellFileOperationProgressKind.Started });
            monitor.Report(new() { Kind = ShellFileOperationProgressKind.Progress, Fraction = HalfFloat });
            return result;
        });
        var stream = new ShellFileOperationBuilder().Delete(Source).Observe(engine, static run => run());
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellFileOperationProgress>();
        using var subscription = stream.Subscribe(observer);
        using var secondSubscription = stream.Subscribe(new CoreInteropCoverageTests.RecordingObserver<ShellFileOperationProgress>());

        await Assert.That(engine.Requests.Count).IsEqualTo(Two);
        await Assert.That(observer.Values.ConvertAll(static progress => progress.Kind)).IsEquivalentTo(
        [
            ShellFileOperationProgressKind.Started,
            ShellFileOperationProgressKind.Progress,
            ShellFileOperationProgressKind.Completed,
        ],
        CollectionOrdering.Matching);
        await Assert.That(observer.Values[Two].Result).IsSameReferenceAs(result);
        await Assert.That(observer.Values[Two].Fraction).IsEqualTo(OneAndHalfDouble - HalfFloat);
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies an operation that did not do everything keeps its last fraction and still completes the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_AbortedOperation_CompletesAsync()
    {
        var engine = new FakeFileOperationEngine(static monitor =>
        {
            monitor!.Report(new() { Kind = ShellFileOperationProgressKind.Progress, Fraction = HalfFloat });
            return new() { WasAborted = true };
        });
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellFileOperationProgress>();
        using var subscription = new ShellFileOperationBuilder().Delete(Source).Observe(engine, static run => run()).Subscribe(observer);

        await Assert.That(observer.Values[One].Result!.IsSuccess).IsFalse();
        await Assert.That(observer.Values[One].Fraction).IsEqualTo(HalfFloat);
        await Assert.That(observer.Completed).IsTrue();
    }

    /// <summary>Verifies an operation that cannot start ends the stream with the error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_FailedStart_ReportsErrorAsync()
    {
        var failure = new NativeWin32Exception(Two);
        var engine = new FakeFileOperationEngine(_ => throw failure);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellFileOperationProgress>();
        using var subscription = new ShellFileOperationBuilder().Delete(Source).Observe(engine, static run => run()).Subscribe(observer);

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(observer.Completed).IsFalse();
    }

    /// <summary>Verifies the end of the subscription cancels the operation and stops all reports, also after a failure.</summary>
    /// <param name="hasFailed">Whether the operation fails after the end of the subscription.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Observe_Dispose_CancelsAsync(bool hasFailed)
    {
        Action? run = null;
        IDisposable? subscription = null;
        var wasCancelled = false;
        var engine = new FakeFileOperationEngine(monitor =>
        {
            monitor!.Report(new() { Kind = ShellFileOperationProgressKind.Started });
            subscription!.Dispose();
            wasCancelled = monitor.IsCancelled;
            monitor.Report(new() { Kind = ShellFileOperationProgressKind.Progress });
            return hasFailed ? throw new NativeWin32Exception(Two) : new();
        });
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellFileOperationProgress>();
        subscription = new ShellFileOperationBuilder().Delete(Source).Observe(engine, start => run = start).Subscribe(observer);
        run!();
        run();

        await Assert.That(wasCancelled).IsTrue();
        await Assert.That(engine.Requests.Count).IsEqualTo(One);
        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies a cancelled operation reports nothing to its observer, however it ends.</summary>
    /// <param name="hasFailed">Whether the operation fails after the end of the subscription.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Subscription_Cancelled_ReportsNothingAsync(bool hasFailed)
    {
        ShellFileOperationSubscription? subscription = null;
        var engine = new FakeFileOperationEngine(monitor =>
        {
            subscription!.Dispose();
            monitor!.Report(new() { Kind = ShellFileOperationProgressKind.Started });
            return hasFailed ? throw new NativeWin32Exception(Two) : new();
        });
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellFileOperationProgress>();
        subscription = new(new ShellFileOperationBuilder().Delete(Source).CreateRequest(), engine, observer);
        subscription.Run();

        await Assert.That(engine.Requests.Count).IsEqualTo(One);
        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies an exception of the observer cancels the operation and goes to its error handler, not to Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ThrowingObserver_CancelsAsync()
    {
        using var log = new RecordedLog();
        var wasCancelled = false;
        var failure = new InvalidOperationException("observer");
        var observer = new ThrowingObserver<ShellFileOperationProgress>(failure);
        var engine = new FakeFileOperationEngine(monitor =>
        {
            monitor!.Report(new() { Kind = ShellFileOperationProgressKind.Started });
            wasCancelled = monitor.IsCancelled;
            return new();
        });
        using var subscription = new ShellFileOperationBuilder().Delete(Source).Observe(engine, static run => run()).Subscribe(observer);

        await Assert.That(wasCancelled).IsTrue();
        await Assert.That(observer.ValueCount).IsEqualTo(One);
        await Assert.That(observer.Errors.Count).IsEqualTo(One);
        await Assert.That(observer.Errors[0]).IsSameReferenceAs(failure);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
    }
}
