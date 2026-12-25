// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>Asks Windows for one value of an association.</summary>
/// <param name="options">The options.</param>
/// <param name="value">The value.</param>
/// <param name="name">The extension or scheme.</param>
/// <param name="text">The buffer for the text.</param>
/// <param name="length">The size of the buffer. Receives the length of the text, or the size that the buffer needs.</param>
/// <returns>The native result.</returns>
internal unsafe delegate HRESULT AssociationQuery(ASSOCF options, ASSOCSTR value, char* name, char* text, uint* length);
