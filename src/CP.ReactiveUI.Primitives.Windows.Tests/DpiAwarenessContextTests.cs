// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using DialogDpiBehaviors = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Enums.DialogDpiChangeBehaviors;
#else
using DialogDpiBehaviors = CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Enums.DialogDpiChangeBehaviors;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests for DPI awareness contexts, using exports that return opaque context handles as Windows does.</summary>
public sealed class DpiAwarenessContextTests
{
    /// <summary>The value of the first dialog behavior flag that follows the resize flag.</summary>
    private const int ControlRelayoutFlag = 4;

    /// <summary>An opaque handle that describes the per-monitor context and is negative when it is cut to 32 bits.</summary>
    private static readonly IntPtr PerMonitorHandle = unchecked((nint)0x80006010L);

    /// <summary>An opaque handle that describes no context that Windows defines.</summary>
    private static readonly IntPtr UnknownHandle = new(CoverageTestValues.TwoHundredFiftyFive);

    /// <summary>Verifies thread and window contexts are translated from opaque handles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpaqueContextHandles_MapToDefinedContextsAsync()
    {
        var exports = new ContextExports();
        using var replacement = exports.Install();
        DpiAwarenessContext[] contexts =
        [
            DpiAwarenessContext.PerMonitorAwareV2,
            DpiAwarenessContext.PerMonitorAware,
            DpiAwarenessContext.SystemAware,
            DpiAwarenessContext.Unaware,
            DpiAwarenessContext.UnawareGdiScaled,
        ];

        foreach (var context in contexts)
        {
            exports.CurrentContext = ContextExports.CreateOpaqueHandle(context);
            exports.WindowContext = exports.CurrentContext;

            await Assert.That(NativeDpiMethods.GetThreadDpiAwarenessContext()).IsEqualTo(context);
            await Assert.That(NativeDpiMethods.GetWindowDpiAwarenessContext(new(One))).IsEqualTo(context);
            await Assert.That(NativeDpiMethods.SetThreadDpiAwarenessContext(DpiAwarenessContext.Unaware)).IsEqualTo(context);
            await Assert.That(NativeDpiMethods.AreDpiAwarenessContextsEqual(context, context)).IsTrue();
        }

        exports.CurrentContext = UnknownHandle;
        exports.WindowContext = IntPtr.Zero;

        await Assert.That(NativeDpiMethods.GetThreadDpiAwarenessContext()).IsEqualTo(DpiAwarenessContext.None);
        await Assert.That(NativeDpiMethods.GetWindowDpiAwarenessContext(IntPtr.Zero)).IsEqualTo(DpiAwarenessContext.None);
        await Assert.That(NativeDpiMethods.AreDpiAwarenessContextsEqual(DpiAwarenessContext.SystemAware, DpiAwarenessContext.Unaware)).IsFalse();
        await Assert.That((int)contexts[Four]).IsEqualTo(-Five);
    }

    /// <summary>Verifies a scope restores exactly the handle that Windows returned.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScopedContext_RestoresExactPreviousHandleAsync()
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();

        await Assert.That(NativeDpiMethods.GetThreadDpiAwarenessContext()).IsEqualTo(DpiAwarenessContext.PerMonitorAware);

