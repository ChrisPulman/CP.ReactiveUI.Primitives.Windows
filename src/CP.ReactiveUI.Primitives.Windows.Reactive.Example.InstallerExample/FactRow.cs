// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Stores a key/value environment fact.</summary>
[DebuggerDisplay("{Name,nq}: {Value,nq}")]
public sealed class FactRow
{
    /// <summary>Initializes a new instance of the <see cref="FactRow"/> class.</summary>
    /// <param name="name">Fact name.</param>
    /// <param name="value">Fact value.</param>
    public FactRow(string name, string value) => (Name, Value) = (name, value);

    /// <summary>Gets the fact name.</summary>
    public string Name { get; }

    /// <summary>Gets the fact value.</summary>
    public string Value { get; }
}
