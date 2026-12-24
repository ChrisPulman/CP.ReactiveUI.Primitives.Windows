// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using NativeRestartFlags = Windows.Win32.System.Recovery.REGISTER_APPLICATION_RESTART_FLAGS;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif
/// <summary>
/// Provides methods for registering and unregistering the current application for automatic restart using Windows
/// Restart Manager, as well as utilities for detecting restart events and handling system shutdown notifications.
/// </summary>
/// <remarks>Use this class to enable your application to be automatically restarted after system updates or
/// shutdowns managed by Windows Restart Manager. It also provides helper methods for detecting restart conditions and
/// responding to session end events, allowing applications to preserve state and handle shutdowns gracefully.</remarks>
public static class ApplicationRestartManager
{
    /// <summary>The end-session stream without handlers, which all callers that supply no handler share.</summary>
    private static RestartableShare<EndSessionMessage> _endSessionObservable = CreateEndSessionMessages(null, null);

    /// <summary>Restart registration operations used by this process.</summary>
    private static ApplicationRestartOperations _restartOperations =
        new(RegisterNative, UnregisterNative);

    /// <summary>Gets the maximum length for the command line arguments, in characters.</summary>
    public static int RestartMaxCmdLine { get; } = 1024;

    /// <summary>Gets the alias for RestartMaxCmdLine for backward compatibility.</summary>
    public static int MaxCommandLineLength => RestartMaxCmdLine;

    /// <summary>Registers the current application for automatic restart.</summary>
    /// <exception cref="T:System.ArgumentException">Thrown when command line arguments exceed maximum length.</exception>
    /// <exception cref="T:System.ComponentModel.Win32Exception">Thrown when registration fails.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void RegisterForRestart() => RegisterForRestart(null, ApplicationRestartFlags.None);

    /// <summary>Registers the current application for automatic restart.</summary>
    /// <param name="commandLineArgs">Command-line arguments to pass to the application when it is restarted.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void RegisterForRestart(string commandLineArgs) => RegisterForRestart(commandLineArgs, ApplicationRestartFlags.None);

    /// <summary>
    ///     Registers the current application for automatic restart.
    ///     When the Restart Manager shuts down the application during an update, it will be automatically restarted afterwards.
    /// </summary>
    /// <param name="commandLineArgs">
    ///     Command-line arguments to pass to the application when it is restarted.
    ///     Do not include the executable name - it will be added automatically.
    ///     Maximum length is 1024 characters. Use null or empty string to clear previous registration.
    /// </param>
    /// <param name="flags">
    ///     Flags that control when the application should NOT be restarted.
    ///     Default is None, meaning the application will always be restarted.
    /// </param>
    /// <exception cref="T:System.ArgumentException">Thrown when command line arguments exceed maximum length.</exception>
    /// <exception cref="T:System.ComponentModel.Win32Exception">Thrown when registration fails.</exception>
    /// <exception cref="ArgumentException">Thrown when <c>!string.IsNullOrEmpty(commandLineArgs) &amp;&amp; commandLineArgs.Length &gt; MaxCommandLineLength</c>.</exception>
    /// <exception cref="Win32Exception">Thrown when <c>result != 0</c>.</exception>
    public static void RegisterForRestart(string commandLineArgs, ApplicationRestartFlags flags)
    {
        if (!string.IsNullOrEmpty(commandLineArgs) && commandLineArgs.Length > MaxCommandLineLength)
        {
            throw new ArgumentException($"Command line arguments cannot exceed {MaxCommandLineLength} characters", nameof(commandLineArgs));
        }

        var result = _restartOperations.Register(commandLineArgs, flags);
        if (result != 0)
        {
            throw new Win32Exception(result, "Failed to register application for restart");
        }
    }

    /// <summary>
    ///     Unregisters the current application from automatic restart.
    ///     Call this if you no longer want the application to be restarted by Restart Manager.
    /// </summary>
    /// <exception cref="T:System.ComponentModel.Win32Exception">Thrown when unregistration fails.</exception>
    /// <exception cref="Win32Exception">Thrown when <c>result != 0</c>.</exception>
    public static void UnregisterForRestart()
    {
        var result = _restartOperations.Unregister();
        if (result != 0)
        {
            throw new Win32Exception(result, "Failed to unregister application from restart");
        }
    }

