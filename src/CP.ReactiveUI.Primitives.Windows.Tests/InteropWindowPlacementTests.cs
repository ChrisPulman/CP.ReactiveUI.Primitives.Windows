// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.TypeConverters;
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that a window of the test opens where the user can reach it, and reports its placement.</summary>
public sealed class InteropWindowPlacementTests
{
    /// <summary>The working area of the only display that the test provides.</summary>
    private static readonly NativeRect WorkingArea = new(Hundred, Hundred, NineHundred, 600);

    /// <summary>The bounds of the window.</summary>
    private static readonly NativeRect FormBounds = new(TwoHundred, TwoHundred, ThreeHundred, TwoHundred);

    /// <summary>The bounds of a window that the user cannot reach.</summary>
    private static readonly NativeRect HiddenBounds = new(3_000, TwoHundred, ThreeHundred, TwoHundred);

    /// <summary>The bounds that such a window gets in the working area.</summary>
    private static readonly NativeRect MovedBounds = new(700, TwoHundred, ThreeHundred, TwoHundred);

    /// <summary>Verifies a window outside the display moves into it, and its cached state is forgotten.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RestorePlacement_HiddenTitleBar_MovesTheWindowAsync()
    {
        using var displays = ProvideDisplay();
        using var operations = InteropWindowExtensions.OverrideOperationsForTesting(new RecordingPlacementOperations());
        using var form = CreateForm(HiddenBounds);
        var window = form.AsInteropWindow();

        var result = window.RestorePlacement(window.GetPlacement());

        await Assert.That(result).IsSameReferenceAs(window);
        await Assert.That(window.Info).IsNull();
        await Assert.That(window.Placement).IsNull();
        await Assert.That(ReadBounds(window)).IsEqualTo(MovedBounds);
    }

    /// <summary>Verifies a window that the user can reach stays, and a minimized one is opened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RestorePlacement_ReachableTitleBar_KeepsTheBoundsAsync()
    {
        using var displays = ProvideDisplay();
        var recorded = new RecordingPlacementOperations();
        using var operations = InteropWindowExtensions.OverrideOperationsForTesting(recorded);
        using var form = CreateForm(FormBounds);
        var placement = form.RetrievePlacement();
        placement.ShowCmd = ShowWindowCommands.ShowMinimized;

        var window = form.RestorePlacement(placement);

        await Assert.That(recorded.Placement.ShowCmd).IsEqualTo(ShowWindowCommands.Normal);
        await Assert.That(ReadBounds(window)).IsEqualTo(FormBounds);
    }

    /// <summary>Verifies Windows alone places a maximized window, and only the position for later is corrected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RestorePlacement_Maximized_CorrectsOnlyTheNormalPositionAsync()
    {
        using var displays = ProvideDisplay();
        var recorded = new RecordingPlacementOperations();
        using var operations = InteropWindowExtensions.OverrideOperationsForTesting(recorded);
        using var form = CreateForm(HiddenBounds);
        var placement = form.RetrievePlacement();
        placement.ShowCmd = ShowWindowCommands.Maximize;
        placement.NormalPosition = HiddenBounds;

        var window = form.RestorePlacement(placement);

        await Assert.That(recorded.Placement.ShowCmd).IsEqualTo(ShowWindowCommands.Maximize);
        await Assert.That(recorded.Placement.NormalPosition).IsEqualTo(MovedBounds);
        await Assert.That(ReadBounds(window)).IsEqualTo(HiddenBounds);
    }

    /// <summary>Verifies Windows opens a maximized window at once, and gives it the saved bounds later.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RestorePlacement_SavedMaximizedWindow_IsRestoredLaterAsync()
    {
        using var form = CreateForm(FormBounds);
        var placement = form.RetrievePlacement();
        placement.ShowCmd = ShowWindowCommands.ShowMinimized;
        placement.Flags = WindowPlacementFlags.RestoreToMaximized;
        form.Location = new(TwoHundred + Forty, TwoHundred + Sixty);

        var window = form.RestorePlacement(placement);
        var isMaximized = window.IsMaximized();
        _ = window.Restore();

        await Assert.That(isMaximized).IsTrue();
        await Assert.That(ReadBounds(window)).IsEqualTo(FormBounds);
    }

    /// <summary>Verifies the placement of a closed window, which has no content, neither hides nor moves a window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RestorePlacement_EmptyPlacement_ChangesNothingAsync()
    {
        var recorded = new RecordingPlacementOperations();
        using var operations = InteropWindowExtensions.OverrideOperationsForTesting(recorded);
        using var form = CreateForm(FormBounds);

        var window = form.RestorePlacement(new InteropWindow(IntPtr.Zero).GetPlacement());

        await Assert.That(recorded.Count).IsEqualTo(Zero);
        await Assert.That(ReadBounds(window)).IsEqualTo(FormBounds);
    }

