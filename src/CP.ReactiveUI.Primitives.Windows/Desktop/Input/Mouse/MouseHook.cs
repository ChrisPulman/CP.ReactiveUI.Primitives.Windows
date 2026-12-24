// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Mouse;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse;
#endif
/// <summary>A global mouse hook using ReactiveUI.Primitives.Reactive.</summary>
[System.Diagnostics.DebuggerDisplay("MouseHook: {_hook}")]
public sealed class MouseHook
{
    /// <summary>The number of bits below the wheel distance or X button in the native mouse data.</summary>
    private const int MouseDataShift = 16;

    /// <summary>The native number of the first extra button.</summary>
    private const int FirstExtraButton = 1;

    /// <summary>The native number of the second extra button.</summary>
    private const int SecondExtraButton = 2;

    /// <summary>Shared mouse hook singleton.</summary>
    private static readonly Lazy<MouseHook> Singleton = new(static () => new MouseHook());

    /// <summary>The shared native mouse hook.</summary>
    private readonly LowLevelHookStream<MouseHookEventArgs> _hook = new(HookTypes.WH_MOUSE_LL, CreateMouseEventArgs, static e => e.Handled);

    /// <summary>Initializes a new instance of the <see cref="MouseHook" /> class.</summary>
    private MouseHook()
    {
    }

    /// <summary>
    /// Gets the global mouse hook event stream. Subscribe on a thread that runs a message loop.
    /// The stream fails with a <see cref="Win32Exception" /> when Windows does not install the hook.
    /// </summary>
    public static IObservable<MouseHookEventArgs> MouseHookEvents => Singleton.Value._hook.Events;

    /// <summary>Creates mouse event arguments from native hook parameters.</summary>
    /// <param name="parameter">The hook message parameter.</param>
    /// <param name="data">The hook data pointer.</param>
    /// <returns>The mouse hook event arguments.</returns>
    private static MouseHookEventArgs CreateMouseEventArgs(IntPtr parameter, IntPtr data)
    {
        var hookData = Marshal.PtrToStructure<MouseLowLevelHookStruct>(data);
        var message = (WindowsMessages)parameter.ToInt32();
        var messageData = unchecked((short)(hookData.MouseData >> MouseDataShift));
        return new MouseHookEventArgs
        {
            WindowsMessage = message,
            Point = hookData.Pt,
            WheelDelta = message is WindowsMessages.WM_MOUSEWHEEL or WindowsMessages.WM_MOUSEHWHEEL ? messageData : 0,
            XButton = IsExtraButtonMessage(message) ? GetExtraButton(messageData) : MouseButtons.None,
            Flags = hookData.Flags,
            TimeStamp = hookData.TimeStamp,
        };
    }

    /// <summary>Checks whether a message reports an extra button.</summary>
    /// <param name="message">The mouse message.</param>
    /// <returns><see langword="true" /> when the message data holds an extra button.</returns>
    private static bool IsExtraButtonMessage(WindowsMessages message) => message
        is (>= WindowsMessages.WM_XBUTTONDOWN and <= WindowsMessages.WM_XBUTTONDBLCLK)
        or (>= WindowsMessages.WM_NCXBUTTONDOWN and <= WindowsMessages.WM_NCXBUTTONDBLCLK);

    /// <summary>Converts the native number of an extra button.</summary>
    /// <param name="number">The native button number.</param>
    /// <returns>The extra button.</returns>
    private static MouseButtons GetExtraButton(short number) => number switch
    {
        FirstExtraButton => MouseButtons.XButton1,
        SecondExtraButton => MouseButtons.XButton2,
        _ => MouseButtons.None,
    };
}
