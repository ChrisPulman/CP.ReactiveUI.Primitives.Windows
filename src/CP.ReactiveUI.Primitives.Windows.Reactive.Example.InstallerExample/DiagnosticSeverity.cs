// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Classifies a diagnostic entry.</summary>
public enum DiagnosticSeverity
{
    /// <summary>Informational event.</summary>
    Information = 0,

    /// <summary>Successful result.</summary>
    Success = 1,

    /// <summary>Recoverable warning.</summary>
    Warning = 2,

    /// <summary>Surfaced command failure.</summary>
    Error = 3,
}
