// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif

/// <summary>The application commands of keyboards, mice and remote controls.</summary>
public enum AppCommand
{
    /// <summary>No command.</summary>
    None = 0,

    /// <summary>Go back.</summary>
    BrowserBackward = 1,

    /// <summary>Go forward.</summary>
    BrowserForward = 2,

    /// <summary>Refresh the page.</summary>
    BrowserRefresh = 3,

    /// <summary>Stop loading.</summary>
    BrowserStop = 4,

    /// <summary>Open the search.</summary>
    BrowserSearch = 5,

    /// <summary>Open the favorites.</summary>
    BrowserFavorites = 6,

    /// <summary>Go to the home page.</summary>
    BrowserHome = 7,

    /// <summary>Mute the sound.</summary>
    VolumeMute = 8,

    /// <summary>Lower the volume.</summary>
    VolumeDown = 9,

    /// <summary>Raise the volume.</summary>
    VolumeUp = 10,

    /// <summary>Go to the next track.</summary>
    MediaNextTrack = 11,

    /// <summary>Go to the previous track.</summary>
    MediaPreviousTrack = 12,

    /// <summary>Stop the playback.</summary>
    MediaStop = 13,

    /// <summary>Play or pause.</summary>
    MediaPlayPause = 14,

    /// <summary>Open the mail program.</summary>
    LaunchMail = 15,

    /// <summary>Open the media selection.</summary>
    LaunchMediaSelect = 16,

    /// <summary>Start the first application.</summary>
    LaunchApp1 = 17,

    /// <summary>Start the second application.</summary>
    LaunchApp2 = 18,

    /// <summary>Decrease the bass.</summary>
    BassDown = 19,

    /// <summary>Turn the bass boost on or off.</summary>
    BassBoost = 20,

    /// <summary>Increase the bass.</summary>
    BassUp = 21,

    /// <summary>Decrease the treble.</summary>
    TrebleDown = 22,

    /// <summary>Increase the treble.</summary>
    TrebleUp = 23,

    /// <summary>Mute the microphone.</summary>
    MicrophoneVolumeMute = 24,

    /// <summary>Lower the microphone volume.</summary>
    MicrophoneVolumeDown = 25,

    /// <summary>Raise the microphone volume.</summary>
    MicrophoneVolumeUp = 26,

    /// <summary>Open the help.</summary>
    Help = 27,

    /// <summary>Open the search dialog.</summary>
    Find = 28,

    /// <summary>Create a document.</summary>
    New = 29,

    /// <summary>Open a document.</summary>
    Open = 30,

    /// <summary>Close the document.</summary>
    Close = 31,

    /// <summary>Save the document.</summary>
    Save = 32,

    /// <summary>Print the document.</summary>
    Print = 33,

    /// <summary>Undo the last action.</summary>
    Undo = 34,

    /// <summary>Redo the last action.</summary>
    Redo = 35,

    /// <summary>Copy the selection.</summary>
    Copy = 36,

    /// <summary>Cut the selection.</summary>
    Cut = 37,

    /// <summary>Insert the content of the clipboard.</summary>
    Paste = 38,

    /// <summary>Reply to a mail.</summary>
    ReplyToMail = 39,

    /// <summary>Forward a mail.</summary>
    ForwardMail = 40,

    /// <summary>Send a mail.</summary>
    SendMail = 41,

    /// <summary>Check the spelling.</summary>
    SpellCheck = 42,

    /// <summary>Switch between dictation and commands.</summary>
    DictateOrCommandControlToggle = 43,

    /// <summary>Turn the microphone on or off.</summary>
    MicrophoneOnOffToggle = 44,

    /// <summary>Show the correction list of the speech input.</summary>
    CorrectionList = 45,

    /// <summary>Start the playback.</summary>
    MediaPlay = 46,

    /// <summary>Pause the playback.</summary>
    MediaPause = 47,

    /// <summary>Start a recording.</summary>
    MediaRecord = 48,

    /// <summary>Go forward quickly.</summary>
    MediaFastForward = 49,

    /// <summary>Go backward quickly.</summary>
    MediaRewind = 50,

    /// <summary>Go to the next channel.</summary>
    MediaChannelUp = 51,

    /// <summary>Go to the previous channel.</summary>
    MediaChannelDown = 52,
}
