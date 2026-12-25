// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>The registry values of one file type or URI scheme.</summary>
/// <param name="Name">The extension with its period, or the scheme.</param>
/// <param name="ProgramId">The programmatic identifier.</param>
/// <param name="Description">The name that Windows shows.</param>
/// <param name="Icon">The location of the icon.</param>
/// <param name="Command">The command line that opens a file or an address.</param>
internal sealed record AssociationHandler(string Name, string ProgramId, string Description, string Icon, string Command);
