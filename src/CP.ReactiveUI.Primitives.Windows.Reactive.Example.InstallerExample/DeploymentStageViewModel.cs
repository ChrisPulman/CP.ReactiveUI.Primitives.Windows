// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Reactive;

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Represents a simulated deployment stage.</summary>
[DebuggerDisplay("{Name,nq}: {State}")]
public sealed class DeploymentStageViewModel : ReactiveObject
{
    /// <summary>The text describing what the stage is doing.</summary>
    private string _detail;

    /// <summary>Initializes a new instance of the <see cref="DeploymentStageViewModel"/> class.</summary>
    /// <param name="name">Stage name.</param>
    /// <param name="description">Stage description.</param>
    public DeploymentStageViewModel(string name, string description)
    {
        Name = name;
        Description = description;
        _detail = description;
    }

    /// <summary>Gets the short stage name.</summary>
    public string Name { get; }

    /// <summary>Gets the original stage description.</summary>
    public string Description { get; }

    /// <summary>Gets or sets the stage state.</summary>
    public DeploymentStageState State
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the current stage detail.</summary>
    public string Detail
    {
        get => _detail;
        set => this.RaiseAndSetIfChanged(ref _detail, value);
    }
}
