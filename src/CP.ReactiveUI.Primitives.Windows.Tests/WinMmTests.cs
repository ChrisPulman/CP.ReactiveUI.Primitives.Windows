// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the flags and the memory lifetime of the sound playback methods.</summary>
public sealed class WinMmTests
{
    /// <summary>The name of a wave file.</summary>
    private const string FileName = "sound.wav";

    /// <summary>The wave data to play.</summary>
    private static readonly byte[] WaveData = [One, Two, Three, Four];

    /// <summary>Verifies that system sounds are played by their alias name.</summary>
    /// <param name="isPlayed">The result of the native call.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SystemSounds_ArePlayedByAliasNameAsync(bool isPlayed)
    {
        var player = new FakePlayer { CanPlayNames = isPlayed };
        using var scope = player.Connect();

        WinMm.PlaySystemSound(SystemSounds.SystemHand);
        var result = WinMm.TryPlaySystemSound(SystemSounds.SystemHand);

        await Assert.That(result).IsEqualTo(isPlayed);
        await Assert.That(player.Names.Count).IsEqualTo(Two);
        await Assert.That(player.Names[0].Name).IsEqualTo(nameof(SystemSounds.SystemHand));
        await Assert.That(player.Names[0].Settings).IsEqualTo(SoundSettings.Alias | SoundSettings.Async);
        await Assert.That(player.Names[1]).IsEqualTo(player.Names[0]);
    }

    /// <summary>Verifies that names and pointers are played with the settings of the caller.</summary>
    /// <param name="isPlayed">The result of the native calls.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task NamesAndPointers_UseTheSuppliedSettingsAsync(bool isPlayed)
    {
        var player = new FakePlayer { CanPlayNames = isPlayed, CanPlayPointers = isPlayed };
        using var scope = player.Connect();

        WinMm.Play(FileName, SoundSettings.Filename);
        var isNamePlayed = WinMm.TryPlay(FileName, SoundSettings.Filename | SoundSettings.Async);
        var isPointerPlayed = WinMm.TryPlay((nint)One, SoundSettings.Memory);

        await Assert.That(isNamePlayed).IsEqualTo(isPlayed);
        await Assert.That(isPointerPlayed).IsEqualTo(isPlayed);
        await Assert.That(player.Names[0]).IsEqualTo((FileName, SoundSettings.Filename));
        await Assert.That(player.Names[1]).IsEqualTo((FileName, SoundSettings.Filename | SoundSettings.Async));
        await Assert.That(player.Pointers[0]).IsEqualTo(((nint)One, SoundSettings.Memory));
    }

    /// <summary>Verifies that wave data is played from a copy, which lives until the sound was stopped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaveData_IsCopiedUntilTheSoundIsStoppedAsync()
    {
        var player = new FakePlayer();
        using var scope = player.Connect();
        var source = (byte[])WaveData.Clone();

        WinMm.Play(source);
        Array.Clear(source, 0, source.Length);
        var copy = new byte[WaveData.Length];
        Marshal.Copy(player.Pointers[0].Pointer, copy, 0, copy.Length);

        await Assert.That(player.Pointers[0].Settings).IsEqualTo(SoundSettings.Async | SoundSettings.Memory);
        await Assert.That(copy).IsEquivalentTo(WaveData);
        await Assert.That(player.Names).IsEmpty();
        await Assert.That(player.Released).IsEmpty();

        await Assert.That(WinMm.TryPlay(WaveData)).IsTrue();
        await Assert.That(player.Names.Count).IsEqualTo(One);
        await Assert.That(player.Names[0]).IsEqualTo((null, SoundSettings.None));
        await Assert.That(player.Released.Count).IsEqualTo(One);
        await Assert.That(player.Released[0]).IsEqualTo(player.Pointers[0].Pointer);

        WinMm.StopPlaying();
        WinMm.StopPlaying();
        await Assert.That(player.Names.Count).IsEqualTo(Three);
        await Assert.That(player.Released.Count).IsEqualTo(Two);
        await Assert.That(player.Released[1]).IsEqualTo(player.Pointers[1].Pointer);
    }

    /// <summary>Verifies that the copy is released when the sound could not be started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaveData_IsReleasedWhenPlaybackFailsAsync()
    {
        var player = new FakePlayer { CanPlayPointers = false };
        using var scope = player.Connect();

        await Assert.That(WinMm.TryPlay(WaveData)).IsFalse();
        await Assert.That(player.Released.Count).IsEqualTo(One);
        await Assert.That(player.Released[0]).IsEqualTo(player.Pointers[0].Pointer);
    }

    /// <summary>Verifies that the copy stays valid while the earlier sound could not be stopped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaveData_IsKeptWhenTheEarlierSoundCannotBeStoppedAsync()
    {
        var player = new FakePlayer();
        using var scope = player.Connect();
        await Assert.That(WinMm.TryPlay(WaveData)).IsTrue();

        player.CanPlayNames = false;
        await Assert.That(WinMm.TryPlay(WaveData)).IsFalse();
        await Assert.That(WinMm.TryPlay(null)).IsFalse();
        await Assert.That(player.Pointers.Count).IsEqualTo(One);
        await Assert.That(player.Released).IsEmpty();

        player.CanPlayNames = true;
        await Assert.That(WinMm.TryPlay(null)).IsTrue();
        await Assert.That(player.Released.Count).IsEqualTo(One);
    }

    /// <summary>Records the native playback calls.</summary>
    private sealed class FakePlayer
    {
        /// <summary>Gets or sets a value indicating whether named sounds can be played or stopped.</summary>
        public bool CanPlayNames { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether sounds in memory can be played.</summary>
        public bool CanPlayPointers { get; set; } = true;

        /// <summary>Gets the named playback calls.</summary>
        public List<(string Name, SoundSettings Settings)> Names { get; } = [];

        /// <summary>Gets the pointer playback calls.</summary>
        public List<(IntPtr Pointer, SoundSettings Settings)> Pointers { get; } = [];

        /// <summary>Gets the released buffers.</summary>
        public List<IntPtr> Released { get; } = [];

        /// <summary>Replaces the native operations with this player.</summary>
        /// <returns>A scope that restores the native operations.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable Connect() => WinMm.OverrideOperationsForTesting(
            (name, _, settings) =>
            {
                Names.Add((name, settings));
                return CanPlayNames;
            },
            (pointer, _, settings) =>
            {
                Pointers.Add((pointer, settings));
                return CanPlayPointers;
            },
            pointer =>
            {
                Released.Add(pointer);
                Marshal.FreeHGlobal(pointer);
            });
    }
}
