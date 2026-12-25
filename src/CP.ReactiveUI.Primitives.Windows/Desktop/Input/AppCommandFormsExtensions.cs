// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif

/// <summary>Observes the application commands of Windows Forms controls.</summary>
public static class AppCommandFormsExtensions
{
    /// <summary>The number of bits in a word.</summary>
    private const int WordBits = 16;

    /// <summary>The bits of the high word that hold the source.</summary>
    private const int SourceMask = 0xF000;

    /// <summary>The source value of a mouse button, FAPPCOMMAND_MOUSE.</summary>
    private const int MouseSource = 0x8000;

    /// <summary>The bits of the high word that hold the command.</summary>
    private const int CommandMask = 0x0FFF;

    /// <summary>Provides extension members for <see cref="Control" />.</summary>
    /// <param name="control">The control to observe.</param>
    extension(Control control)
    {
        /// <summary>Observes commands such as media keys and the back button of a mouse.</summary>
        /// <returns>A shared stream on the UI thread, which completes when the control is disposed. It has no initial value.</returns>
        /// <exception cref="ArgumentNullException">The control is <see langword="null"/>.</exception>
        /// <exception cref="ObjectDisposedException">The control is disposed.</exception>
        /// <remarks>
        /// Subscribe on the UI thread. Observe the form, because Windows passes a command that a control does not handle to its parent. Windows
        /// still does its own action, so a volume key changes the volume.
        /// </remarks>
        public IObservable<AppCommandInput> ObserveAppCommands()
        {
            Throw.IfNull(control, nameof(control));
            return new RestartableShare<AppCommandInput>(control.ObserveWindowMessages().SelectAppCommands());
        }
    }

    /// <summary>Provides extension members for window messages.</summary>
    /// <param name="messages">The messages.</param>
    extension(IObservable<WindowMessageInfo> messages)
    {
        /// <summary>Selects the application commands from the messages of a window.</summary>
        /// <returns>The application commands.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IObservable<AppCommandInput> SelectAppCommands() =>
            messages.Where(static message => message.Message == WindowsMessages.WM_APPCOMMAND).Select(static message => Decode(message.LongParam));
    }

    /// <summary>Reads the command and its source from the message parameter.</summary>
    /// <param name="parameter">The long parameter of WM_APPCOMMAND.</param>
    /// <returns>The command.</returns>
    private static AppCommandInput Decode(long parameter)
    {
        var value = unchecked((ushort)(parameter >> WordBits));
        var source = (value & SourceMask) switch
        {
            0 => AppCommandSource.Keyboard,
            MouseSource => AppCommandSource.Mouse,
            _ => AppCommandSource.Unknown,
        };
        return new((AppCommand)(value & CommandMask), source);
    }
}
