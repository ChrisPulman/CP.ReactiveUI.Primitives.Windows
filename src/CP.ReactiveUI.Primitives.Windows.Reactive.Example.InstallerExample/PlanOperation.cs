// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Describes a proposed, never-applied deployment operation.</summary>
[DebuggerDisplay("{Category,nq}: {Description,nq} ({Disposition,nq})")]
public sealed class PlanOperation
{
    /// <summary>Initializes a new instance of the <see cref="PlanOperation"/> class.</summary>
    /// <param name="category">Operation category.</param>
    /// <param name="description">Proposed operation.</param>
    /// <param name="disposition">Safety disposition.</param>
    public PlanOperation(string category, string description, string disposition) =>
        (Category, Description, Disposition) = (category, description, disposition);

    /// <summary>Gets the operation category.</summary>
    public string Category { get; }

    /// <summary>Gets the proposed operation.</summary>
    public string Description { get; }

    /// <summary>Gets its safety disposition.</summary>
    public string Disposition { get; }
}
