// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Read-only native top-level window snapshot.</summary>
[System.Diagnostics.DebuggerDisplay("{HandleText,nq}: {Caption,nq}")]
public sealed class WindowSnapshot
{
    /// <summary>Initializes a new instance of the <see cref="WindowSnapshot"/> class.</summary>
    /// <param name="handle">Native window handle.</param>
    /// <param name="caption">Window caption.</param>
    /// <param name="className">Native class name.</param>
    /// <param name="processId">Owning process identifier.</param>
    /// <param name="bounds">Formatted native bounds.</param>
    public WindowSnapshot(IntPtr handle, string caption, string className, int processId, string bounds)
    {
        Handle = handle;
        Caption = caption;
        ClassName = className;
        ProcessId = processId;
        Bounds = bounds;
    }

    /// <summary>Gets the hexadecimal handle label.</summary>
    public string HandleText => $"0x{Handle.ToInt64():X}";

    /// <summary>Gets the caption.</summary>
    public string Caption { get; }

    /// <summary>Gets the native class name.</summary>
    public string ClassName { get; }

    /// <summary>Gets the owning process identifier.</summary>
    public int ProcessId { get; }

    /// <summary>Gets formatted bounds.</summary>
    public string Bounds { get; }

    /// <summary>Gets the native window handle.</summary>
    internal IntPtr Handle { get; }
}
