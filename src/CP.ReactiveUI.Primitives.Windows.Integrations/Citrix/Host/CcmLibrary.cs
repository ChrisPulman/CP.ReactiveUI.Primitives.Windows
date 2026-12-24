// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;

/// <summary>Owns a loaded and initialized Citrix CCM SDK module and calls its exports.</summary>
[System.Diagnostics.DebuggerDisplay("Module closed: {IsClosed}")]
internal sealed unsafe class CcmLibrary : IDisposable
{
    /// <summary>Loads dependencies from the target DLL directory and the default safe locations.</summary>
    private const uint LoadLibrarySearchFlags = 0x00000100U | 0x00001000U;

    /// <summary>The loaded CCM module.</summary>
    private readonly SafeCitrixModuleHandle _module;

    /// <summary>The CCMUninitialize export.</summary>
    private readonly delegate* unmanaged[Stdcall]<int> _uninitialize;

    /// <summary>The CCMGetSessionInfo export, which returns an allocated session structure.</summary>
    private readonly delegate* unmanaged[Stdcall]<int, IntPtr*, int> _getSessionInfo;

    /// <summary>The CCMDisconnectSession export.</summary>
    private readonly delegate* unmanaged[Stdcall]<int, int> _disconnectSession;

    /// <summary>The CCMLogoffSession export.</summary>
    private readonly delegate* unmanaged[Stdcall]<int, int> _logoffSession;

    /// <summary>The CCMFreeICASession export, which releases a number of session structures.</summary>
    private readonly delegate* unmanaged[Stdcall]<uint, IntPtr, void> _freeIcaSession;

    /// <summary>Initializes a new instance of the <see cref="CcmLibrary"/> class.</summary>
    /// <param name="module">The loaded CCM module.</param>
    /// <param name="connectionName">The application connection name supplied to CCMInitialize.</param>
    /// <param name="getExport">Gets the address of a module export, or zero when it is missing.</param>
    /// <exception cref="InvalidOperationException">CCM initialization failed.</exception>
    private CcmLibrary(SafeCitrixModuleHandle module, string connectionName, Func<SafeCitrixModuleHandle, string, IntPtr> getExport)
    {
        _module = module;
        var initialize = (delegate* unmanaged[Stdcall]<IntPtr, int>)Resolve("CCMInitialize", getExport);
        _uninitialize = (delegate* unmanaged[Stdcall]<int>)Resolve("CCMUninitialize", getExport);
        _getSessionInfo = (delegate* unmanaged[Stdcall]<int, IntPtr*, int>)Resolve("CCMGetSessionInfo", getExport);
        _disconnectSession = (delegate* unmanaged[Stdcall]<int, int>)Resolve("CCMDisconnectSession", getExport);
        _logoffSession = (delegate* unmanaged[Stdcall]<int, int>)Resolve("CCMLogoffSession", getExport);
        _freeIcaSession = (delegate* unmanaged[Stdcall]<uint, IntPtr, void>)Resolve("CCMFreeICASession", getExport);

        var result = Initialize(initialize, connectionName);
        if (result != CcmHostResultCodes.Success)
        {
            throw new InvalidOperationException($"CCMInitialize failed with result code {result}.");
        }
    }

