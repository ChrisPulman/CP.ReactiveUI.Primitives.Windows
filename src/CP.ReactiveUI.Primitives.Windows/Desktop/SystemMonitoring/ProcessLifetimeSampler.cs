// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Compares the list of processes with the previous one.</summary>
/// <param name="read">Reads the list.</param>
internal sealed class ProcessLifetimeSampler(Func<IReadOnlyList<ProcessLifetimeSample>> read) : ISystemSampler<IReadOnlyList<ProcessLifetimeChange>>
{
    /// <summary>The previous list by process identifier, or <see langword="null"/> before the first one.</summary>
    private Dictionary<int, ProcessLifetimeSample>? _previous;

    /// <inheritdoc />
    public IReadOnlyList<ProcessLifetimeChange> Capture()
    {
        var previous = _previous ?? [];
        var kind = _previous is null ? ProcessLifetimeKind.Running : ProcessLifetimeKind.Started;
        Dictionary<int, ProcessLifetimeSample> current = [];
        List<ProcessLifetimeChange> started = [];
        foreach (var sample in read())
        {
            if (previous.TryGetValue(sample.ProcessId, out var known) && known.IsSameProcess(sample))
            {
                _ = previous.Remove(sample.ProcessId);
                current[sample.ProcessId] = sample with { StartTimeUtc = sample.StartTimeUtc ?? known.StartTimeUtc };
            }
            else
            {
                current[sample.ProcessId] = sample;
                started.Add(sample.ToChange(kind));
            }
        }

        // The processes that are left in the previous list ended.
        List<ProcessLifetimeChange> changes = [];
        foreach (var sample in previous.Values)
        {
            changes.Add(sample.ToChange(ProcessLifetimeKind.Exited));
        }

        changes.AddRange(started);
        _previous = current;
        return changes;
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