    /// <summary>
    ///     Checks if the current process was started by Restart Manager.
    ///     This allows the application to detect if it was automatically restarted after an update.
    /// </summary>
    /// <returns>True if the application was restarted by Restart Manager, false otherwise.</returns>
    /// <remarks>Applications should implement their own restart detection when they use custom arguments.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool WasRestartRequested() => WasRestartRequested(Environment.GetCommandLineArgs());

    /// <summary>
    ///     Gets the command-line arguments that were passed to the current process.
    ///     Applications can use this to implement their own restart detection logic
    ///     based on the specific arguments they registered via RegisterForRestart().
    /// </summary>
    /// <returns>Array of command-line arguments, excluding the executable path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string[] GetRestartCommandLineArgs() => GetRestartCommandLineArgs(Environment.GetCommandLineArgs());

    /// <summary>
    ///     Creates an observable stream that listens for WM_QUERYENDSESSION and WM_ENDSESSION messages.
    ///     This allows applications to be notified when the system is about to shut down or restart.
    /// </summary>
    /// <returns>
    ///     An observable stream that emits an <see cref="EndSessionMessage"/> when a session end event occurs.
    ///     To refuse the end of the session, set <see cref="EndSessionMessage.Handled"/> to <see langword="true"/> and
    ///     <see cref="EndSessionMessage.Result"/> to zero for WM_QUERYENDSESSION, before your observer returns.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<EndSessionMessage> ObserveEndSessionMessages() => ObserveEndSessionMessages(null, null);

    /// <summary>Creates an observable stream that listens for WM_QUERYENDSESSION and WM_ENDSESSION messages.</summary>
    /// <param name="onQuerySession">
    ///     Handler called when the system asks whether the session may end.
    ///     Return <see langword="true"/> to let the session end, or <see langword="false"/> to refuse.
    /// </param>
    /// <returns>
    ///     An observable stream that emits an <see cref="EndSessionMessage"/> when the session ends.
    ///     Messages that the handler answered are not emitted. The handler is called while the stream has subscribers.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<EndSessionMessage> ObserveEndSessionMessages(Func<EndSessionReasons, bool> onQuerySession) => ObserveEndSessionMessages(onQuerySession, null);

    /// <summary>
    ///     Creates an observable stream that listens for WM_QUERYENDSESSION and WM_ENDSESSION messages.
    ///     This allows applications to be notified when the system is about to shut down or restart.
    /// </summary>
    /// <param name="onQuerySession">
    ///     Handler called when the system asks whether the session may end.
    ///     Return <see langword="true"/> to let the session end, or <see langword="false"/> to refuse.
    /// </param>
    /// <param name="onEndSession">
    ///     Handler called when the session ends. It is not called when the end of the session was cancelled.
    ///     The system ignores the returned value.
    /// </param>
    /// <returns>
    ///     An observable stream that emits an <see cref="EndSessionMessage"/> when a session end event occurs.
    ///     Messages that a handler answered are not emitted, and an observer can answer the other ones. The handlers are called
    ///     while the stream has subscribers, and calls with different handlers return independent streams.
    /// </returns>
    public static IObservable<EndSessionMessage> ObserveEndSessionMessages(
        Func<EndSessionReasons, bool> onQuerySession,
        Func<EndSessionReasons, bool> onEndSession) =>
        onQuerySession is null && onEndSession is null
            ? _endSessionObservable
            : CreateEndSessionMessages(onQuerySession, onEndSession);

    /// <summary>Gets restart command-line arguments from a supplied process argument array.</summary>
    /// <param name="args">The process command-line arguments, including the executable path.</param>
    /// <returns>Array of command-line arguments, excluding the executable path.</returns>
    internal static string[] GetRestartCommandLineArgs(string[] args)
    {
        Throw.IfNull(args);
        if (args.Length <= 1)
        {
            return [];
        }

        var restartArgs = new string[checked(args.Length - 1)];
        Array.Copy(args, 1, restartArgs, 0, restartArgs.Length);
        return restartArgs;
    }

