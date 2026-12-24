// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface;

/// <summary>Represents a message-sending operation with a time limit.</summary>
/// <param name="windowHandle">The window handle.</param>
/// <param name="message">The window message.</param>
/// <param name="wordParameter">The message word parameter.</param>
/// <param name="longParameter">The message long parameter.</param>
/// <param name="result">The answer of the window, or zero when it does not answer.</param>
/// <returns>True when the window answered.</returns>
internal delegate bool TrySendMessageOperation(
    IntPtr windowHandle,
    WindowsMessages message,
    IntPtr wordParameter,
    IntPtr longParameter,
    out IntPtr result);
