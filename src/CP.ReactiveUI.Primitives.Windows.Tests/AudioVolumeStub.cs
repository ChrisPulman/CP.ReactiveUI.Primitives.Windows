// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Media.Audio.Endpoints;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents a volume as the native object that Windows returns for an audio device.</summary>
internal sealed unsafe class AudioVolumeStub : IDisposable
{
    /// <summary>The number of slots in the method table.</summary>
    private const int Slots = 21;

    /// <summary>The position of the method that ends notifications.</summary>
    private const int UnregisterSlot = 4;

    /// <summary>The position of the method that sets the level.</summary>
    private const int SetLevelSlot = 7;

    /// <summary>The position of the method that reads the level.</summary>
    private const int GetLevelSlot = 9;

    /// <summary>The position of the method that mutes the device.</summary>
    private const int SetMuteSlot = 14;

    /// <summary>The position of the method that reads the mute state.</summary>
    private const int GetMuteSlot = 15;

    /// <summary>The position of the method that increases the level.</summary>
    private const int StepUpSlot = 17;

    /// <summary>The position of the method that decreases the level.</summary>
    private const int StepDownSlot = 18;

    /// <summary>The status for a callback that is not registered.</summary>
    private const int NotFound = unchecked((int)0x80070490);

    /// <summary>The registered callback, or zero.</summary>
    private IntPtr _callback;

    /// <summary>Initializes a new instance of the <see cref="AudioVolumeStub"/> class.</summary>
    internal AudioVolumeStub()
    {
        CallbackCall register = Register;
        CallbackCall unregister = Unregister;
        SetLevelCall setLevel = SetLevel;
        GetLevelCall getLevel = GetLevel;
        SetMuteCall setMute = SetMute;
        GetMuteCall getMute = GetMute;
        StepCall stepUp = StepUp;
        StepCall stepDown = StepDown;
        Object = new(
            IAudioEndpointVolume.IID_Guid,
            Slots,
            (Three, register),
            (UnregisterSlot, unregister),
            (SetLevelSlot, setLevel),
            (GetLevelSlot, getLevel),
            (SetMuteSlot, setMute),
            (GetMuteSlot, getMute),
            (StepUpSlot, stepUp),
            (StepDownSlot, stepDown));
    }

    /// <summary>Starts or ends notifications.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="callback">The callback.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CallbackCall(IntPtr self, IntPtr callback);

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
    private delegate int GetLevelCall(IntPtr self, float* result);

    /// <summary>Sets the mute state.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="isMuted">The mute state.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetMuteCall(IntPtr self, int isMuted, IntPtr context);

    /// <summary>Reads the mute state.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="result">Receives the mute state.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetMuteCall(IntPtr self, int* result);

    /// <summary>Changes the level by one step.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int StepCall(IntPtr self, IntPtr context);

    /// <summary>Gets the native object.</summary>
    internal ComObjectStub Object { get; }

    /// <summary>Gets or sets the level.</summary>
    internal float Level { get; set; }

    /// <summary>Gets or sets a value indicating whether the device is muted.</summary>
    internal bool IsMuted { get; set; }

    /// <summary>Gets the received steps.</summary>
    internal List<int> Steps { get; } = [];

    /// <summary>Gets the failures by the name of the method.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <summary>Gets a value indicating whether a callback is registered.</summary>
    internal bool HasCallback => Volatile.Read(ref _callback) != IntPtr.Zero;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Object.Dispose();

    /// <summary>Changes the level and calls the registered callback as Windows does.</summary>
    /// <param name="level">The new level.</param>
    internal void ChangeLevel(float level)
    {
        Level = level;
        ((IAudioEndpointVolumeCallback*)Volatile.Read(ref _callback))->OnNotify(null);
    }

    /// <summary>Registers a callback.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="callback">The callback.</param>
    /// <returns>The native status.</returns>
    private int Register(IntPtr self, IntPtr callback)
    {
        var status = GetStatus(nameof(IAudioEndpointVolume.RegisterControlChangeNotify));
        if (status == 0)
        {
            _ = Marshal.AddRef(callback);
            Volatile.Write(ref _callback, callback);
        }

        return status;
    }

    /// <summary>Removes a callback.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="callback">The callback.</param>
    /// <returns>The native status, which is a failure for a callback that is not registered.</returns>
    private int Unregister(IntPtr self, IntPtr callback)
    {
        if (Interlocked.CompareExchange(ref _callback, IntPtr.Zero, callback) != callback)
        {
            return NotFound;
        }

        _ = Marshal.Release(callback);
        return 0;
    }

    /// <summary>Sets the level.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="level">The level.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    private int SetLevel(IntPtr self, float level, IntPtr context)
    {
        Level = level;
        return GetStatus(nameof(IAudioEndpointVolume.SetMasterVolumeLevelScalar));
    }

    /// <summary>Reads the level.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="result">Receives the level.</param>
    /// <returns>The native status.</returns>
    private int GetLevel(IntPtr self, float* result)
    {
        *result = Level;
        return GetStatus(nameof(IAudioEndpointVolume.GetMasterVolumeLevelScalar));
    }

    /// <summary>Sets the mute state.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="isMuted">The mute state.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status, which is one when nothing changed.</returns>
    private int SetMute(IntPtr self, int isMuted, IntPtr context)
    {
        var isUnchanged = IsMuted == (isMuted != 0);
        IsMuted = isMuted != 0;
        return isUnchanged ? 1 : 0;
    }

    /// <summary>Reads the mute state.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="result">Receives the mute state.</param>
    /// <returns>The native status.</returns>
    private int GetMute(IntPtr self, int* result)
    {
        *result = IsMuted ? 1 : 0;
        return GetStatus(nameof(IAudioEndpointVolume.GetMute));
    }

    /// <summary>Records a step up.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    private int StepUp(IntPtr self, IntPtr context)
    {
        Steps.Add(1);
        return 0;
    }

    /// <summary>Records a step down.</summary>
    /// <param name="self">The volume.</param>
    /// <param name="context">The unused event context.</param>
    /// <returns>The native status.</returns>
    private int StepDown(IntPtr self, IntPtr context)
    {
        Steps.Add(-1);
        return 0;
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;
}
