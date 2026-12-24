// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Describes one logged entry.</summary>
/// <param name="Category">The log category.</param>
/// <param name="Level">The log level.</param>
/// <param name="EventId">The event identifier.</param>
/// <param name="Message">The formatted message.</param>
/// <param name="Exception">The logged exception, or null.</param>
internal sealed record LoggedEntry(string Category, LogLevel Level, int EventId, string Message, Exception Exception);
