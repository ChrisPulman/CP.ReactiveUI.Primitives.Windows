// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns a PDH query over English counter paths, including wildcard instances.</summary>
[System.Diagnostics.DebuggerDisplay("PerformanceCounterQuery: {_gate}")]
public sealed class PerformanceCounterQuery : ISystemSampler<IReadOnlyList<PerformanceCounterSample>>
{
    /// <summary>The PDH buffer-size status.</summary>
    private const uint MoreData = 0x800007D2;

    /// <summary>The uncapped double format.</summary>
    private const uint Format = 0x00000200 | 0x00008000;

    /// <summary>The formatted native value size.</summary>
    private const int ValueSize = 16;

    /// <summary>The union and item status offset.</summary>
    private const int ValueOffset = 8;

    /// <summary>The array item double offset.</summary>
    private const int ItemValueOffset = 16;

    /// <summary>The maximum array-buffer attempts.</summary>
    private const int MaximumAttempts = 3;

    /// <summary>The PDH calls.</summary>
    private readonly IPerformanceCounterApi _api;

    /// <summary>Serializes captures and disposal.</summary>
    private readonly Lock _gate = new();

    /// <summary>The snapshotted requested paths.</summary>
    private readonly string[] _paths;

    /// <summary>Native counters owned by the query.</summary>
    private readonly IntPtr[] _counters;

    /// <summary>Native counter registration statuses.</summary>
    private readonly uint[] _statuses;

    /// <summary>The lazily acquired query resource.</summary>
    private QueryHandle _query;

    /// <summary>Whether the query has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="PerformanceCounterQuery"/> class. Native resources are acquired on the first capture.</summary>
    /// <param name="englishCounterPaths">Nonempty English PDH counter paths.</param>
    /// <exception cref="ArgumentException">The list is null or empty, or a path is null, empty or white space.</exception>
    public PerformanceCounterQuery(IEnumerable<string> englishCounterPaths)
        : this(englishCounterPaths, new PerformanceCounterApi())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PerformanceCounterQuery"/> class.</summary>
    /// <param name="englishCounterPaths">Nonempty English PDH counter paths.</param>
    /// <param name="api">The PDH calls.</param>
    internal PerformanceCounterQuery(IEnumerable<string> englishCounterPaths, IPerformanceCounterApi api)
    {
        _api = api;
        _paths = ValidatePaths(englishCounterPaths);
        _counters = new IntPtr[_paths.Length];
        _statuses = new uint[_paths.Length];
    }

    /// <summary>Collects current values; rate counters may need two captures.</summary>
    /// <returns>Values and native statuses for requested counters and their instances.</returns>
    public IReadOnlyList<PerformanceCounterSample> Capture()
    {
        lock (_gate)
        {
            Throw.IfDisposed(_disposed, this);
            var results = new List<PerformanceCounterSample>();
            if (_query is null)
            {
                var openStatus = _api.OpenQuery(out var handle);
                if (openStatus != 0)
                {
                    foreach (var path in _paths)
                    {
                        results.Add(Unavailable(path, openStatus));
                    }

                    return results.AsReadOnly();
                }

                _query = new(_api, handle);
                for (var index = 0; index < _paths.Length; index++)
                {
                    _statuses[index] = _api.AddCounter(_query, _paths[index], out _counters[index]);
                }
            }

            var collectStatus = _api.Collect(_query);
            for (var index = 0; index < _paths.Length; index++)
            {
                var status = _statuses[index];
                if (status == 0 && collectStatus != 0)
                {
                    status = collectStatus;
                }

                if (status != 0)
                {
                    results.Add(Unavailable(_paths[index], status));
                    continue;
                }

                ReadCounter(_paths[index], _counters[index], results);
            }

            return results.AsReadOnly();
        }
    }

