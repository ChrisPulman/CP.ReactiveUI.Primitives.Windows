// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>The native PROPERTYKEY structure. The generated COM code needs it in this assembly.</summary>
/// <param name="FormatId">The property set.</param>
/// <param name="PropertyId">The property in the set.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct AudioPropertyKey(Guid FormatId, uint PropertyId);
