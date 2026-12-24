// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs;

/// <summary>This structure is returned when WFQuerySessionInformation is called with WFInfoClasses.ClientLatency.</summary>
[StructLayout(LayoutKind.Sequential)]
[System.Diagnostics.DebuggerDisplay("Last: {Last}, average: {Average}")]
public readonly struct ClientLatency : IEquatable<ClientLatency>
{
    /// <summary>The average latency.</summary>
    private readonly uint _average;

    /// <summary>The last latency.</summary>
    private readonly uint _last;

    /// <summary>The latency deviation.</summary>
    private readonly uint _deviation;

    /// <summary>Initializes a new instance of the <see cref="ClientLatency"/> struct.</summary>
    /// <param name="average">The average latency.</param>
    /// <param name="last">The last latency.</param>
    /// <param name="deviation">The latency deviation.</param>
    internal ClientLatency(uint average, uint last, uint deviation)
    {
        _average = average;
        _last = last;
        _deviation = deviation;
    }

    /// <summary>Gets the client's average latency.</summary>
    public uint Average => _average;

    /// <summary>Gets the value of <see cref="Average" />, which has the correct spelling and is the property to use.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public uint Avarage => Average;

    /// <summary>Gets the client's last latency.</summary>
    public uint Last => _last;

    /// <summary>Gets the deviation of the client's latency.</summary>
    public uint Deviation => _deviation;

    /// <summary>Gets the value of <see cref="Deviation" />, which has the correct name and is the property to use.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public uint Derivation => Deviation;

    /// <summary>Determines whether two values are equal.</summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><see langword="true"/> if the values are equal; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(ClientLatency left, ClientLatency right) => left.Equals(right);

    /// <summary>Determines whether two values are not equal.</summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><see langword="true"/> if the values are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(ClientLatency left, ClientLatency right) => !left.Equals(right);

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is ClientLatency other && Equals(other);

    /// <inheritdoc/>
    public bool Equals(ClientLatency other) =>
        _average == other._average
        && _last == other._last
        && _deviation == other._deviation;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_average, _last, _deviation);

    /// <inheritdoc/>
    public override string ToString() => $"{Average}|{Last}|{Deviation}";
}
