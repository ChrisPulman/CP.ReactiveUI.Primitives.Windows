// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media.Enums;
#endif
/// <summary>See <a href="http://msdn.microsoft.com/en-us/library/aa909766.aspx">PlaySound</a>.</summary>
[Flags]
public enum SoundSettings
{
    /// <summary>Default: Synchronous playback of a sound event. PlaySound returns after the sound event completes.</summary>
    None = 0,
    /// <summary>The sound is played asynchronously and PlaySound returns immediately after beginning the sound.</summary>
    Async = 1 << 0,
    /// <summary>No default sound event is used.</summary>
    NoDefault = 1 << 1,
    /// <summary>The pszSound parameter points to a sound loaded in memory.</summary>
    Memory = 1 << 2,
    /// <summary>The sound plays repeatedly until PlaySound is called again with the pszSound parameter set to NULL.</summary>
    Loop = 1 << 3,
    /// <summary>The specified sound event will yield to another sound event that is already playing.</summary>
    NoStop = 1 << 4,
    /// <summary>Not supported.</summary>
    NoWait = 1 << 13,
    /// <summary>Not supported.</summary>
    Purge = 1 << 6,
    /// <summary>The pszSound parameter is a system-event alias in the registry or the WIN.INI file.</summary>
    Alias = 1 << 16,
    /// <summary>The pszSound parameter is a file name.</summary>
    Filename = 1 << 17,
    /// <summary>The resource type selector bit used by SND_RESOURCE.</summary>
    ResourceType = 1 << 18,
    /// <summary>If this flag is set, the function triggers a SoundSentry event when the sound is played.</summary>
    Sentry = 1 << 19,
    /// <summary>The predefined identifier selector bit used by SND_ALIAS_ID.</summary>
    AliasIdentifier = 1 << 20,
    /// <summary>If this flag is set, the sound is assigned to the audio session for system notification sounds.</summary>
    System = 1 << 21,
    /// <summary>The pszSound parameter is a predefined id.</summary>
    AliasId = Alias | AliasIdentifier,
    /// <summary>The pszSound parameter is a resource identifier.</summary>
    Resource = Memory | ResourceType,
}
