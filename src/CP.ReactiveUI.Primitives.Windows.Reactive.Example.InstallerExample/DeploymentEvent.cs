// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Represents a typed item on the deployment event stream.</summary>
[DebuggerDisplay("{Stage,nq}: {Message,nq} ({Progress}%)")]
public sealed class DeploymentEvent
{
    /// <summary>Initializes a new instance of the <see cref="DeploymentEvent"/> class.</summary>
    /// <param name="timestamp">When the event occurred.</param>
    /// <param name="stage">Stage name.</param>
    /// <param name="message">Event message.</param>
    /// <param name="progress">Completion percentage.</param>
    public DeploymentEvent(DateTimeOffset timestamp, string stage, string message, double progress) =>
        (Timestamp, Stage, Message, Progress) = (timestamp, stage, message, progress);

    /// <summary>Gets the timestamp.</summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>Gets the stage.</summary>
    public string Stage { get; }

    /// <summary>Gets the event message.</summary>
    public string Message { get; }

    /// <summary>Gets the completion percentage.</summary>
    public double Progress { get; }
}