    /// <summary>Releases the query and all counters.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _query?.Dispose();
        }
    }

    /// <summary>Snapshots and validates the counter paths.</summary>
    /// <param name="paths">The requested paths.</param>
    /// <returns>The validated copy.</returns>
    /// <exception cref="ArgumentException">Thrown when <c>result.Length == 0</c>.</exception>
    internal static string[] ValidatePaths(IEnumerable<string> paths)
    {
        Throw.IfNull(paths);
        var result = new List<string>(paths).ToArray();
        if (result.Length == 0)
        {
            throw new ArgumentException("At least one counter path is required.", nameof(paths));
        }

        foreach (var path in result)
        {
            Throw.IfNullOrWhiteSpace(path, nameof(paths));
        }

        return result;
    }

    /// <summary>Filters invalid native data and nonfinite values.</summary>
    /// <param name="status">The native counter status.</param>
    /// <param name="value">The formatted value.</param>
    /// <returns>The valid value or null.</returns>
    internal static double? ValidValue(uint status, double value) => status <= 1 && !double.IsNaN(value) && !double.IsInfinity(value) ? value : null;

    /// <summary>Creates a missing value with its native status.</summary>
    /// <param name="path">The requested path.</param>
    /// <param name="status">The native status.</param>
    /// <returns>The unavailable sample.</returns>
    private static PerformanceCounterSample Unavailable(string path, uint status) => new() { CounterPath = path, Status = status };

    /// <summary>Extracts the explicit instance from a counter path, whose object and counter names can also contain parentheses.</summary>
    /// <param name="path">The requested path.</param>
    /// <returns>The instance name, or an empty string for a counter without instances.</returns>
    private static string InstanceFromPath(string path)
    {
        var end = path.LastIndexOf(@")\", StringComparison.Ordinal);
        var depth = 0;
        for (var index = end; index >= 0; index--)
        {
            depth += path[index] switch
            {
                ')' => 1,
                '(' => -1,
                _ => 0,
            };
            if (depth == 0)
            {
                return path.Substring(index + 1, end - index - 1);
            }
        }

        return string.Empty;
    }

    /// <summary>Reads a single counter or wildcard array.</summary>
    /// <param name="path">The requested path.</param>
    /// <param name="counter">The query-owned counter.</param>
    /// <param name="results">The destination samples.</param>
    private void ReadCounter(string path, IntPtr counter, List<PerformanceCounterSample> results)
    {
        if (path.IndexOf('*') < 0)
        {
            ReadSingleCounter(path, counter, results);
            return;
        }

        // Repeat the size probe because instances can appear between the probe and read.
        for (var attempt = 0; attempt < MaximumAttempts; attempt++)
        {
            uint size = 0;
            var status = _api.ReadArray(counter, Format, ref size, out _, IntPtr.Zero);
            if (status != MoreData || size == 0)
            {
                results.Add(Unavailable(path, status));
                return;
            }

            var buffer = Marshal.AllocHGlobal(checked((int)size));
            try
            {
                status = _api.ReadArray(counter, Format, ref size, out var count, buffer);
                if (status == MoreData)
                {
                    continue;
                }

                if (status != 0)
                {
                    results.Add(Unavailable(path, status));
                    return;
                }

                // Windows default packing aligns PDH_FMT_COUNTERVALUE's union to eight bytes
                // on x86 and x64. The leading name pointer therefore occupies eight bytes.
                const int itemSize = 24;
                for (var index = 0; index < count; index++)
                {
                    var item = IntPtr.Add(buffer, checked(index * itemSize));
                    var counterStatus = unchecked((uint)Marshal.ReadInt32(item, ValueOffset));
                    results.Add(new PerformanceCounterSample
                    {
                        CounterPath = path,
                        InstanceName = Marshal.PtrToStringUni(Marshal.ReadIntPtr(item)) ?? string.Empty,
                        Status = counterStatus,
                        Value = ValidValue(counterStatus, BitConverter.Int64BitsToDouble(Marshal.ReadInt64(item, ItemValueOffset))),
                    });
                }

                return;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        results.Add(Unavailable(path, MoreData));
    }

    /// <summary>Reads the formatted value of one explicit instance.</summary>
    /// <param name="path">The requested path.</param>
    /// <param name="counter">The query-owned counter.</param>
    /// <param name="results">The destination samples.</param>
    private void ReadSingleCounter(string path, IntPtr counter, List<PerformanceCounterSample> results)
    {
        var buffer = Marshal.AllocHGlobal(ValueSize);
        try
        {
            Marshal.WriteInt64(buffer, 0);
            Marshal.WriteInt64(buffer, ValueOffset, 0);
            var status = _api.ReadValue(counter, Format, buffer);
            var counterStatus = unchecked((uint)Marshal.ReadInt32(buffer));
            results.Add(new PerformanceCounterSample
            {
                CounterPath = path,
                InstanceName = InstanceFromPath(path),
                Status = counterStatus != 0 ? counterStatus : status,
                Value = status == 0 ? ValidValue(counterStatus, BitConverter.Int64BitsToDouble(Marshal.ReadInt64(buffer, ValueOffset))) : null,
            });
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Closes a native query exactly once.</summary>
    private sealed class QueryHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>The PDH calls.</summary>
        private readonly IPerformanceCounterApi _api;

        /// <summary>Initializes a new instance of the <see cref="QueryHandle"/> class.</summary>
        /// <param name="api">The PDH calls.</param>
        /// <param name="value">The owned query.</param>
        internal QueryHandle(IPerformanceCounterApi api, IntPtr value)
            : base(true)
        {
            _api = api;
            SetHandle(value);
        }

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => _api.CloseQuery(handle) == 0;
    }
}
