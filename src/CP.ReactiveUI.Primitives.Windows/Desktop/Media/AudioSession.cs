// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Describes the sound of one application on one audio device, as the volume mixer shows it.</summary>
/// <param name="Id">The identifier of the session, which is unique while the session exists.</param>
/// <param name="DeviceId">The audio device.</param>
/// <param name="ProcessId">The process that created the session, or zero for the system sounds.</param>
/// <param name="DisplayName">
/// The name that the application gave the session. Most applications leave it empty, so show the name of the process then. The system
/// sounds usually have a reference to a resource of Windows instead of a name, so check <paramref name="IsSystemSounds"/> first.
/// </param>
/// <param name="State">Whether the session currently plays or records.</param>
/// <param name="Level">The volume relative to the volume of the device, from 0 to 1.</param>
/// <param name="IsMuted">Whether the session is muted.</param>
/// <param name="IsSystemSounds">Whether the session plays the system sounds.</param>
[DebuggerDisplay("Process {ProcessId} ({State})")]
public sealed record AudioSession(
    string Id,
    string DeviceId,
    int ProcessId,
    string DisplayName,
    AudioSessionState State,
    float Level,
    bool IsMuted,
    bool IsSystemSounds);
