// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif
/// <summary>Windows Multi-Media API.</summary>
#if NETFRAMEWORK
public static class WinMm
#else
public static partial class WinMm
#endif
{
    /// <summary>Multimedia operations used by this process.</summary>
    private static WinMmOperations _operations = new(NativeMethods.PlaySound, NativeMethods.PlaySound, Marshal.FreeHGlobal);

    /// <summary>Play a system sound.</summary>
    /// <param name="systemSound">Value from the SystemSounds enum.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void PlaySystemSound(SystemSounds systemSound) => _ = TryPlaySystemSound(systemSound);

    /// <summary>Play a resource.</summary>
    /// <param name="resource">Resource to play.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Play(string resource) => _ = TryPlay(resource, SoundSettings.Resource | SoundSettings.Async);

    /// <summary>Play a sound by its name.</summary>
    /// <param name="soundName">The file name, alias or resource name, depending on the settings, or null to stop the current sound.</param>
    /// <param name="settings">Sound settings, for example <see cref="SoundSettings.Filename"/> combined with <see cref="SoundSettings.Async"/>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Play(string soundName, SoundSettings settings) => _ = TryPlay(soundName, settings);

    /// <summary>Play a wav from memory.</summary>
    /// <param name="memoryPtr">Pointer to the wav file to play. The memory must stay valid until the sound has ended.</param>
    /// <param name="settings">Sound settings.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Play(IntPtr memoryPtr, SoundSettings settings) => _ = TryPlay(memoryPtr, settings);

    /// <summary>Play wave data in the background. The data is copied, so the array can be changed or released during playback.</summary>
    /// <param name="soundBytes">Wave data to play, or null to stop the current sound.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Play(byte[] soundBytes) => _ = TryPlay(soundBytes);

    /// <summary>Play a system sound and report whether it was started.</summary>
    /// <param name="systemSound">Value from the SystemSounds enum.</param>
    /// <returns>
    /// <see langword="true"/> when a sound was started, which is the default sound when Windows does not find the system sound;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryPlaySystemSound(SystemSounds systemSound) =>
        TryPlay(systemSound.ToString(), SoundSettings.Alias | SoundSettings.Async);

    /// <summary>Play a sound by its name and report whether it was started.</summary>
    /// <param name="soundName">The file name, alias or resource name, depending on the settings, or null to stop the current sound.</param>
    /// <param name="settings">Sound settings, for example <see cref="SoundSettings.Filename"/> combined with <see cref="SoundSettings.Async"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the call succeeded; otherwise, <see langword="false"/>. Windows plays its default sound and the call
    /// succeeds when the sound is not found, unless the settings contain <see cref="SoundSettings.NoDefault"/>.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryPlay(string soundName, SoundSettings settings) => _operations.Play(soundName, settings);

    /// <summary>Play a wav from memory and report whether it was started.</summary>
    /// <param name="memoryPtr">Pointer to the wav file to play. The memory must stay valid until the sound has ended.</param>
    /// <param name="settings">Sound settings.</param>
    /// <returns><see langword="true"/> when the call succeeded; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryPlay(IntPtr memoryPtr, SoundSettings settings) => _operations.Play(memoryPtr, settings);

    /// <summary>
    /// Play wave data in the background and report whether it was started.
    /// The data is copied, so the array can be changed or released during playback.
    /// The copy is released by <see cref="StopPlaying"/> and by the next call that plays wave data from an array.
    /// </summary>
    /// <param name="soundBytes">Wave data to play, or null to stop the current sound.</param>
    /// <returns><see langword="true"/> when the call succeeded; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryPlay(byte[] soundBytes) => _operations.Play(soundBytes);

    /// <summary>Stop playing.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void StopPlaying() => _ = _operations.Play(null);

    /// <summary>Overrides multimedia operations for deterministic tests.</summary>
    /// <param name="playName">The replacement named playback operation.</param>
    /// <param name="playPointer">The replacement pointer playback operation.</param>
    /// <param name="releaseBuffer">The replacement operation that releases copied wave data.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(
        Func<string, UIntPtr, SoundSettings, bool> playName,
        Func<IntPtr, UIntPtr, SoundSettings, bool> playPointer,
        Action<IntPtr> releaseBuffer)
    {
        Throw.IfNull(playName);
        Throw.IfNull(playPointer);
        Throw.IfNull(releaseBuffer);
        var operations = _operations;
        _operations = new(playName, playPointer, releaseBuffer);
        return Scope.Create(operations, RestoreOperations);
    }

    /// <summary>Restores multimedia operations.</summary>
    /// <param name="previous">The previous operations.</param>
    private static void RestoreOperations(WinMmOperations previous) => _operations = previous;

    /// <summary>Native WinMM entry points.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Plays a sound by name, file name, resource, or system event.</summary>
        /// <param name="soundName">The sound to play, or null to stop any currently playing waveform sound.</param>
        /// <param name="moduleHandle">Module handle for resource playback.</param>
        /// <param name="soundOptions">Flags for playing the sound.</param>
        /// <returns>True if successful; otherwise, false.</returns>
