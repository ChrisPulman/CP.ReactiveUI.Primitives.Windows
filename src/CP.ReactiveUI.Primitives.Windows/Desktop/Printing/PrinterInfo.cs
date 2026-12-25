// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>An installed printer.</summary>
/// <param name="Name">The printer name. A network printer starts with its server name.</param>
/// <param name="IsDefault">Whether it is the default printer of the user.</param>
/// <param name="IsNetwork">Whether it is a connection to a network printer.</param>
[DebuggerDisplay("{Name}, default: {IsDefault}")]
public sealed record PrinterInfo(string Name, bool IsDefault, bool IsNetwork);