    /// <summary>Gets a value indicating whether the module was released.</summary>
    internal bool IsClosed => _module.IsClosed;

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            _ = _uninitialize();
        }
        finally
        {
            _module.Dispose();
        }
    }

    /// <summary>Loads and initializes a CCM SDK module.</summary>
    /// <param name="sdkPath">The path to CCMSDK.dll or CCMSDK64.dll.</param>
    /// <param name="connectionName">The application connection name supplied to CCMInitialize.</param>
    /// <returns>The initialized library.</returns>
    /// <exception cref="FileNotFoundException">The SDK module is missing.</exception>
    /// <exception cref="NativeWin32Exception">Windows could not load the SDK module.</exception>
    internal static CcmLibrary Load(string sdkPath, string connectionName)
    {
        Throw.IfNull(sdkPath);
        Throw.IfNull(connectionName);
        var fullPath = Path.GetFullPath(sdkPath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("The Citrix CCM SDK module was not found.", fullPath);
        }

        var module = NativeMethods.LoadLibraryEx(fullPath, IntPtr.Zero, LoadLibrarySearchFlags);
        if (module.IsInvalid)
        {
            var error = Marshal.GetLastWin32Error();
            module.Dispose();
            throw new NativeWin32Exception(error, "The Citrix CCM SDK module could not be loaded.");
        }

        return Open(module, connectionName, NativeMethods.GetProcAddress);
    }

    /// <summary>Initializes a loaded CCM SDK module and takes ownership of it.</summary>
    /// <param name="module">The loaded module, which is released when it cannot be used.</param>
    /// <param name="connectionName">The application connection name supplied to CCMInitialize.</param>
    /// <param name="getExport">Gets the address of a module export, or zero when it is missing.</param>
    /// <returns>The initialized library.</returns>
    internal static CcmLibrary Open(
        SafeCitrixModuleHandle module,
        string connectionName,
        Func<SafeCitrixModuleHandle, string, IntPtr> getExport)
    {
        try
        {
            return new(module, connectionName, getExport);
        }
        catch
        {
            module.Dispose();
            throw;
        }
    }

    /// <summary>Reads an optional CCM string, which is in UTF-8.</summary>
    /// <param name="value">The native string pointer.</param>
    /// <returns>The managed string, which is empty when the pointer is zero.</returns>
    internal static string ReadString(IntPtr value)
    {
        if (value == IntPtr.Zero)
        {
            return string.Empty;
        }

        var text = (byte*)value;
        var length = 0;
        while (text[length] != 0)
        {
            length++;
        }

        return Encoding.UTF8.GetString(text, length);
    }

    /// <summary>Calls CCMGetSessionInfo.</summary>
    /// <param name="sessionId">The CCM session identifier.</param>
    /// <param name="session">Receives the allocated session structure, which <see cref="FreeSession" /> releases.</param>
    /// <returns>The CCM result code.</returns>
    internal int GetSessionInfo(int sessionId, out IntPtr session)
    {
        var address = IntPtr.Zero;
        var result = _getSessionInfo(sessionId, &address);
        GC.KeepAlive(_module);
        session = address;
        return result;
    }

    /// <summary>Calls CCMFreeICASession for one session structure.</summary>
    /// <param name="session">The session structure.</param>
    internal void FreeSession(IntPtr session)
    {
        _freeIcaSession(1U, session);
        GC.KeepAlive(_module);
    }

    /// <summary>Calls CCMDisconnectSession.</summary>
    /// <param name="sessionId">The CCM session identifier.</param>
    /// <returns>The CCM result code.</returns>
    internal int DisconnectSession(int sessionId)
    {
        var result = _disconnectSession(sessionId);
        GC.KeepAlive(_module);
        return result;
    }

    /// <summary>Calls CCMLogoffSession.</summary>
    /// <param name="sessionId">The CCM session identifier.</param>
    /// <returns>The CCM result code.</returns>
    internal int LogoffSession(int sessionId)
    {
        var result = _logoffSession(sessionId);
        GC.KeepAlive(_module);
        return result;
    }

    /// <summary>Calls CCMInitialize with a connection name in UTF-8.</summary>
    /// <param name="initialize">The CCMInitialize export.</param>
    /// <param name="connectionName">The application connection name.</param>
    /// <returns>The CCM result code.</returns>
    private static int Initialize(delegate* unmanaged[Stdcall]<IntPtr, int> initialize, string connectionName)
    {
        var bytes = Encoding.UTF8.GetBytes($"{connectionName}\0");
        fixed (byte* name = &bytes[0])
        {
            return initialize((IntPtr)name);
        }
    }

    /// <summary>Resolves a required CCM export.</summary>
    /// <param name="name">The export name.</param>
    /// <param name="getExport">Gets the address of a module export, or zero when it is missing.</param>
    /// <returns>The export address.</returns>
    /// <exception cref="EntryPointNotFoundException">The loaded module does not expose the requested procedure.</exception>
    private IntPtr Resolve(string name, Func<SafeCitrixModuleHandle, string, IntPtr> getExport)
    {
        var address = getExport(_module, name);
        return address == IntPtr.Zero
            ? throw new EntryPointNotFoundException($"The Citrix CCM SDK export '{name}' was not found.")
            : address;
    }
}