    /// <summary>Verifies a placement survives as text and brings the window back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RestorePlacement_SavedText_BringsTheWindowBackAsync()
    {
        var converter = new WindowPlacementTypeConverter();
        using var form = CreateForm(FormBounds);
        var placement = form.RetrievePlacement();
        var text = converter.ConvertToInvariantString(placement);
        form.Location = new(TwoHundred + Forty, TwoHundred + Sixty);

        var window = form.RestorePlacement((WindowPlacement)converter.ConvertFromInvariantString(text));

        await Assert.That(window.GetPlacement(true).NormalPosition).IsEqualTo(placement.NormalPosition);
        await Assert.That(ReadBounds(window)).IsEqualTo(FormBounds);
    }

    /// <summary>Verifies a WPF window is restored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RestorePlacement_WpfWindow_IsRestoredAsync()
    {
        var window = new System.Windows.Window { Width = ThreeHundred, Height = TwoHundred, Left = Hundred, Top = Hundred, ShowInTaskbar = false };
        try
        {
            window.Show();
            var placement = window.RetrievePlacement();

            var restored = window.RestorePlacement(placement);

            await Assert.That(((IInteropWindow)restored).Handle).IsEqualTo(window.Handle);
            await Assert.That(restored.GetPlacement().NormalPosition).IsEqualTo(placement.NormalPosition);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Verifies each new placement of the window is published once, and the hook is removed at the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePlacementChanges_Moves_ArePublishedOnceAsync()
    {
        var hook = new HookOperationsStub(new(One));
        using var hookScope = WinEventHook.OverrideOperationsForTesting(hook);
        using var form = CreateForm(FormBounds);
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowPlacement>();
        var subscription = form.AsInteropWindow().ObservePlacementChanges().Subscribe(observer);
        var first = form.RetrievePlacement();

        hook.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, form.Handle);
        hook.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, form.Handle);
        form.Location = new(TwoHundred + Forty, TwoHundred + Sixty);
        hook.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, IntPtr.Zero);
        hook.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, form.Handle);
        subscription.Dispose();

        await Assert.That(hook.Range).IsEqualTo((WinEvents.EVENT_OBJECT_LOCATIONCHANGE, WinEvents.EVENT_OBJECT_LOCATIONCHANGE));
        await Assert.That(observer.Values).IsEquivalentTo([first, form.RetrievePlacement()], CollectionOrdering.Matching);
        await Assert.That(hook.Removals).IsEqualTo(One);
    }

    /// <summary>Verifies a late event of a closed window gives no placement, so an app does not save one without content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePlacementChanges_ClosedWindow_GivesNoValueAsync()
    {
        var hook = new HookOperationsStub(new(One));
        using var hookScope = WinEventHook.OverrideOperationsForTesting(hook);
        using var form = CreateForm(FormBounds);
        var handle = form.Handle;
        var observer = new CoreInteropCoverageTests.RecordingObserver<WindowPlacement>();
        using var subscription = form.AsInteropWindow().ObservePlacementChanges().Subscribe(observer);

        form.Close();
        hook.Raise(WinEvents.EVENT_OBJECT_LOCATIONCHANGE, handle);

        await Assert.That(observer.Values).IsEmpty();
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies a missing window is rejected before anything runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingWindow_AreRejectedAsync()
    {
        IInteropWindow window = null;
        Form form = null;
        System.Windows.Window wpfWindow = null;

        await Assert.That(() => window.RestorePlacement(WindowPlacement.Create())).Throws<ArgumentNullException>();
        await Assert.That(window.ObservePlacementChanges).Throws<ArgumentNullException>();
        await Assert.That(() => form.RestorePlacement(WindowPlacement.Create())).Throws<ArgumentNullException>();
        await Assert.That(() => wpfWindow.RestorePlacement(WindowPlacement.Create())).Throws<ArgumentNullException>();
    }

    /// <summary>Provides one display.</summary>
    /// <returns>A scope that restores the displays of Windows.</returns>
    private static IDisposable ProvideDisplay()
    {
        DisplayInfo[] displays = [new() { Bounds = WorkingArea, WorkingArea = WorkingArea, IsPrimary = true }];
        return DisplayTopology.ExchangeSources(SharedMessageWindow.ObserveWindowMessages, () => displays);
    }

    /// <summary>
    /// Reads the bounds that were set. Windows 10 and later correct the bounds of <see cref="IInteropWindow" /> by the invisible border when nobody asks for the
    /// real ones.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The bounds with the invisible border.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NativeRect ReadBounds(IInteropWindow window) => window.GetInfo(forceUpdate: true, autoCorrect: false).Bounds;

    /// <summary>Creates and shows a form.</summary>
    /// <param name="bounds">The bounds of the form.</param>
    /// <returns>The form.</returns>
    private static Form CreateForm(NativeRect bounds)
    {
        var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual };
        form.SetBounds(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        form.Show();
        return form;
    }

    /// <summary>Records placements without applying them.</summary>
    private sealed class RecordingPlacementOperations : InteropWindowExtensions.InteropWindowOperations
    {
        /// <summary>Gets the number of placements.</summary>
        internal int Count { get; private set; }

        /// <summary>Gets the last placement.</summary>
        internal WindowPlacement Placement { get; private set; }

        /// <inheritdoc />
        internal override bool SetWindowPlacement(IntPtr windowHandle, ref WindowPlacement placement)
        {
            Count++;
            Placement = placement;
            return true;
        }
    }
}
