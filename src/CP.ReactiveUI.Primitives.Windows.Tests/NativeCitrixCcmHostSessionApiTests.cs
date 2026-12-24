// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the Citrix CCM SDK is found, loaded, called and released.</summary>
public sealed class NativeCitrixCcmHostSessionApiTests
{
    /// <summary>The queried session.</summary>
    private const int SessionId = 42;

    /// <summary>The result code of a failed call.</summary>
    private const int FailureCode = 5;

    /// <summary>The ERROR_SHARING_VIOLATION code.</summary>
    private const int SharingViolationError = 32;

    /// <summary>The name of the module file that the registry tests look for.</summary>
    private const string ModuleName = "CCMSDK-test.dll";

    /// <summary>Verifies that every field of a session is read, and that the structure is released.</summary>
    /// <param name="oddFlags">The value of the flags at odd positions.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SessionInformationIsReadAndReleasedAsync(bool oddFlags)
    {
        using var sdk = new FakeCcmSdk { OddFlags = oddFlags };
        using var api = sdk.Open();

        var result = api.GetSessionInfo(SessionId);

        await Assert.That(result.Succeeded).IsTrue();
        await Assert.That(result.SessionId).IsEqualTo(SessionId);
        await Assert.That(result.SessionInformation).IsEqualTo(sdk.CreateExpectedInformation(SessionId));
        await Assert.That(sdk.OpenSessions).IsEqualTo(0);
        await Assert.That(string.Join("|", sdk.Calls)).IsEqualTo($"initialize {FakeCcmSdk.ConnectionName}|query 42|free 1");
    }

    /// <summary>Verifies that a query that fails or finds no session has no information, and that nothing leaks.</summary>
    /// <param name="resultCode">The result code of the query.</param>
    /// <param name="hasSession">Whether the query allocates a structure.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(FailureCode, true)]
    [Arguments(FailureCode, false)]
    [Arguments(0, false)]
    public async Task QueryWithoutSessionHasNoInformationAsync(int resultCode, bool hasSession)
    {
        using var sdk = new FakeCcmSdk { SessionResult = resultCode, HasSession = hasSession };
        using var api = sdk.Open();

        var result = api.GetSessionInfo(SessionId);

        await Assert.That(result).IsEqualTo(new(SessionId, resultCode, default, HasSessionInformation: false));
        await Assert.That(result.Succeeded).IsFalse();
        await Assert.That(sdk.OpenSessions).IsEqualTo(0);
        await Assert.That(sdk.Calls.Contains("free 1")).IsEqualTo(hasSession);
    }

    /// <summary>Verifies that session commands pass the identifier and return their own result code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SessionCommandsReturnTheirResultCodeAsync()
    {
        using var sdk = new FakeCcmSdk { DisconnectResult = FailureCode };
        using var api = sdk.Open();

        await Assert.That(api.DisconnectSession(SessionId)).IsEqualTo(new(SessionId, FailureCode));
        await Assert.That(api.LogoffSession(SessionId).Succeeded).IsTrue();
        await Assert.That(string.Join("|", sdk.Calls)).IsEqualTo($"initialize {FakeCcmSdk.ConnectionName}|disconnect 42|logoff 42");
    }

    /// <summary>Verifies that disposal ends the use of the SDK once, releases the module and prevents further calls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposalReleasesTheSdkOnceAsync()
    {
        using var sdk = new FakeCcmSdk();
        var api = sdk.Open();
        await Assert.That(sdk.Module.IsInvalid).IsFalse();
        await Assert.That(sdk.Module.IsClosed).IsFalse();

        api.Dispose();
        api.Dispose();

        await Assert.That(sdk.Module.IsClosed).IsTrue();
        await Assert.That(() => api.GetSessionInfo(SessionId)).Throws<ObjectDisposedException>();
        await Assert.That(() => api.DisconnectSession(SessionId)).Throws<ObjectDisposedException>();
        await Assert.That(() => api.LogoffSession(SessionId)).Throws<ObjectDisposedException>();
        await Assert.That(string.Join("|", sdk.Calls)).IsEqualTo($"initialize {FakeCcmSdk.ConnectionName}|uninitialize");
    }

