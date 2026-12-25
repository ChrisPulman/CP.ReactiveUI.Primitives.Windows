// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Media.Audio;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents the sound of one application as the native object that the session manager returns.</summary>
internal sealed unsafe class AudioSessionStub : IDisposable
{
    /// <summary>The number of slots in the method table of the session.</summary>
    private const int SessionSlots = 17;

    /// <summary>The position of the method that reads the identifier.</summary>
    private const int IdSlot = 13;

    /// <summary>The position of the method that reads the process.</summary>
    private const int ProcessSlot = 14;

    /// <summary>The position of the method that recognizes the system sounds.</summary>
    private const int SystemSoundsSlot = 15;

    /// <summary>The number of slots in the method table of the volume.</summary>
    private const int VolumeSlots = 7;

    /// <summary>The successful status for a session of several processes.</summary>
    private const int NoSingleProcess = 0x0889000D;

    /// <summary>The volume of the session.</summary>
    private readonly ComObjectStub _volume;

    /// <summary>Initializes a new instance of the <see cref="AudioSessionStub"/> class.</summary>
    /// <param name="id">The session identifier.</param>
    internal AudioSessionStub(string id)
    {
        Id = id;
        ReadNumberCall getState = GetState;
        ReadTextCall getName = GetName;
        ReadTextCall getId = GetId;
        ReadNumberCall getProcess = GetProcess;
        StateCall isSystemSounds = _ => IsSystemSounds ? 0 : 1;
        Object = new(
            IAudioSessionControl2.IID_Guid,
            SessionSlots,
            (Three, getState),
            (Four, getName),
            (IdSlot, getId),
            (ProcessSlot, getProcess),
            (SystemSoundsSlot, isSystemSounds));
        SetLevelCall setLevel = SetLevel;
        ReadLevelCall getLevel = GetLevel;
        SetMuteCall setMute = SetMute;
        ReadNumberCall getMute = GetMute;
        _volume = new(ISimpleAudioVolume.IID_Guid, VolumeSlots, (Three, setLevel), (Four, getLevel), (Five, setMute), (Six, getMute));
        Object.Expose(ISimpleAudioVolume.IID_Guid, _volume);
    }

    /// <summary>Reads a number.</summary>
    /// <param name="self">The object.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadNumberCall(IntPtr self, int* result);

    /// <summary>Reads a text.</summary>
    /// <param name="self">The object.</param>
    /// <param name="result">Receives the text, which the caller frees.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadTextCall(IntPtr self, IntPtr* result);

    /// <summary>Answers with a status only.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int StateCall(IntPtr self);

    /// <summary>Sets the level.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="level">The level.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetLevelCall(IntPtr self, float level, IntPtr context);

    /// <summary>Reads the level.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="result">Receives the level.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadLevelCall(IntPtr self, float* result);

    /// <summary>Sets the mute state.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="isMuted">The mute state.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetMuteCall(IntPtr self, int isMuted, IntPtr context);

    /// <summary>Gets the native object.</summary>
    internal ComObjectStub Object { get; }

    /// <summary>Gets the session identifier.</summary>
    internal string Id { get; }

    /// <summary>Gets or sets the process.</summary>
    internal int ProcessId { get; set; }

    /// <summary>Gets or sets the display name.</summary>
    internal string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the session plays the system sounds.</summary>
    internal bool IsSystemSounds { get; set; }

    /// <summary>Gets or sets the level.</summary>
    internal float Level { get; set; }

    /// <summary>Gets or sets a value indicating whether the session is muted.</summary>
    internal bool IsMuted { get; set; }

    /// <summary>Gets the failures by the name of the method.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <summary>Gets a value indicating whether every reference that the code under test got is released.</summary>
    internal bool IsReleased => Object.References == 1 && _volume.References == 1;

    /// <inheritdoc />
    public void Dispose()
    {
        Object.Dispose();
        _volume.Dispose();
    }

    /// <summary>Reads the state, which is always active.</summary>
    /// <param name="self">The session.</param>
    /// <param name="result">Receives the state.</param>
    /// <returns>The native status.</returns>
    private int GetState(IntPtr self, int* result)
    {
        *result = 1;
        return GetStatus(nameof(IAudioSessionControl2.GetState));
    }

    /// <summary>Reads the display name.</summary>
    /// <param name="self">The session.</param>
    /// <param name="result">Receives the text.</param>
    /// <returns>The native status.</returns>
    private int GetName(IntPtr self, IntPtr* result)
    {
        var status = GetStatus(nameof(IAudioSessionControl2.GetDisplayName));
        *result = status == 0 ? Marshal.StringToCoTaskMemUni(Name) : IntPtr.Zero;
        return status;
    }

    /// <summary>Reads the identifier.</summary>
    /// <param name="self">The session.</param>
    /// <param name="result">Receives the text.</param>
    /// <returns>The native status.</returns>
    private int GetId(IntPtr self, IntPtr* result)
    {
        var status = GetStatus(nameof(IAudioSessionControl2.GetSessionInstanceIdentifier));
        *result = status == 0 ? Marshal.StringToCoTaskMemUni(Id) : IntPtr.Zero;
        return status;
    }

    /// <summary>Reads the process.</summary>
    /// <param name="self">The session.</param>
    /// <param name="result">Receives the process.</param>
    /// <returns>The native status, which is a success for a session of several processes.</returns>
    private int GetProcess(IntPtr self, int* result)
    {
        *result = ProcessId;
        var status = GetStatus(nameof(IAudioSessionControl2.GetProcessId));
        return status == 0 ? NoSingleProcess : status;
    }

    /// <summary>Sets the level.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="level">The level.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    private int SetLevel(IntPtr self, float level, IntPtr context)
    {
        Level = level;
        return GetStatus(nameof(ISimpleAudioVolume.SetMasterVolume));
    }

    /// <summary>Reads the level.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="result">Receives the level.</param>
    /// <returns>The native status.</returns>
    private int GetLevel(IntPtr self, float* result)
    {
        *result = Level;
        return GetStatus(nameof(ISimpleAudioVolume.GetMasterVolume));
    }

    /// <summary>Sets the mute state.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="isMuted">The mute state.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    private int SetMute(IntPtr self, int isMuted, IntPtr context)
    {
        IsMuted = isMuted != 0;
        return 0;
    }

    /// <summary>Reads the mute state.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="result">Receives the mute state.</param>
    /// <returns>The native status.</returns>
    private int GetMute(IntPtr self, int* result)
    {
        *result = IsMuted ? 1 : 0;
        return GetStatus(nameof(ISimpleAudioVolume.GetMute));
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;
}
