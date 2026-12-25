// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the application commands of a Windows Forms control.</summary>
public sealed class AppCommandFormsExtensionsTests
{
    /// <summary>The window of the messages.</summary>
    private const long Window = 0x1234;

    /// <summary>Checks the command and its source.</summary>
    /// <param name="parameter">The long parameter of the message.</param>
    /// <param name="command">The command.</param>
    /// <param name="source">The source.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x000E0000L, (int)AppCommand.MediaPlayPause, (int)AppCommandSource.Keyboard)]
    [Arguments(0x80010000L, (int)AppCommand.BrowserBackward, (int)AppCommandSource.Mouse)]
    [Arguments(unchecked((int)0x80020008), (int)AppCommand.BrowserForward, (int)AppCommandSource.Mouse)]
    [Arguments(0x10340000L, (int)AppCommand.MediaChannelDown, (int)AppCommandSource.Unknown)]
    public async Task SelectAppCommands_ReadsCommandAndSourceAsync(long parameter, int command, int source)
    {
        using var messages = new ManualObservable<WindowMessageInfo>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<AppCommandInput>();
        using var subscription = messages.SelectAppCommands().Subscribe(observer);

        messages.OnNext(WindowMessageInfo.Create(Window, (int)WindowsMessages.WM_APP, 0L, parameter));
        messages.OnNext(WindowMessageInfo.Create(Window, (int)WindowsMessages.WM_APPCOMMAND, Window, parameter));

        await Assert.That(observer.Values).IsEquivalentTo([new AppCommandInput((AppCommand)command, (AppCommandSource)source)], CollectionOrdering.Matching);
    }

    /// <summary>Checks that a missing control throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAppCommands_WithoutControl_ThrowsAsync()
    {
        System.Windows.Forms.Control control = null!;

        await Assert.That(() => control.ObserveAppCommands()).Throws<ArgumentNullException>().WithParameterName(nameof(control));
    }

    /// <summary>Checks that each observer gets each command once, and that the stream completes with the control. No program knows this command.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAppCommands_SharesTheMessagesOfTheControlAsync()
    {
        const nint UnknownCommand = 0x0FFE0000;
        const int CommandWithoutName = 0x0FFE;
        AppCommandInput expected = new((AppCommand)CommandWithoutName, AppCommandSource.Keyboard);
        var control = new System.Windows.Forms.Control();
        control.CreateControl();
        var stream = control.ObserveAppCommands();
        var first = new CoreInteropCoverageTests.RecordingObserver<AppCommandInput>();
        var late = new CoreInteropCoverageTests.RecordingObserver<AppCommandInput>();
        using var subscription = stream.Subscribe(first);

        _ = User32.User32Api.SendMessage(control.Handle, WindowsMessages.WM_APPCOMMAND, control.Handle, UnknownCommand);
        using var lateSubscription = stream.Subscribe(late);

        await Assert.That(first.Values).IsEquivalentTo([expected], CollectionOrdering.Matching);
        await Assert.That(late.Values).IsEmpty();

        control.Dispose();
        await Assert.That(first.Completed).IsTrue();
        await Assert.That(late.Completed).IsTrue();
    }

    /// <summary>Checks that the stream of a disposed control completes at once, and that a disposed control has no new stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAppCommands_DisposedControl_CompletesOrThrowsAsync()
    {
        var control = new System.Windows.Forms.Control();
        var stream = control.ObserveAppCommands();
        var observer = new CoreInteropCoverageTests.RecordingObserver<AppCommandInput>();
        control.Dispose();
        using var subscription = stream.Subscribe(observer);

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(() => control.ObserveAppCommands()).Throws<ObjectDisposedException>();
    }
}
