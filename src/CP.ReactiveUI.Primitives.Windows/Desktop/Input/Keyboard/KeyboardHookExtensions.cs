// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif
/// <summary>Extensions to assist with the Keyboard Hooks.</summary>
public static class KeyboardHookExtensions
{
    /// <summary>Provides query-style extensions over keyboard hook event streams.</summary>
    /// <param name="keyboardEvents">The keyboard hook event stream.</param>
    extension(IObservable<KeyboardHookEventArgs> keyboardEvents)
    {
        /// <summary>Filter the KeyboardHookEventArgs with a IKeyboardHookEventHandler.</summary>
        /// <param name="keyboardHookEventHandler">IKeyboardHookEventHandler.</param>
        /// <returns>IObservable with the KeyboardHookEventArgs which was handled.</returns>
        /// <exception cref="ArgumentNullException">The stream or <paramref name="keyboardHookEventHandler"/> is <see langword="null"/>.</exception>
        public IObservable<KeyboardHookEventArgs> Where(IKeyboardHookEventHandler keyboardHookEventHandler)
        {
            Throw.IfNull(keyboardEvents, nameof(keyboardEvents));
            Throw.IfNull(keyboardHookEventHandler, nameof(keyboardHookEventHandler));
            return keyboardEvents.Where(keyboardHookEventHandler.Handle);
        }
    }
}