#if NETFRAMEWORK
        [DllImport("winmm.dll", EntryPoint = "PlaySoundW", CharSet = CharSet.Unicode, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool PlaySound(string soundName, UIntPtr moduleHandle, SoundSettings soundOptions);
#else
        [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PlaySound(string soundName, UIntPtr moduleHandle, SoundSettings soundOptions);
#endif

        /// <summary>Plays a sound from a memory pointer.</summary>
        /// <param name="memoryPointer">Pointer to memory where a wav file is stored.</param>
        /// <param name="moduleHandle">Module handle for resource playback.</param>
        /// <param name="soundOptions">Flags for playing the sound.</param>
        /// <returns>True if successful; otherwise, false.</returns>
#if NETFRAMEWORK
        [DllImport("winmm.dll", EntryPoint = "PlaySoundW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool PlaySound(IntPtr memoryPointer, UIntPtr moduleHandle, SoundSettings soundOptions);
#else
        [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PlaySound(IntPtr memoryPointer, UIntPtr moduleHandle, SoundSettings soundOptions);
#endif
    }

    /// <summary>Composes multimedia operations without invoking them during construction, and owns the wave data they play.</summary>
    /// <param name="playName">The named playback operation.</param>
    /// <param name="playPointer">The pointer playback operation.</param>
    /// <param name="releaseBuffer">The operation that releases copied wave data.</param>
    private sealed class WinMmOperations(
        Func<string, UIntPtr, SoundSettings, bool> playName,
        Func<IntPtr, UIntPtr, SoundSettings, bool> playPointer,
        Action<IntPtr> releaseBuffer)
    {
        /// <summary>Synchronizes the copied wave data.</summary>
        private readonly Lock _gate = new();

        /// <summary>The copied wave data that can still be playing, or zero.</summary>
        private IntPtr _soundBuffer;

        /// <summary>Plays a named sound.</summary>
        /// <param name="soundName">The sound name.</param>
        /// <param name="settings">The playback settings.</param>
        /// <returns>The configured operation result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Play(string soundName, SoundSettings settings) => playName(soundName, UIntPtr.Zero, settings);

        /// <summary>Plays sound data at a native memory address.</summary>
        /// <param name="memoryPointer">The wave-data address.</param>
        /// <param name="settings">The playback settings.</param>
        /// <returns>The configured operation result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Play(IntPtr memoryPointer, SoundSettings settings) => playPointer(memoryPointer, UIntPtr.Zero, settings);

        /// <summary>Plays a copy of wave data in the background. The copy of the previous call is released after its sound was stopped.</summary>
        /// <param name="soundBytes">The wave data, or null to only stop the current sound.</param>
        /// <returns>The configured operation result.</returns>
        public bool Play(byte[] soundBytes)
        {
            lock (_gate)
            {
                if (soundBytes is null)
                {
                    return Stop();
                }

                if (_soundBuffer != IntPtr.Zero && !Stop())
                {
                    return false;
                }

                _soundBuffer = Marshal.AllocHGlobal(soundBytes.Length);
                Marshal.Copy(soundBytes, 0, _soundBuffer, soundBytes.Length);
                if (playPointer(_soundBuffer, UIntPtr.Zero, SoundSettings.Async | SoundSettings.Memory))
                {
                    return true;
                }

                ReleaseBuffer();
                return false;
            }
        }

        /// <summary>Stops the current sound, and releases the copied wave data when that succeeded.</summary>
        /// <returns>The configured operation result.</returns>
        private bool Stop()
        {
            if (!playName(null, UIntPtr.Zero, SoundSettings.None))
            {
                return false;
            }

            ReleaseBuffer();
            return true;
        }

        /// <summary>Releases the copied wave data, which no sound uses any more.</summary>
        private void ReleaseBuffer()
        {
            if (_soundBuffer == IntPtr.Zero)
            {
                return;
            }

            releaseBuffer(_soundBuffer);
            _soundBuffer = IntPtr.Zero;
        }
    }
}
