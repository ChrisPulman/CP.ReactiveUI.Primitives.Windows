// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif
/// <summary>
/// Describes that a Windows session is about to end or ends, and takes the answer of the application. All observers of a stream get
/// the same object.
/// </summary>
/// <param name="msg">The Windows message, which is WM_QUERYENDSESSION or WM_ENDSESSION.</param>
/// <param name="endSessionReason">The reason why the session ends.</param>
/// <remarks>
/// To refuse the end of the session, set <see cref="Handled" /> to <see langword="true" /> and <see cref="Result" /> to zero for
/// WM_QUERYENDSESSION. Answer before your observer returns: the system does not see an answer that is set later, for example by an
/// observer behind an operator that changes the thread, such as ObserveOn. Windows does not accept a refusal from an application
/// without a visible window, and the user can end the session in spite of a refusal. Set the reason that Windows shows to the user with
/// <see cref="ShutdownBlockReason" />.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("EndSessionMessage: {Msg}, Handled = {Handled}, Result = {Result}")]
public sealed class EndSessionMessage(WindowsMessages msg, EndSessionReasons endSessionReason)
{
    /// <summary>The answer to WM_QUERYENDSESSION that lets the session end.</summary>
    private const int SessionMayEnd = 1;

    /// <summary>Gets the Windows message.</summary>
    public WindowsMessages Msg { get; } = msg;

    /// <summary>Gets the reason why the session ends.</summary>
    public EndSessionReasons EndSessionReason { get; } = endSessionReason;

    /// <summary>
    /// Gets or sets a value indicating whether the system gets <see cref="Result" /> as the answer to the message. Without it Windows uses its
    /// default answer, which lets the session end. A refused WM_QUERYENDSESSION stays handled.
    /// </summary>
    public bool Handled
    {
        get;
        set => field = value || (field && IsRefusal);
    }

    /// <summary>
    /// Gets or sets the answer, which the system gets only when <see cref="Handled" /> is <see langword="true" />. It starts with the default
    /// answer of Windows. For WM_QUERYENDSESSION that is one, which lets the session end. Zero refuses, and one refusal is final: a later
    /// value is ignored. For WM_ENDSESSION it is zero, and the system ignores the answer.
    /// </summary>
    public int Result
    {
        get;
        set => field = IsRefusal ? 0 : value;
    } = msg == WindowsMessages.WM_QUERYENDSESSION ? SessionMayEnd : 0;

    /// <summary>Gets a value indicating whether an observer refused the end of the session.</summary>
    private bool IsRefusal => Msg == WindowsMessages.WM_QUERYENDSESSION && Result == 0;
}
