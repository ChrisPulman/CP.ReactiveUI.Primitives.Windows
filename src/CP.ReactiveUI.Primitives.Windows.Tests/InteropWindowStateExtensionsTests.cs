// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies topmost windows, windows that captures leave out, and window pictures with a window of the test.</summary>
public sealed class InteropWindowStateExtensionsTests
{
    /// <summary>Verifies a window becomes topmost and normal again, at the same place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetTopmost_RealWindow_ChangesTheStateAsync()
    {
        using var form = CreateForm();
        var window = form.AsInteropWindow();
        var bounds = form.Bounds;

        await Assert.That(window.IsTopmost()).IsFalse();
        await Assert.That(window.SetTopmost(true)).IsTrue();
        await Assert.That(window.IsTopmost()).IsTrue();
        await Assert.That(window.SetTopmost(false)).IsTrue();
        await Assert.That(window.IsTopmost()).IsFalse();
        await Assert.That(form.Bounds).IsEqualTo(bounds);
    }

    /// <summary>Verifies the result tells when the window keeps its state although Windows accepts the call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetTopmost_OrderIsKept_ReturnsWhetherTheStateFitsAsync()
    {
        using var form = new FixedOrderForm();
        form.Show();
        var window = form.AsInteropWindow();

        await Assert.That(window.SetTopmost(true)).IsFalse();
        await Assert.That(window.IsTopmost()).IsFalse();
        await Assert.That(window.SetTopmost(false)).IsTrue();
    }

    /// <summary>Verifies the result is right for a window that was never shown. Windows can accept or ignore the change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetTopmost_WindowNeverShown_ReturnsWhetherTheStateFitsAsync()
    {
        using var form = new Form();
        var window = new InteropWindow(form.Handle);
        var isChanged = window.SetTopmost(true);

        await Assert.That(window.IsTopmost()).IsEqualTo(isChanged);
        await Assert.That(window.SetTopmost(false)).IsTrue();
        await Assert.That(window.IsTopmost()).IsFalse();
    }

    /// <summary>Verifies the exclusion is set and removed. Windows accepts it only while it composes the desktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetExcludedFromCapture_RealWindow_MatchesTheStateAsync()
    {
        using var form = CreateForm();
        var window = form.AsInteropWindow();

        var isAccepted = window.SetExcludedFromCapture(true);
        var isExcluded = window.IsExcludedFromCapture();
        _ = window.SetExcludedFromCapture(false);

        await Assert.That(isExcluded).IsEqualTo(isAccepted);
        await Assert.That(window.IsExcludedFromCapture()).IsFalse();
    }

    /// <summary>Verifies each Windows version gets the strongest exclusion that it knows.</summary>
    /// <param name="build">The Windows build.</param>
    /// <param name="expected">The expected exclusion.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(18_363, WindowDisplayAffinity.Monitor)]
    [Arguments(19_041, WindowDisplayAffinity.ExcludeFromCapture)]
    public async Task SetExcludedFromCapture_Version_SelectsTheExclusionAsync(int build, WindowDisplayAffinity expected)
    {
        using var version = WindowsVersion.OverrideVersionProviderForTesting(() => new(Ten, Zero, build));
        using var form = CreateForm();
        var window = form.AsInteropWindow();

        var isAccepted = window.SetExcludedFromCapture(true);
        _ = User32Api.GetWindowDisplayAffinity(form.Handle, out var affinity);

        await Assert.That(affinity).IsEqualTo(isAccepted ? expected : WindowDisplayAffinity.None);
        await Assert.That(window.IsExcludedFromCapture()).IsEqualTo(isAccepted);
    }

    /// <summary>Verifies a picture has the size of the part that the flags select, also when an app combines them.</summary>
    /// <param name="flags">The copy flags.</param>
    /// <param name="isClientOnly">Whether the picture shows only the client area.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(PrintWindowFlags.PW_COMPLETE, false)]
    [Arguments(PrintWindowFlags.PW_CLIENTONLY, true)]
    [Arguments(PrintWindowFlags.PW_RENDERFULLCONTENT, false)]
    [Arguments((PrintWindowFlags)Three, true)]
    public async Task PrintWindow_Flags_SelectTheSizeAsync(PrintWindowFlags flags, bool isClientOnly)
    {
        using var form = CreateForm();

        using var picture = form.AsInteropWindow().PrintWindow(flags);

        await Assert.That(picture.Size).IsEqualTo(isClientOnly ? form.ClientSize : form.Size);
    }

    /// <summary>Verifies a missing window has no state and accepts none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingHandle_ReturnFalseAsync()
    {
        var window = new InteropWindow(IntPtr.Zero);

        await Assert.That(window.IsTopmost()).IsFalse();
        await Assert.That(window.SetTopmost(true)).IsFalse();
        await Assert.That(window.SetTopmost(false)).IsFalse();
        await Assert.That(window.IsExcludedFromCapture()).IsFalse();
        await Assert.That(window.SetExcludedFromCapture(true)).IsFalse();
        await Assert.That(window.PrintWindow(PrintWindowFlags.PW_CLIENTONLY)).IsNull();
    }

    /// <summary>Verifies a missing window object is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingWindow_AreRejectedAsync()
    {
        IInteropWindow window = null;

        await Assert.That(() => window.IsTopmost()).Throws<ArgumentNullException>();
        await Assert.That(() => window.SetTopmost(true)).Throws<ArgumentNullException>();
        await Assert.That(() => window.IsExcludedFromCapture()).Throws<ArgumentNullException>();
        await Assert.That(() => window.SetExcludedFromCapture(true)).Throws<ArgumentNullException>();
    }

    /// <summary>Creates and shows a form.</summary>
    /// <returns>The form.</returns>
    private static Form CreateForm()
    {
        var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Left = Hundred, Top = Hundred, Width = ThreeHundred, Height = TwoHundred };
        form.Show();
        return form;
    }

    /// <summary>A form that keeps its place in the order of the windows. Windows reports success to a caller that changes it.</summary>
    private sealed class FixedOrderForm : Form
    {
        /// <summary>The offset of the flags in WINDOWPOS. Two handles and four numbers come before them.</summary>
        private static readonly int FlagsOffset = (Two * IntPtr.Size) + (Four * sizeof(int));

        /// <inheritdoc />
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (int)WindowsMessages.WM_WINDOWPOSCHANGING)
            {
                Marshal.WriteInt32(m.LParam, FlagsOffset, Marshal.ReadInt32(m.LParam, FlagsOffset) | (int)WindowPos.SWP_NOZORDER);
            }

            base.WndProc(ref m);
        }
    }
}
