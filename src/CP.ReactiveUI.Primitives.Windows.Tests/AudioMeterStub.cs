// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Media.Audio.Endpoints;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents a level meter as the native object that Windows returns for an audio device.</summary>
internal sealed unsafe class AudioMeterStub : IDisposable
{
    /// <summary>The number of slots in the method table.</summary>
    private const int Slots = 7;

    /// <summary>Initializes a new instance of the <see cref="AudioMeterStub"/> class.</summary>
    /// <param name="level">The level.</param>
    internal AudioMeterStub(float level)
    {
        ReadLevelCall getPeak = (_, result) =>
        {
            *result = level;
            return Status;
        };
        Object = new(IAudioMeterInformation.IID_Guid, Slots, (Three, getPeak));
    }

    /// <summary>Reads the level.</summary>
    /// <param name="self">The meter.</param>
    /// <param name="result">Receives the level.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadLevelCall(IntPtr self, float* result);

    /// <summary>Gets the native object.</summary>
    internal ComObjectStub Object { get; }

    /// <summary>Gets or sets the status of a reading.</summary>
    internal int Status { get; set; }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Object.Dispose();
}