        var scope = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.PerMonitorAwareV2);
        scope.Dispose();
        scope.Dispose();

        await Assert.That(exports.AssignedContexts.Count).IsEqualTo(Two);
        await Assert.That(exports.AssignedContexts[Zero]).IsEqualTo(new((int)DpiAwarenessContext.PerMonitorAwareV2));
        await Assert.That(exports.AssignedContexts[One]).IsEqualTo(PerMonitorHandle);
    }

    /// <summary>Verifies a scope that is disposed on another thread leaves the context of that thread alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScopedContext_DisposedOnAnotherThread_ChangesNothingAsync()
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();
        var scope = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.PerMonitorAwareV2);

        var thread = new Thread(scope.Dispose);
        thread.Start();
        thread.Join();

        await Assert.That(exports.AssignedContexts.Count).IsEqualTo(One);
    }

    /// <summary>Verifies scopes that overlap on one thread restore the first context, whatever the order in which they end.</summary>
    /// <param name="first">The index of the scope that ends first.</param>
    /// <param name="second">The index of the scope that ends second.</param>
    /// <param name="third">The index of the scope that ends last.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 1, 2)]
    [Arguments(0, 2, 1)]
    [Arguments(1, 0, 2)]
    [Arguments(1, 2, 0)]
    [Arguments(2, 0, 1)]
    [Arguments(2, 1, 0)]
    public async Task OverlappingScopes_RestoreTheFirstContextLastAsync(int first, int second, int third)
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();
        DpiAwarenessContext[] contexts = [DpiAwarenessContext.PerMonitorAwareV2, DpiAwarenessContext.SystemAware, DpiAwarenessContext.Unaware];
        int[] order = [first, second, third];
        var isOpen = new bool[contexts.Length];
        var scopes = new IDisposable[contexts.Length];
        for (var index = 0; index < scopes.Length; index++)
        {
            scopes[index] = NativeDpiMethods.ScopedThreadDpiAwarenessContext(contexts[index]);
            isOpen[index] = true;
        }

        foreach (var index in order)
        {
            scopes[index].Dispose();
            isOpen[index] = false;
            var newestOpen = Array.LastIndexOf(isOpen, true);

            await Assert.That(exports.CurrentContext).IsEqualTo(newestOpen < 0 ? PerMonitorHandle : new((int)contexts[newestOpen]));
        }
    }

    /// <summary>Verifies a scope that ended on another thread does not keep an older scope from restoring its context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScopeEndedOnAnotherThread_DoesNotHoldOlderScopesAsync()
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();
        var older = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.PerMonitorAwareV2);
        var abandoned = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.SystemAware);
        var thread = new Thread(abandoned.Dispose);
        thread.Start();
        thread.Join();
        var newer = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.Unaware);

        newer.Dispose();

        await Assert.That(exports.CurrentContext).IsEqualTo(new((int)DpiAwarenessContext.SystemAware));

        older.Dispose();

        await Assert.That(exports.CurrentContext).IsEqualTo(PerMonitorHandle);
    }

    /// <summary>Verifies a scope that ends on another thread while it is the newest one lets an older scope restore its context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewestScopeEndedOnAnotherThread_LetsTheOlderScopeRestoreAsync()
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();
        var older = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.PerMonitorAwareV2);
        var abandoned = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.SystemAware);
        var thread = new Thread(abandoned.Dispose);
        thread.Start();
        thread.Join();

        older.Dispose();

        await Assert.That(exports.CurrentContext).IsEqualTo(PerMonitorHandle);
    }

    /// <summary>Verifies the thread keeps the per-monitor context until the last of two waiting windows has its first message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TwoWaitingHandlers_KeepTheContextUntilBothHaveMessagesAsync()
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();
        using var firstHandler = new DpiHandler();
        using var secondHandler = new DpiHandler();

        _ = firstHandler.HandleWindowMessages(WindowMessageInfo.Create(One, (int)WindowsMessages.WM_SETICON, 0L, 0L));

        await Assert.That(exports.CurrentContext).IsEqualTo(new((int)DpiAwarenessContext.PerMonitorAwareV2));

        _ = secondHandler.HandleWindowMessages(WindowMessageInfo.Create(Two, (int)WindowsMessages.WM_SETICON, 0L, 0L));

        await Assert.That(exports.CurrentContext).IsEqualTo(PerMonitorHandle);
    }

    /// <summary>Verifies a rejected context change leaves nothing to restore.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScopedContext_RejectedByWindows_ReturnsEmptyScopeAsync()
    {
        var exports = new ContextExports { CurrentContext = IntPtr.Zero };
        using var replacement = exports.Install();

        var scope = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.PerMonitorAwareV2);

        await Assert.That(scope).IsSameReferenceAs(global::ReactiveUI.Primitives.Disposables.Scope.Empty);
    }

    /// <summary>Verifies enabling DPI awareness reports the answer of Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnableDpiAware_ReportsNativeResultAsync()
    {
        var exports = new ContextExports();
        using var replacement = exports.Install();

        await Assert.That(NativeDpiMethods.EnableDpiAware()).IsTrue();

        exports.AcceptsProcessContext = false;

        await Assert.That(NativeDpiMethods.EnableDpiAware()).IsFalse();
    }

    /// <summary>Verifies the dialog behavior functions pass the dialog flags unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogDpiChangeBehavior_RoundTripsFlagsAsync()
    {
        var exports = new ContextExports();
        using var replacement = exports.Install();

        DialogDpiBehaviors[] flags = [DialogDpiBehaviors.DisableAll, DialogDpiBehaviors.DisableResize, DialogDpiBehaviors.DisableControlRelayout];
        var changed = NativeDpiMethods.SetDialogDpiChangeBehavior(new(One), DialogDpiBehaviors.DisableControlRelayout, DialogDpiBehaviors.DisableControlRelayout);
        var rejected = NativeDpiMethods.SetDialogDpiChangeBehavior(IntPtr.Zero, DialogDpiBehaviors.DisableAll, DialogDpiBehaviors.DisableAll);

        await Assert.That(changed).IsTrue();
        await Assert.That(rejected).IsFalse();
        await Assert.That(NativeDpiMethods.GetDialogDpiChangeBehavior(new(One))).IsEqualTo(DialogDpiBehaviors.DisableControlRelayout);
        await Assert.That((int)flags[Two]).IsEqualTo(ControlRelayoutFlag);
        await Assert.That(flags[Two] & (flags[Zero] | flags[One])).IsEqualTo(DialogDpiBehaviors.None);
    }

    /// <summary>Verifies the first message of any kind restores the thread context once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FirstMessage_RestoresThreadContextOnceAsync()
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();
        var setIcon = WindowMessageInfo.Create(One, (int)WindowsMessages.WM_SETICON, 0L, 0L);
        var nothing = WindowMessageInfo.Create(One, (int)WindowsMessages.WM_NULL, 0L, 0L);

        using (var windowHandler = new DpiHandler())
        {
            _ = windowHandler.HandleWindowMessages(setIcon);
            _ = windowHandler.HandleWindowMessages(setIcon);

            await Assert.That(exports.AssignedContexts.Count).IsEqualTo(Two);
            await Assert.That(exports.CurrentContext).IsEqualTo(PerMonitorHandle);
        }

        using (var menuHandler = new DpiHandler(needsListenerWorkaround: true))
        {
            _ = menuHandler.HandleContextMenuMessages(nothing);
            _ = menuHandler.HandleContextMenuMessages(nothing);

            await Assert.That(exports.AssignedContexts.Count).IsEqualTo(Four);
            await Assert.That(exports.CurrentContext).IsEqualTo(PerMonitorHandle);
        }

        await Assert.That(exports.AssignedContexts.Count).IsEqualTo(Four);
    }

    /// <summary>Verifies a handler for an existing handle leaves the thread context alone, and disposal restores a changed one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandlerWithoutMessages_ChangesThreadContextOnlyOnRequestAsync()
    {
        var exports = new ContextExports { CurrentContext = PerMonitorHandle };
        using var replacement = exports.Install();

        using (var attachedHandler = new DpiHandler(needsListenerWorkaround: true, changesThreadContext: false))
        {
            await Assert.That(attachedHandler.CurrentDpi).IsEqualTo(Zero);
        }

        await Assert.That(exports.AssignedContexts).IsEmpty();

        using (var handler = new DpiHandler())
        {
            await Assert.That(handler.CurrentDpi).IsEqualTo(Zero);
        }

        await Assert.That(exports.AssignedContexts.Count).IsEqualTo(Two);
        await Assert.That(exports.CurrentContext).IsEqualTo(PerMonitorHandle);
    }

    /// <summary>Provides User32 exports that return opaque context handles.</summary>
    private sealed class ContextExports
    {
        /// <summary>The offset between a context value and its opaque handle.</summary>
        private const int OpaqueOffset = 0x2000;

        /// <summary>Keeps the exported callbacks alive by name.</summary>
        private readonly Dictionary<string, Delegate> _exports;

        /// <summary>The dialog behavior that was set last.</summary>
        private DialogDpiBehaviors _dialogBehavior;

        /// <summary>Initializes a new instance of the <see cref="ContextExports" /> class.</summary>
        internal ContextExports()
        {
            ContextPairOperation areEqual = AreEqual;
            GetDialogBehaviorOperation getDialogBehavior = GetDialogBehavior;
            GetContextOperation getThreadContext = GetThreadContext;
            ContextOperation getWindowContext = GetWindowContext;
            ContextTestOperation isValid = IsValid;
            SetDialogBehaviorOperation setDialogBehavior = SetDialogBehavior;
            ContextTestOperation setProcessContext = SetProcessContext;
            ContextOperation setThreadContext = SetThreadContext;
            _exports = new(StringComparer.Ordinal)
            {
                ["AreDpiAwarenessContextsEqual"] = areEqual,
                ["GetDialogDpiChangeBehavior"] = getDialogBehavior,
                ["GetThreadDpiAwarenessContext"] = getThreadContext,
                ["GetWindowDpiAwarenessContext"] = getWindowContext,
                ["IsValidDpiAwarenessContext"] = isValid,
                ["SetDialogDpiChangeBehavior"] = setDialogBehavior,
                ["SetProcessDpiAwarenessContext"] = setProcessContext,
                ["SetThreadDpiAwarenessContext"] = setThreadContext,
            };
        }

        /// <summary>Returns a DPI awareness context.</summary>
        /// <returns>The context handle.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate IntPtr GetContextOperation();

        /// <summary>Returns a DPI awareness context for a handle.</summary>
        /// <param name="handle">The window or context handle.</param>
        /// <returns>The context handle.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate IntPtr ContextOperation(IntPtr handle);

        /// <summary>Tests or applies a DPI awareness context.</summary>
        /// <param name="context">The context handle.</param>
        /// <returns>The native Boolean result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ContextTestOperation(IntPtr context);

        /// <summary>Compares two DPI awareness contexts.</summary>
        /// <param name="firstContext">The first context handle.</param>
        /// <param name="secondContext">The second context handle.</param>
        /// <returns>The native Boolean result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ContextPairOperation(IntPtr firstContext, IntPtr secondContext);

        /// <summary>Returns the behavior of a dialog.</summary>
        /// <param name="dialog">The dialog handle.</param>
        /// <returns>The dialog behavior.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate DialogDpiBehaviors GetDialogBehaviorOperation(IntPtr dialog);

        /// <summary>Changes the behavior of a dialog.</summary>
        /// <param name="dialog">The dialog handle.</param>
        /// <param name="mask">The flags to change.</param>
        /// <param name="values">The values of the flags.</param>
        /// <returns>The native Boolean result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetDialogBehaviorOperation(IntPtr dialog, DialogDpiBehaviors mask, DialogDpiBehaviors values);

        /// <summary>Gets or sets the context handle of the current thread.</summary>
        internal IntPtr CurrentContext { get; set; }

        /// <summary>Gets or sets the context handle of every window.</summary>
        internal IntPtr WindowContext { get; set; }

        /// <summary>Gets or sets a value indicating whether the process context can be changed.</summary>
        internal bool AcceptsProcessContext { get; set; } = true;

        /// <summary>Gets the context handles assigned to a thread, in call order.</summary>
        internal List<IntPtr> AssignedContexts { get; } = [];

        /// <summary>Creates the opaque handle of a defined context.</summary>
        /// <param name="context">The defined context.</param>
        /// <returns>The opaque handle.</returns>
        internal static IntPtr CreateOpaqueHandle(DpiAwarenessContext context) => new(OpaqueOffset - (int)context);

        /// <summary>Installs the exports for a current Windows version.</summary>
        /// <returns>A scope that restores the previous exports and version checks.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal CompositeScope Install() =>
            new(
                NativeDpiMethods.NativeMethods.ExchangeExportProviders(GetExport, GetExport),
                NativeDpiMethods.ExchangePlatform(static () => true, static () => true, static _ => true));

        /// <summary>Gets the value that identifies a context for a real or a defined handle.</summary>
        /// <param name="context">The context handle.</param>
        /// <returns>The defined handle when one is known; otherwise the same handle.</returns>
        private static IntPtr Normalize(IntPtr context)
        {
            if (context == PerMonitorHandle)
            {
                return new((int)DpiAwarenessContext.PerMonitorAware);
            }

            var value = OpaqueOffset - context.ToInt64();
            return value is >= (int)DpiAwarenessContext.UnawareGdiScaled and < 0 ? new(value) : context;
        }

        /// <summary>Compares two contexts.</summary>
        /// <param name="firstContext">The first context handle.</param>
        /// <param name="secondContext">The second context handle.</param>
        /// <returns>The native Boolean result.</returns>
        private static int AreEqual(IntPtr firstContext, IntPtr secondContext) => Normalize(firstContext) == Normalize(secondContext) ? 1 : 0;

        /// <summary>Accepts every context that is not zero.</summary>
        /// <param name="context">The context handle.</param>
        /// <returns>The native Boolean result.</returns>
        private static int IsValid(IntPtr context) => context == IntPtr.Zero ? 0 : 1;

        /// <summary>Gets an exported callback.</summary>
        /// <param name="name">The export name.</param>
        /// <returns>The callback pointer.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private IntPtr GetExport(string name) => Marshal.GetFunctionPointerForDelegate(_exports[name]);

        /// <summary>Gets the context of the current thread.</summary>
        /// <returns>The context handle.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private IntPtr GetThreadContext() => CurrentContext;

        /// <summary>Gets the context of a window.</summary>
        /// <param name="window">The window handle.</param>
        /// <returns>The context handle.</returns>
        private IntPtr GetWindowContext(IntPtr window) => window == IntPtr.Zero ? IntPtr.Zero : WindowContext;

        /// <summary>Applies the process context when that is allowed.</summary>
        /// <param name="context">The context handle.</param>
        /// <returns>The native Boolean result.</returns>
        private int SetProcessContext(IntPtr context) => AcceptsProcessContext ? IsValid(context) : 0;

        /// <summary>Assigns the context of the current thread.</summary>
        /// <param name="context">The context handle.</param>
        /// <returns>The previous context handle.</returns>
        private IntPtr SetThreadContext(IntPtr context)
        {
            var previousContext = CurrentContext;
            CurrentContext = context;
            AssignedContexts.Add(context);
            return previousContext;
        }

        /// <summary>Gets the behavior of a dialog.</summary>
        /// <param name="dialog">The dialog handle.</param>
        /// <returns>The dialog behavior.</returns>
        private DialogDpiBehaviors GetDialogBehavior(IntPtr dialog) => dialog == IntPtr.Zero ? DialogDpiBehaviors.None : _dialogBehavior;

        /// <summary>Changes the behavior of a dialog.</summary>
        /// <param name="dialog">The dialog handle.</param>
        /// <param name="mask">The flags to change.</param>
        /// <param name="values">The values of the flags.</param>
        /// <returns>The native Boolean result.</returns>
        private int SetDialogBehavior(IntPtr dialog, DialogDpiBehaviors mask, DialogDpiBehaviors values)
        {
            if (dialog == IntPtr.Zero)
            {
                return 0;
            }

            _dialogBehavior = (_dialogBehavior & ~mask) | (values & mask);
            return 1;
        }
    }

    /// <summary>Disposes two scopes together.</summary>
    /// <param name="first">The first scope.</param>
    /// <param name="second">The second scope.</param>
    private sealed class CompositeScope(IDisposable first, IDisposable second) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            second.Dispose();
            first.Dispose();
        }
    }
}
