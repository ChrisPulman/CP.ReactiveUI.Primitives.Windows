// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reports the outcome of a file operation.</summary>
[DebuggerDisplay("{Items.Count} items, IsSuccess = {IsSuccess}")]
public sealed class ShellFileOperationResult
{
    /// <summary>Gets the outcome of each item that Windows processed, in order. Items inside copied folders can be listed too.</summary>
    public IReadOnlyList<ShellFileItemResult> Items { get; internal init; } = [];

    /// <summary>Gets a value indicating whether the user, the application or an error stopped at least one action.</summary>
    public bool WasAborted { get; internal init; }

    /// <summary>Gets the native <c>HRESULT</c> of the whole operation. Negative values are failures.</summary>
    public int ErrorCode { get; internal init; }

    /// <summary>Gets a value indicating whether everything was done.</summary>
    public bool IsSuccess => ErrorCode >= 0 && !WasAborted && !HasUnfinishedItem;

    /// <summary>Gets a value indicating whether the action of at least one item was not done.</summary>
    private bool HasUnfinishedItem
    {
        get
        {
            foreach (var item in Items)
            {
                if (!item.IsSuccess)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
