// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs;
#endif

/// <summary>An application command that a window received.</summary>
/// <param name="Command">The command.</param>
/// <param name="Source">What caused the command.</param>
[System.Diagnostics.DebuggerDisplay("{Command} ({Source})")]
public readonly record struct AppCommandInput(AppCommand Command, AppCommandSource Source);