    /// <summary>Verifies that the module is released when the SDK refuses the connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RefusedInitializationReleasesTheModuleAsync()
    {
        using var sdk = new FakeCcmSdk { InitializeResult = FailureCode };

        var error = await Assert.That(sdk.Open).Throws<InvalidOperationException>();

        await Assert.That(error.Message).Contains("result code 5");
        await Assert.That(sdk.Module.IsClosed).IsTrue();
        await Assert.That(sdk.Calls.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that the module is released, and the SDK not used, when an export is missing.</summary>
    /// <param name="export">The missing export.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("CCMInitialize")]
    [Arguments("CCMFreeICASession")]
    public async Task MissingExportReleasesTheModuleAsync(string export)
    {
        using var sdk = new FakeCcmSdk { MissingExport = export };

        var error = await Assert.That(sdk.Open).Throws<EntryPointNotFoundException>();

        await Assert.That(error.Message).Contains(export);
        await Assert.That(sdk.Module.IsClosed).IsTrue();
        await Assert.That(sdk.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a library that is not the SDK is loaded, rejected and released again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LibraryWithoutCcmExportsIsReleasedAsync()
    {
        using var folder = new TemporaryFolder();
        var path = folder.GetPath($"cp-ccm-{Guid.NewGuid():N}.dll");
        File.Copy(Path.Combine(Environment.SystemDirectory, "msimg32.dll"), path);

        var error = await Assert.That(() => new NativeCitrixCcmHostSessionApi(path, FakeCcmSdk.ConnectionName)).Throws<EntryPointNotFoundException>();

        await Assert.That(error.Message).Contains("CCMInitialize");
        await Assert.That(Kernel32Api.GetModuleHandle(Path.GetFileName(path))).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Verifies that the Windows error is reported when a module exists but cannot be loaded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ModuleThatCannotBeLoadedReportsTheWindowsErrorAsync()
    {
        using var folder = new TemporaryFolder();
        var path = folder.CreateExclusiveFile(ModuleName);

        var error = await Assert.That(() => new NativeCitrixCcmHostSessionApi(path, FakeCcmSdk.ConnectionName)).Throws<Win32Exception>();

        await Assert.That(error.NativeErrorCode).IsEqualTo(SharingViolationError);
    }

    /// <summary>Verifies that a path and a connection name are required.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PathAndConnectionNameAreRequiredAsync()
    {
        await Assert.That(static () => new NativeCitrixCcmHostSessionApi(null, FakeCcmSdk.ConnectionName)).Throws<ArgumentNullException>();
        await Assert.That(static () => new NativeCitrixCcmHostSessionApi(ModuleName, null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that installations without a usable folder are skipped until the module is found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InstalledModuleIsFoundInTheLastPlaceAsync()
    {
        using var folder = new TemporaryFolder();
        using var registry = new InstallationRegistry();
        var expected = folder.CreateExclusiveFile(ModuleName);
        registry.SetInstallFolder(RegistryHive.LocalMachine, RegistryView.Registry32, One);
        registry.SetInstallFolder(RegistryHive.CurrentUser, RegistryView.Registry64, " ");
        registry.SetInstallFolder(RegistryHive.CurrentUser, RegistryView.Registry32, folder.Location);

        var path = NativeCitrixCcmHostSessionApi.FindSdkPath(ModuleName, registry.Open);

        await Assert.That(path).IsEqualTo(expected);
        await Assert.That(string.Join("|", registry.Opened)).IsEqualTo(
            "LocalMachine-Registry64|LocalMachine-Registry32|CurrentUser-Registry64|CurrentUser-Registry32");
    }

    /// <summary>Verifies that a folder without the module is skipped, and that the search ends at the first match.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FolderWithoutTheModuleIsSkippedAsync()
    {
        using var emptyFolder = new TemporaryFolder();
        using var folder = new TemporaryFolder();
        using var registry = new InstallationRegistry();
        var expected = folder.CreateExclusiveFile(ModuleName);
        registry.SetInstallFolder(RegistryHive.LocalMachine, RegistryView.Registry64, emptyFolder.Location);
        registry.SetInstallFolder(RegistryHive.LocalMachine, RegistryView.Registry32, folder.Location);

        var path = NativeCitrixCcmHostSessionApi.FindSdkPath(ModuleName, registry.Open);

        await Assert.That(path).IsEqualTo(expected);
        await Assert.That(registry.Opened.Count).IsEqualTo(Two);
    }

    /// <summary>Verifies that a computer without an installation is reported with the name of the module.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingInstallationIsReportedAsync()
    {
        using var registry = new InstallationRegistry();

        var error = await Assert.That(() => NativeCitrixCcmHostSessionApi.FindSdkPath(ModuleName, registry.Open)).Throws<FileNotFoundException>();

        await Assert.That(error.Message).Contains(ModuleName);
        await Assert.That(registry.Opened.Count).IsEqualTo(Four);
    }

    /// <summary>Verifies that the module name depends on the process architecture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ModuleNameMatchesTheProcessArchitectureAsync()
    {
        await Assert.That(NativeCitrixCcmHostSessionApi.GetSdkModuleName(true)).IsEqualTo("CCMSDK64.dll");
        await Assert.That(NativeCitrixCcmHostSessionApi.GetSdkModuleName(false)).IsEqualTo("CCMSDK.dll");
    }

    /// <summary>Owns a new folder for temporary files.</summary>
    private sealed class TemporaryFolder : IDisposable
    {
        /// <summary>The files that are held open.</summary>
        private readonly List<FileStream> _files = [];

        /// <summary>Initializes a new instance of the <see cref="TemporaryFolder"/> class.</summary>
        internal TemporaryFolder() => Location = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"cp-ccm-{Guid.NewGuid():N}")).FullName;

        /// <summary>Gets the path of the folder.</summary>
        internal string Location { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var file in _files)
            {
                file.Dispose();
            }

            Directory.Delete(Location, recursive: true);
        }

        /// <summary>Gets the path of a file in the folder.</summary>
        /// <param name="fileName">The file name.</param>
        /// <returns>The path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal string GetPath(string fileName) => Path.Combine(Location, fileName);

        /// <summary>Creates an empty file that nothing else can open until the folder is deleted.</summary>
        /// <param name="fileName">The file name.</param>
        /// <returns>The path of the file.</returns>
        internal string CreateExclusiveFile(string fileName)
        {
            var path = GetPath(fileName);
            _files.Add(new(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None));
            return path;
        }
    }

    /// <summary>Holds the installation keys of the registry hives below a volatile key of the user.</summary>
    private sealed class InstallationRegistry : IDisposable
    {
        /// <summary>The path of the volatile key.</summary>
        private readonly string _root = $@"Software\CP.ReactiveUI.Primitives.Windows.Tests.{Guid.NewGuid():N}";

        /// <summary>Gets the opened places in order.</summary>
        internal List<string> Opened { get; } = [];

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);

        /// <summary>Opens the key that takes the place of a hive.</summary>
        /// <param name="hive">The registry hive.</param>
        /// <param name="view">The registry view.</param>
        /// <returns>The key.</returns>
        internal RegistryKey Open(RegistryHive hive, RegistryView view)
        {
            Opened.Add($"{hive}-{view}");
            return Create(hive, view, string.Empty);
        }

        /// <summary>Registers an installation folder.</summary>
        /// <param name="hive">The registry hive.</param>
        /// <param name="view">The registry view.</param>
        /// <param name="value">The value of the installation folder.</param>
        internal void SetInstallFolder(RegistryHive hive, RegistryView view, object value)
        {
            using var key = Create(hive, view, @"\Software\Citrix\Install\ICA Client");
            key.SetValue("InstallFolder", value);
        }

        /// <summary>Creates a volatile key below the key that takes the place of a hive.</summary>
        /// <param name="hive">The registry hive.</param>
        /// <param name="view">The registry view.</param>
        /// <param name="path">The path below the hive.</param>
        /// <returns>The key.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private RegistryKey Create(RegistryHive hive, RegistryView view, string path) =>
            Registry.CurrentUser.CreateSubKey($@"{_root}\{hive}-{view}{path}", writable: true, RegistryOptions.Volatile);
    }
}
