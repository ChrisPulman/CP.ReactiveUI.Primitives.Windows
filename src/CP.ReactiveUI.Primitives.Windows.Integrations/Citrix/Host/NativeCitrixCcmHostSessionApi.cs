// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;

/// <summary>Production Citrix CCM host-session adapter loaded from the installed Workspace SDK.</summary>
[System.Diagnostics.DebuggerDisplay("Module closed: {_library.IsClosed}")]
public sealed class NativeCitrixCcmHostSessionApi : ICitrixCcmHostSessionApi, IDisposable
{
    /// <summary>The Citrix installation registry key.</summary>
    private const string CitrixInstallKey = @"Software\Citrix\Install\ICA Client";

    /// <summary>Serializes native operations and disposal.</summary>
    private readonly Lock _gate = new();

    /// <summary>The initialized CCM library.</summary>
    private readonly CcmLibrary _library;

    /// <summary>Initializes a new instance of the <see cref="NativeCitrixCcmHostSessionApi"/> class from the registered Citrix Workspace installation.</summary>
    /// <exception cref="FileNotFoundException">The SDK module could not be found in the registered installation.</exception>
    /// <exception cref="NativeWin32Exception">Windows could not load the SDK module.</exception>
    /// <exception cref="InvalidOperationException">CCM initialization failed.</exception>
    public NativeCitrixCcmHostSessionApi() => _library = CcmLibrary.Load(ResolveDefaultSdkPath(), AppDomain.CurrentDomain.FriendlyName);

    /// <summary>Initializes a new instance of the <see cref="NativeCitrixCcmHostSessionApi"/> class from a specific SDK module.</summary>
    /// <param name="sdkPath">The absolute path to CCMSDK.dll or CCMSDK64.dll.</param>
    /// <param name="connectionName">The application connection name supplied to CCMInitialize.</param>
    /// <exception cref="FileNotFoundException">The SDK module is missing.</exception>
    /// <exception cref="NativeWin32Exception">Windows could not load the SDK module.</exception>
    /// <exception cref="InvalidOperationException">CCM initialization failed.</exception>
    public NativeCitrixCcmHostSessionApi(string sdkPath, string connectionName) => _library = CcmLibrary.Load(sdkPath, connectionName);

    /// <summary>Initializes a new instance of the <see cref="NativeCitrixCcmHostSessionApi"/> class from an initialized library.</summary>
    /// <param name="library">The library, which this instance releases.</param>
    internal NativeCitrixCcmHostSessionApi(CcmLibrary library) => _library = library;

    /// <summary>Resolves the installed architecture-matched Citrix CCM SDK path.</summary>
    /// <returns>The absolute SDK module path.</returns>
    /// <exception cref="FileNotFoundException">The SDK module could not be found in the registered installation.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ResolveDefaultSdkPath() => FindSdkPath(GetSdkModuleName(Environment.Is64BitProcess), RegistryKey.OpenBaseKey);

    /// <inheritdoc />
    public CcmHostSessionInformationResult GetSessionInfo(int sessionId)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            var result = _library.GetSessionInfo(sessionId, out var session);
            if (session == IntPtr.Zero)
            {
                return new(sessionId, result, default, HasSessionInformation: false);
            }

