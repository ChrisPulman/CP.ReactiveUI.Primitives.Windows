// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Names one feature and the call that proves it works in a Native AOT process.</summary>
/// <param name="Name">The feature name.</param>
/// <param name="Run">Uses the feature, describes the result, and throws when the feature does not work.</param>
internal sealed record AotCheck(string Name, Func<string> Run);
