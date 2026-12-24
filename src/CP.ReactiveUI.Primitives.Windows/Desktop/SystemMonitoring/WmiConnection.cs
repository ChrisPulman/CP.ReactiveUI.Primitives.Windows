// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.System.Wmi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Calls one local WMI namespace through generated COM bindings.</summary>
internal sealed unsafe class WmiConnection : IWmiConnection
{
    /// <summary>Bounds connection establishment to the two minutes documented by WMI.</summary>
    private const int UseMaximumWait = 0x80;

    /// <summary>The query language identifier.</summary>
    private const string QueryLanguage = "WQL";

    /// <summary>Submits calls without waiting and lets WMI discard rows once they are read.</summary>
    private const WBEM_GENERIC_FLAG_TYPE SemisynchronousFlags =
        WBEM_GENERIC_FLAG_TYPE.WBEM_FLAG_RETURN_IMMEDIATELY | WBEM_GENERIC_FLAG_TYPE.WBEM_FLAG_FORWARD_ONLY;

    /// <summary>The owned namespace proxy.</summary>
    private IWbemServices* _services;

    /// <summary>Initializes a new instance of the <see cref="WmiConnection"/> class.</summary>
    /// <param name="services">The namespace proxy to own.</param>
    private WmiConnection(IWbemServices* services) => _services = services;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_services is null)
        {
            return;
        }

        _ = _services->Release();
        _services = null;
    }

    /// <inheritdoc />
    public IWmiReader ExecuteQuery(string wql)
    {
        using var language = new WmiText(QueryLanguage);
        using var query = new WmiText(wql);
        IEnumWbemClassObject* rows = null;
        _ = WmiError.Check(_services->ExecQuery(language.Value, query.Value, SemisynchronousFlags, null, &rows));
        WmiProxy.Secure((IUnknown*)rows);
        return new WmiReader(rows);
    }

    /// <inheritdoc />
    public IWmiReader ExecuteNotificationQuery(string wql)
    {
        using var language = new WmiText(QueryLanguage);
        using var query = new WmiText(wql);
        IEnumWbemClassObject* events = null;
        _ = WmiError.Check(_services->ExecNotificationQuery(language.Value, query.Value, SemisynchronousFlags, null, &events));
        WmiProxy.Secure((IUnknown*)events);
        return new WmiReader(events);
    }

    /// <inheritdoc />
    public WmiRow InvokeMethod(string objectPath, string method, IReadOnlyDictionary<string, object> arguments, TimeSpan timeout)
    {
        if (arguments.Count == 0)
        {
            return Invoke(objectPath, method, null, timeout);
        }

        var input = CreateInput(objectPath, method);
        try
        {
            WmiObject.Fill(input, arguments);
            return Invoke(objectPath, method, input, timeout);
        }
        finally
        {
            _ = input->Release();
        }
    }

    /// <summary>Connects to a local namespace with the caller's identity.</summary>
    /// <param name="namespacePath">The local namespace path.</param>
    /// <returns>The connection.</returns>
    /// <exception cref="UnauthorizedAccessException">The caller cannot open the namespace.</exception>
    /// <exception cref="WindowsManagementException">WMI or the namespace is unavailable.</exception>
    internal static WmiConnection Open(string namespacePath)
    {
        using var path = new WmiText(namespacePath);
        _ = WmiError.Check(WbemLocator.CreateInstance<IWbemLocator>(out var locator));
        try
        {
            IWbemServices* services = null;
            _ = WmiError.Check(locator->ConnectServer(path.Value, default, default, default, UseMaximumWait, default, null, &services));
            WmiProxy.Secure((IUnknown*)services);
            return new(services);
        }
        finally
        {
            _ = locator->Release();
        }
    }

    /// <summary>Verifies that a provider method finished and succeeded.</summary>
    /// <param name="method">The provider method.</param>
    /// <param name="wait">The result of waiting for the method.</param>
    /// <param name="status">The final method status, which is valid only when the wait did not time out.</param>
    /// <exception cref="UnauthorizedAccessException">The provider denied access.</exception>
    /// <exception cref="WindowsManagementException">The method is still running or failed.</exception>
    internal static void CheckCompletion(string method, HRESULT wait, int status)
    {
        if (wait.Value == (int)WBEMSTATUS.WBEM_S_TIMEDOUT)
        {
            throw new WindowsManagementException(
                $"The provider did not finish {method} in time. The request can still complete.",
                (int)WBEMSTATUS.WBEM_E_TIMED_OUT);
        }

        _ = WmiError.Check(new(status));
    }

    /// <summary>Creates an input object from the signature of a method, then releases the signature.</summary>
    /// <param name="signature">The owned input signature, or null for a method without input parameters.</param>
    /// <returns>The owned input object.</returns>
    /// <exception cref="WindowsManagementException">The method takes no input parameters.</exception>
    private static IWbemClassObject* SpawnInput(IWbemClassObject* signature)
    {
        if (signature is null)
        {
            throw WmiError.ToException(WBEMSTATUS.WBEM_E_INVALID_METHOD_PARAMETERS);
        }

        IWbemClassObject* input = null;
        var status = signature->SpawnInstance(0, &input);
        _ = signature->Release();
        _ = WmiError.Check(status);
        return input;
    }

    /// <summary>Creates the empty input parameters of a provider method.</summary>
    /// <param name="objectPath">The relative class or instance path.</param>
    /// <param name="method">The provider method.</param>
    /// <returns>The owned input object.</returns>
    /// <exception cref="WindowsManagementException">The class or the method does not exist, or takes no input parameters.</exception>
    private IWbemClassObject* CreateInput(string objectPath, string method)
    {
        using var className = new WmiText(objectPath.Split('.')[0]);
        IWbemClassObject* definition = null;
        _ = WmiError.Check(_services->GetObject(className.Value, WBEM_GENERIC_FLAG_TYPE.WBEM_FLAG_RETURN_WBEM_COMPLETE, null, &definition, null));
        try
        {
            IWbemClassObject* signature = null;
            fixed (char* name = method)
            {
                _ = WmiError.Check(definition->GetMethod(name, 0, &signature, null));
            }

            return SpawnInput(signature);
        }
        finally
        {
            _ = definition->Release();
        }
    }

    /// <summary>Submits a provider method and waits for it.</summary>
    /// <param name="objectPath">The relative class or instance path.</param>
    /// <param name="method">The provider method.</param>
    /// <param name="input">The borrowed input object, or null.</param>
    /// <param name="timeout">The longest time to wait.</param>
    /// <returns>The output parameters.</returns>
    private WmiRow Invoke(string objectPath, string method, IWbemClassObject* input, TimeSpan timeout)
    {
        using var path = new WmiText(objectPath);
        using var name = new WmiText(method);
        IWbemCallResult* pending = null;
        _ = WmiError.Check(_services->ExecMethod(path.Value, name.Value, WBEM_GENERIC_FLAG_TYPE.WBEM_FLAG_RETURN_IMMEDIATELY, null, input, null, &pending));
        WmiProxy.Secure((IUnknown*)pending);
        try
        {
            var status = 0;
            var wait = WmiError.Check(pending->GetCallStatus(WmiReader.ToMilliseconds(timeout), &status));
            CheckCompletion(method, wait, status);

            // A method without output parameters has no result object, and WMI reports that as a failure.
            IWbemClassObject* output = null;
            _ = pending->GetResultObject(0, &output);
            return WmiObject.DetachAndRelease(output);
        }
        finally
        {
            _ = pending->Release();
        }
    }
}
