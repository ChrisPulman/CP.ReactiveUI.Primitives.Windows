// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Describes the state of a simulated deployment stage.</summary>
public enum DeploymentStageState
{
    /// <summary>The stage has not started.</summary>
    Pending = 0,

    /// <summary>The stage is active.</summary>
    Running = 1,

    /// <summary>The stage completed.</summary>
    Complete = 2,

    /// <summary>The stage was cancelled.</summary>
    Cancelled = 3,
}