    /// <summary>Creates a directly controllable end-session observer for deterministic tests.</summary>
    /// <param name="observer">The observer that receives translated session messages.</param>
    /// <param name="onQuerySession">The optional query-session handler.</param>
    /// <param name="onEndSession">The optional end-session handler.</param>
    /// <param name="connect">A value indicating whether to connect to the shared message stream.</param>
    /// <returns>The message observer and its disposable lifetime.</returns>
    internal static (IObserver<WindowMessage> Observer, IDisposable Lifetime) CreateEndSessionObserverForTesting(
        IObserver<EndSessionMessage> observer,
        Func<EndSessionReasons, bool> onQuerySession,
        Func<EndSessionReasons, bool> onEndSession,
        bool connect)
    {
        Throw.IfNull(observer);
        EndSessionMessageObserver endSessionObserver = new(observer, new EndSessionHandlers(onQuerySession, onEndSession));
        return (Observer: endSessionObserver, Lifetime: connect ? endSessionObserver.Connect() : endSessionObserver);
    }

    /// <summary>Overrides restart registration operations for deterministic tests.</summary>
    /// <param name="register">The replacement registration operation.</param>
    /// <param name="unregister">The replacement unregistration operation.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideRestartOperationsForTesting(
        Func<string, ApplicationRestartFlags, int> register,
        Func<int> unregister)
    {
        Throw.IfNull(register);
        Throw.IfNull(unregister);
        var restartOperations = _restartOperations;
        _restartOperations = new(register, unregister);
        return Scope.Create(restartOperations, static previous =>
        {
            _restartOperations = previous;
        });
    }

    /// <summary>Checks whether supplied process arguments contain a restart marker.</summary>
    /// <param name="args">The process command-line arguments.</param>
    /// <returns>True when one of the arguments requests restart handling; otherwise, false.</returns>
    internal static bool WasRestartRequested(string[] args)
    {
        Throw.IfNull(args);
        return Array.Exists(args, IsRestartArgument);
    }

    /// <summary>Replaces the end-session stream without handlers for deterministic tests.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void ResetEndSessionMessagesForTesting() => _endSessionObservable = CreateEndSessionMessages(null, null);

    /// <summary>Creates a stream of end-session messages. Its observers share one subscription to the message window.</summary>
    /// <param name="onQuerySession">The optional query-session handler.</param>
    /// <param name="onEndSession">The optional end-session handler.</param>
    /// <returns>The stream.</returns>
    private static RestartableShare<EndSessionMessage> CreateEndSessionMessages(
        Func<EndSessionReasons, bool> onQuerySession,
        Func<EndSessionReasons, bool> onEndSession) =>
        new(ReactiveSignal.CreateWithState(
            new(onQuerySession, onEndSession),
            static (EndSessionHandlers state, IObserver<EndSessionMessage> observer) =>
                new EndSessionMessageObserver(observer, state).Connect()));

    /// <summary>Checks whether an argument is a restart marker.</summary>
    /// <param name="arg">Argument to inspect.</param>
    /// <returns>True when the argument indicates a restart; otherwise, false.</returns>
    private static bool IsRestartArgument(string arg) =>
        arg.Equals("/restart", StringComparison.OrdinalIgnoreCase)
        || arg.Equals("-restart", StringComparison.OrdinalIgnoreCase)
        || arg.Equals("--restart", StringComparison.OrdinalIgnoreCase);

    /// <summary>Registers the current process with Windows Restart Manager.</summary>
    /// <param name="commandLine">The restart command line.</param>
    /// <param name="flags">The restart flags.</param>
    /// <returns>The native HRESULT.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int RegisterNative(string commandLine, ApplicationRestartFlags flags) =>
        global::Windows.Win32.PInvoke.RegisterApplicationRestart(commandLine, unchecked((NativeRestartFlags)(uint)flags));

    /// <summary>Removes the active instance of an application from the restart list.</summary>
    /// <returns>The native HRESULT.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int UnregisterNative() => global::Windows.Win32.PInvoke.UnregisterApplicationRestart();

    /// <summary>Composes restart registration operations without invoking them during construction.</summary>
    /// <param name="register">The registration operation.</param>
    /// <param name="unregister">The unregistration operation.</param>
    private sealed class ApplicationRestartOperations(Func<string, ApplicationRestartFlags, int> register, Func<int> unregister)
    {
        /// <summary>Registers the application for restart.</summary>
        /// <param name="commandLine">The restart command line.</param>
        /// <param name="flags">The restart flags.</param>
        /// <returns>The native result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Register(string commandLine, ApplicationRestartFlags flags) => register(commandLine, flags);

        /// <summary>Unregisters the application from restart.</summary>
        /// <returns>The native result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Unregister() => unregister();
    }

    /// <summary>
    /// Forwards native window session messages to the end-session observable. The answer of a handler to WM_QUERYENDSESSION is one when
    /// the session may end, and its answer to WM_ENDSESSION is always zero. Without a handler, an observer can answer through the emitted
    /// message. When one handler or observer refused, the answer to WM_QUERYENDSESSION stays zero.
    /// </summary>
    /// <param name="observer">Observer that receives end-session messages.</param>
    /// <param name="handlers">Handlers used to pre-handle end-session messages.</param>
    private sealed class EndSessionMessageObserver(IObserver<EndSessionMessage> observer, EndSessionHandlers handlers) : IObserver<WindowMessage>, IDisposable
    {
        /// <summary>Shared message subscription.</summary>
        private IDisposable _subscription;

        /// <summary>Connects to the shared message window.</summary>
        /// <returns>The connected observer.</returns>
        public EndSessionMessageObserver Connect()
        {
            _subscription = SharedMessageWindow.WindowMessageEvents.Subscribe(this);
            return this;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _subscription?.Dispose();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => observer.OnCompleted();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => observer.OnError(error);

        /// <inheritdoc />
        public void OnNext(WindowMessage value)
        {
            if (value.Msg == WindowsMessages.WM_QUERYENDSESSION)
            {
                Answer(value, handlers.OnQuerySession, 1UL);
            }
            else if (value.Msg == WindowsMessages.WM_ENDSESSION && value.WParam != 0)
            {
                Answer(value, handlers.OnEndSession, 0UL);
            }
        }

        /// <summary>Sets the answer to a message. An earlier refusal of WM_QUERYENDSESSION by another stream stays.</summary>
        /// <param name="message">The window message to answer.</param>
        /// <param name="result">The answer.</param>
        private static void SetResult(WindowMessage message, ulong result)
        {
            var isRefused = message.Msg == WindowsMessages.WM_QUERYENDSESSION && message.Handled && message.Result == 0UL;
            message.Result = isRefused ? 0UL : result;
            message.Handled = true;
        }

        /// <summary>
        /// Answers a message through its handler. Without a handler it emits the message and passes on the answer of the observer, if any.
        /// The observer is a shared stream that catches the exceptions of its own observers, so an answer before an exception also counts.
        /// </summary>
        /// <param name="message">The window message to answer.</param>
        /// <param name="handler">The optional handler to invoke.</param>
        /// <param name="acceptedResult">The answer when the handler returns <see langword="true"/>. Otherwise the answer is zero.</param>
        private void Answer(WindowMessage message, Func<EndSessionReasons, bool> handler, ulong acceptedResult)
        {
            var reason = EndSessionReasons.FromInt32(unchecked((int)message.LParam));
            if (handler is not null)
            {
                SetResult(message, handler(reason) ? acceptedResult : 0UL);
                return;
            }

            EndSessionMessage endSessionMessage = new(message.Msg, reason);
            observer.OnNext(endSessionMessage);
            if (!endSessionMessage.Handled)
            {
                return;
            }

            SetResult(message, unchecked((ulong)endSessionMessage.Result));
        }
    }

    /// <summary>Stores end-session handlers for a shared message subscription.</summary>
    /// <param name="OnQuerySession">Handler invoked for query end-session messages.</param>
    /// <param name="OnEndSession">Handler invoked for end-session messages.</param>
    private sealed record EndSessionHandlers(Func<EndSessionReasons, bool> OnQuerySession, Func<EndSessionReasons, bool> OnEndSession);
}