            try
            {
                return result == CcmHostResultCodes.Success
                    ? new(sessionId, result, Marshal.PtrToStructure<CcmIcaSession>(session).ToManaged(), HasSessionInformation: true)
                    : new(sessionId, result, default, HasSessionInformation: false);
            }
            finally
            {
                _library.FreeSession(session);
            }
        }
    }

    /// <inheritdoc />
    public CcmHostOperationResult DisconnectSession(int sessionId)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            return new(sessionId, _library.DisconnectSession(sessionId));
        }
    }

    /// <inheritdoc />
    public CcmHostOperationResult LogoffSession(int sessionId)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            return new(sessionId, _library.LogoffSession(sessionId));
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            if (!_library.IsClosed)
            {
                _library.Dispose();
            }
        }
    }

    /// <summary>Gets the name of the CCM SDK module for a process architecture.</summary>
    /// <param name="is64BitProcess">Whether the process has 64 bits.</param>
    /// <returns>The module name.</returns>
    internal static string GetSdkModuleName(bool is64BitProcess) => is64BitProcess ? "CCMSDK64.dll" : "CCMSDK.dll";

    /// <summary>Finds the CCM SDK module in the installation folders of the user and the computer.</summary>
    /// <param name="moduleName">The SDK module name.</param>
    /// <param name="openBaseKey">Opens the root key of a registry hive in a view.</param>
    /// <returns>The absolute SDK module path.</returns>
    /// <exception cref="FileNotFoundException">No installation folder contains the module.</exception>
    /// <remarks>A 32-bit operating system answers the 64-bit view with its only view.</remarks>
    internal static string FindSdkPath(string moduleName, Func<RegistryHive, RegistryView, RegistryKey> openBaseKey)
    {
        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                using var baseKey = openBaseKey(hive, view);
                using var installKey = baseKey.OpenSubKey(CitrixInstallKey, writable: false);
                if (installKey?.GetValue("InstallFolder") is not string installFolder || string.IsNullOrWhiteSpace(installFolder))
                {
                    continue;
                }

                var candidate = Path.GetFullPath(Path.Combine(installFolder, moduleName));
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        throw new FileNotFoundException($"The installed Citrix Workspace {moduleName} module could not be located.");
    }

    /// <summary>Throws when the adapter has been disposed.</summary>
    /// <exception cref="ObjectDisposedException">The adapter is closed.</exception>
    private void ThrowIfDisposed()
    {
#if NET8_0_OR_GREATER
        ObjectDisposedException.ThrowIf(_library.IsClosed, this);
#else
        if (_library.IsClosed)
        {
            throw new ObjectDisposedException(nameof(NativeCitrixCcmHostSessionApi));
        }
#endif
    }

    /// <summary>The native CCM_ICASession structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct CcmIcaSession
    {
        /// <summary>The native session identifier.</summary>
        private readonly int _sessionId;

        /// <summary>The native connection identifier.</summary>
        private readonly int _connectionId;

        /// <summary>The native friendly-name pointer.</summary>
        private readonly IntPtr _friendlyName;

        /// <summary>The native non-seamless title pointer.</summary>
        private readonly IntPtr _nonSeamlessAppTitle;

        /// <summary>The native full-screen flag.</summary>
        private readonly uint _isFullScreen;

        /// <summary>The native SSL flag.</summary>
        private readonly uint _ssl;

        /// <summary>The native encryption-level pointer.</summary>
        private readonly IntPtr _encryptionLevel;

        /// <summary>The native engine-version pointer.</summary>
        private readonly IntPtr _engineVersion;

        /// <summary>The native server-name pointer.</summary>
        private readonly IntPtr _serverName;

        /// <summary>The native user-name pointer.</summary>
        private readonly IntPtr _userName;

        /// <summary>The native domain-name pointer.</summary>
        private readonly IntPtr _domainName;

        /// <summary>The native received frame count.</summary>
        private readonly uint _rxFrameCount;

        /// <summary>The native transmitted frame count.</summary>
        private readonly uint _transmittedFrameCount;

        /// <summary>The native received byte count.</summary>
        private readonly uint _rxByteCount;

        /// <summary>The native transmitted byte count.</summary>
        private readonly uint _transmittedByteCount;

        /// <summary>The native received frame error count.</summary>
        private readonly uint _rxFrameErrorCount;

        /// <summary>The native transmitted frame error count.</summary>
        private readonly uint _transmittedFrameErrorCount;

        /// <summary>The native seamless-mode flag.</summary>
        private readonly uint _seamlessMode;

        /// <summary>The native zero-latency flag.</summary>
        private readonly uint _zeroLatencyMode;

        /// <summary>The native Common Gateway Protocol flag.</summary>
        private readonly uint _cgp;

        /// <summary>The native SpeedBrowse flag.</summary>
        private readonly uint _speedBrowseEnabled;

        /// <summary>The native last latency.</summary>
        private readonly uint _lastLatency;

        /// <summary>The native average latency.</summary>
        private readonly uint _averageLatency;

        /// <summary>The native round-trip deviation.</summary>
        private readonly uint _roundTripDeviation;

        /// <summary>The native horizontal resolution.</summary>
        private readonly uint _horizontalResolution;

        /// <summary>The native vertical resolution.</summary>
        private readonly uint _verticalResolution;

        /// <summary>The native color depth.</summary>
        private readonly uint _colorDepth;

        /// <summary>The native audio flag.</summary>
        private readonly uint _audioEnabled;

        /// <summary>The native PDA redirection flag.</summary>
        private readonly uint _pdaEnabled;

        /// <summary>The native TWAIN redirection flag.</summary>
        private readonly uint _twnEnabled;

        /// <summary>The native Plug and Play redirection flag.</summary>
        private readonly uint _pnpEnabled;

        /// <summary>Converts the native structure to its immutable managed representation.</summary>
        /// <returns>The managed session information.</returns>
        internal CcmHostSessionInformation ToManaged() =>
            new(
                _sessionId,
                _connectionId,
                ReadString(_friendlyName),
                ReadString(_nonSeamlessAppTitle),
                _isFullScreen != 0U,
                _ssl != 0U,
                ReadString(_encryptionLevel),
                ReadString(_engineVersion),
                ReadString(_serverName),
                ReadString(_userName),
                ReadString(_domainName),
                _rxFrameCount,
                _transmittedFrameCount,
                _rxByteCount,
                _transmittedByteCount,
                _rxFrameErrorCount,
                _transmittedFrameErrorCount,
                _seamlessMode != 0U,
                _zeroLatencyMode != 0U,
                _cgp != 0U,
                _speedBrowseEnabled != 0U,
                _lastLatency,
                _averageLatency,
                _roundTripDeviation,
                _horizontalResolution,
                _verticalResolution,
                _colorDepth,
                _audioEnabled != 0U,
                _pdaEnabled != 0U,
                _twnEnabled != 0U,
                _pnpEnabled != 0U);

        /// <summary>Reads an optional native CCM string.</summary>
        /// <param name="value">The native string pointer.</param>
        /// <returns>The managed string, which is empty when the pointer is zero.</returns>
        private static string ReadString(IntPtr value) => Marshal.PtrToStringAnsi(value) ?? string.Empty;
    }
}
