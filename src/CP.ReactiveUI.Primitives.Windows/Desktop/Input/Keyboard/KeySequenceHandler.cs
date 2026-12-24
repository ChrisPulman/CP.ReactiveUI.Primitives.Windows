// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif
/// <summary>This is an IKeyboardHookEventHandler which can handle sequences of key combinations.</summary>
[System.Diagnostics.DebuggerDisplay("KeySequenceHandler: {HasKeysPressed}")]
public class KeySequenceHandler : IKeyboardHookEventHandler
{
    /// <summary>The handlers that make up the sequence.</summary>
    private IKeyboardHookEventHandler[] _keyboardHookEventHandlers;

    /// <summary>The handled state for each handler in the sequence.</summary>
    private bool[] _isHandled;

    /// <summary>The active handler offset.</summary>
    private int _offset;

    /// <summary>The time after which the active sequence expires.</summary>
    private DateTimeOffset? _expireAfter;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeySequenceHandler" /> class.</summary>
    /// <param name="keyCombinations">IEnumerable with KeyCombinationHandler.</param>
    /// <exception cref="ArgumentNullException"><paramref name="keyCombinations"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="keyCombinations"/> is empty.</exception>
    public KeySequenceHandler(IEnumerable<IKeyboardHookEventHandler> keyCombinations) => Configure(keyCombinations);

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard.KeySequenceHandler" /> class.</summary>
    /// <param name="keyCombinations">params with KeyCombinationHandler.</param>
    /// <exception cref="ArgumentNullException"><paramref name="keyCombinations"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="keyCombinations"/> is empty.</exception>
    public KeySequenceHandler(params IKeyboardHookEventHandler[] keyCombinations) => Configure(keyCombinations);

    /// <inheritdoc />
    public bool HasKeysPressed => CurrentHandler.HasKeysPressed;

    /// <summary>
    /// Gets or sets this sets the timeout time between key presses.
    /// If the user waits longer than this TimeSpan, the sequence is reset to the start.
    /// </summary>
    public TimeSpan? Timeout { get; set; } = TimeSpan.FromSeconds(1.0);

    /// <summary>Gets or sets the clock that measures the timeout.</summary>
    internal TimeProvider Clock { get; set; } = TimeProvider.System;

    /// <summary>Gets get the current handler.</summary>
    private IKeyboardHookEventHandler CurrentHandler => _keyboardHookEventHandlers[_offset];

    /// <summary>Replaces the handlers that make up the sequence and starts at the first one.</summary>
    /// <param name="keyCombinations">IEnumerable of IKeyboardHookEventHandler.</param>
    /// <exception cref="ArgumentNullException"><paramref name="keyCombinations"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="keyCombinations"/> is empty.</exception>
    public void Configure(IEnumerable<IKeyboardHookEventHandler> keyCombinations)
    {
        Throw.IfNull(keyCombinations, nameof(keyCombinations));
        var handlers = CopyHandlers(keyCombinations);
        if (handlers.Length == 0)
        {
            throw new ArgumentException("A sequence requires at least one handler.", nameof(keyCombinations));
        }

        _keyboardHookEventHandlers = handlers;
        _isHandled = new bool[_keyboardHookEventHandlers.Length];
        _offset = 0;
        _expireAfter = null;
    }

    /// <summary>Check if the combinations are pressed.</summary>
    /// <param name="keyboardHookEventArgs">KeyboardHookEventArgs.</param>
    /// <returns><see langword="true" /> when the sequence was handled.</returns>
    public bool Handle(KeyboardHookEventArgs keyboardHookEventArgs)
    {
        if (IsTimeoutExpired() && !CurrentHandler.HasKeysPressed)
        {
            Reset();
        }

        var currentHandled = CurrentHandler.Handle(keyboardHookEventArgs);
        var currentNotPressed = !CurrentHandler.HasKeysPressed;
        if (currentHandled)
        {
            _isHandled[_offset] = true;
        }
        else if (((!keyboardHookEventArgs.IsKeyDown && _offset > 0) && currentNotPressed) && !keyboardHookEventArgs.IsModifier)
        {
            Reset();
        }

        if (HasSequenceExpired(currentNotPressed))
        {
            return false;
        }

        var allHandled = Array.TrueForAll(_isHandled, static (b) => b);
        AdvanceOrReset(currentNotPressed);
        return currentHandled && allHandled;
    }

    /// <summary>Copies the supplied handlers to an array.</summary>
    /// <param name="handlers">The handlers to copy.</param>
    /// <returns>An array containing the handlers.</returns>
    private static IKeyboardHookEventHandler[] CopyHandlers(IEnumerable<IKeyboardHookEventHandler> handlers)
    {
        List<IKeyboardHookEventHandler> copy = new();
        foreach (var handler in handlers)
        {
            copy.Add(handler);
        }

        return copy.ToArray();
    }

    /// <summary>This does a reset of the offset.</summary>
    private void Reset()
    {
        _expireAfter = null;
        _offset = 0;
        for (var i = 0; i < _isHandled.Length; i = checked(i + 1))
        {
            _isHandled[i] = false;
        }
    }

    /// <summary>Helper method to advance a handler.</summary>
    /// <returns>bool with true if we advanced.</returns>
    private bool AdvanceHandler()
    {
        if (Timeout.HasValue)
        {
            _expireAfter = Clock.GetLocalNow().Add(Timeout.Value);
        }

        checked
        {
            _offset++;
            return _offset < _keyboardHookEventHandlers.Length;
        }
    }

    /// <summary>Returns whether the time for the next key has passed.</summary>
    /// <returns><see langword="true" /> when the timeout expired.</returns>
    private bool IsTimeoutExpired() => _expireAfter.HasValue && _expireAfter.Value < Clock.GetLocalNow();

    /// <summary>Returns whether the current sequence has expired.</summary>
    /// <param name="currentNotPressed">A value indicating whether the current handler has no pressed keys.</param>
    /// <returns><see langword="true" /> when the sequence expired.</returns>
    private bool HasSequenceExpired(bool currentNotPressed)
    {
        if (!IsTimeoutExpired())
        {
            return false;
        }

        if (currentNotPressed)
        {
            Reset();
        }

        return true;
    }

    /// <summary>Advances to the next handler or resets when the current sequence is complete.</summary>
    /// <param name="currentNotPressed">A value indicating whether the current handler has no pressed keys.</param>
    private void AdvanceOrReset(bool currentNotPressed)
    {
        if ((_isHandled[_offset] && currentNotPressed) && !AdvanceHandler())
        {
            Reset();
        }
    }
}
