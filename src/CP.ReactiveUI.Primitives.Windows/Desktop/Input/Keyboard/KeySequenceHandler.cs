// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif
/// <summary>
/// This is an IKeyboardHookEventHandler which can handle sequences of key combinations.
/// A step ends when its keys are released. Modifier keys can stay down for the next step.
/// </summary>
[System.Diagnostics.DebuggerDisplay("KeySequenceHandler: {HasKeysPressed}")]
public class KeySequenceHandler : IKeyboardHookEventHandler
{
    /// <summary>The modifier keys that are down, with the flags of the event that reported them.</summary>
    private readonly Dictionary<VirtualKeyCode, ExtendedKeyFlags> _heldModifiers = [];

    /// <summary>The other keys that are down.</summary>
    private readonly HashSet<VirtualKeyCode> _heldKeys = [];

    /// <summary>The handlers that make up the sequence.</summary>
    private IKeyboardHookEventHandler[] _keyboardHookEventHandlers;

    /// <summary>The handled state for each handler in the sequence.</summary>
    private bool[] _isHandled;

    /// <summary>The active handler offset.</summary>
    private int _offset;

    /// <summary>The time after which the active sequence expires.</summary>
    private DateTimeOffset? _expireAfter;

    /// <summary>A value indicating whether the pause before the current step has not started, because modifier keys of the previous step are still down.</summary>
    private bool _isPausePending;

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
    /// Gets or sets the longest pause between two steps. The sequence starts again when the user waits longer.
    /// The time starts again when the user releases modifier keys that were held after a step.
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
        _isPausePending = false;
        _heldModifiers.Clear();
        _heldKeys.Clear();
    }

    /// <summary>Check if the combinations are pressed.</summary>
    /// <param name="keyboardHookEventArgs">KeyboardHookEventArgs.</param>
    /// <returns><see langword="true" /> when the sequence was handled.</returns>
    public bool Handle(KeyboardHookEventArgs keyboardHookEventArgs)
    {
        BeginKey(keyboardHookEventArgs);
        var currentHandled = CurrentHandler.Handle(keyboardHookEventArgs);
        if (currentHandled)
        {
            _isHandled[_offset] = true;
        }

        var isComplete = currentHandled && !IsTimeoutExpired() && Array.TrueForAll(_isHandled, static (b) => b);
        if (!CurrentHandler.HasKeysPressed || (_heldKeys.Count == 0 && !keyboardHookEventArgs.IsKeyDown))
        {
            EndStep(keyboardHookEventArgs);
        }

        return isComplete;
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

    /// <summary>Updates the held keys and the timeout for a keyboard event, before the current handler gets it.</summary>
    /// <param name="keyboardHookEventArgs">The keyboard event.</param>
    private void BeginKey(KeyboardHookEventArgs keyboardHookEventArgs)
    {
        var wasReleased = _heldKeys.Count == 0 || !CurrentHandler.HasKeysPressed;
        TrackKey(keyboardHookEventArgs);
        if (_isPausePending && _heldModifiers.Count == 0)
        {
            _isPausePending = false;
            StartTimeout();
        }

        if (wasReleased && IsTimeoutExpired())
        {
            Reset();
        }
    }

    /// <summary>Remembers which keys are down.</summary>
    /// <param name="keyboardHookEventArgs">The keyboard event.</param>
    private void TrackKey(KeyboardHookEventArgs keyboardHookEventArgs)
    {
        var key = keyboardHookEventArgs.Key;
        if (keyboardHookEventArgs.IsModifier)
        {
            if (keyboardHookEventArgs.IsKeyDown)
            {
                _heldModifiers[key] = keyboardHookEventArgs.Flags;
            }
            else
            {
                _ = _heldModifiers.Remove(key);
            }

            return;
        }

        if (keyboardHookEventArgs.IsKeyDown)
        {
            _isPausePending = false;
            _ = _heldKeys.Add(key);
        }
        else
        {
            _ = _heldKeys.Remove(key);
        }
    }

    /// <summary>Goes on to the next step, or starts again after the last step or when the current step failed.</summary>
    /// <param name="keyboardHookEventArgs">The keyboard event that released the keys of the step.</param>
    private void EndStep(KeyboardHookEventArgs keyboardHookEventArgs)
    {
        if (IsTimeoutExpired() || IsWrongKey(keyboardHookEventArgs))
        {
            Reset();
            return;
        }

        if (!_isHandled[_offset])
        {
            return;
        }

        var next = checked(_offset + 1);
        if (next == _keyboardHookEventHandlers.Length)
        {
            Reset();
            return;
        }

        StartTimeout();
        MoveTo(next);
        _isPausePending = _heldModifiers.Count > 0;
    }

    /// <summary>Starts again at the first step.</summary>
    private void Reset()
    {
        _expireAfter = null;
        _isPausePending = false;
        Array.Clear(_isHandled, 0, _isHandled.Length);
        MoveTo(0);
    }

    /// <summary>Makes another handler the current one, and gives it the modifier keys that are still down.</summary>
    /// <param name="offset">The offset of the handler.</param>
    private void MoveTo(int offset)
    {
        foreach (var modifier in _heldModifiers)
        {
            var keyUp = KeyboardHookEventArgs.KeyUp(modifier.Key);
            keyUp.Flags = modifier.Value;
            _ = CurrentHandler.Handle(keyUp);
        }

        _offset = offset;
        foreach (var modifier in _heldModifiers)
        {
            var keyDown = KeyboardHookEventArgs.KeyDown(modifier.Key);
            keyDown.Flags = modifier.Value;
            _ = CurrentHandler.Handle(keyDown);
        }
    }

    /// <summary>Starts the time that the user has for the next step.</summary>
    private void StartTimeout() => _expireAfter = Timeout.HasValue ? Clock.GetLocalNow().Add(Timeout.Value) : null;

    /// <summary>Returns whether the time for the next key has passed.</summary>
    /// <returns><see langword="true" /> when the timeout expired.</returns>
    private bool IsTimeoutExpired() => !_isPausePending && _expireAfter.HasValue && _expireAfter.Value < Clock.GetLocalNow();

    /// <summary>Checks whether a released key belongs to no step. A modifier key can be pressed on its own between two steps.</summary>
    /// <param name="keyboardHookEventArgs">The keyboard event.</param>
    /// <returns><see langword="true" /> when the sequence has to start again.</returns>
    private bool IsWrongKey(KeyboardHookEventArgs keyboardHookEventArgs) =>
        !keyboardHookEventArgs.IsKeyDown
        && !keyboardHookEventArgs.IsModifier
        && _offset > 0
        && !_isHandled[_offset]
        && CurrentHandler is not KeySequenceHandler { _offset: > 0 };
}
