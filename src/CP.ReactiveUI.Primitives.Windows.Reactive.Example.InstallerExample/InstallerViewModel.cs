// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Runtime.CompilerServices;
using System.Security;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using CP.ReactiveUI.Primitives.Windows.Integrations.Browser;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Dialogs;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using SystemEnvironment = System.Environment;

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Coordinates the non-destructive Deployment Studio simulation.</summary>
[DebuggerDisplay("{Headline,nq} ({Progress}%)")]
public sealed class InstallerViewModel : ReactiveObject, IDisposable
{
    /// <summary>The name of the inspection stage.</summary>
    private const string InspectStage = "Inspect";

    /// <summary>The name of the apply stage, also used as its diagnostic source.</summary>
    private const string ApplyStage = "Apply";

    /// <summary>The diagnostic source for shell integration.</summary>
    private const string ShellSource = "Shell";

    /// <summary>The diagnostic source for the simulated workflow.</summary>
    private const string WorkflowSource = "Workflow";

    /// <summary>The progress value of completed work, in percent.</summary>
    private const double CompleteProgress = 100D;

    /// <summary>The largest number of diagnostics kept.</summary>
    private const int DiagnosticCapacity = 200;

    /// <summary>The number of installed products sampled for metadata.</summary>
    private const int PackageSampleLimit = 250;

    /// <summary>The number of window handles sampled.</summary>
    private const int WindowSampleLimit = 75;

    /// <summary>The longest wait for the window sample, in seconds.</summary>
    private const int WindowSampleTimeoutSeconds = 3;

    /// <summary>The number of bytes in the next larger size unit.</summary>
    private const int BytesPerUnit = 1024;

    /// <summary>The simulated duration of validation, in milliseconds.</summary>
    private const int ValidationDelayMilliseconds = 450;

    /// <summary>The simulated duration of lock inspection, in milliseconds.</summary>
    private const int LockInspectionDelayMilliseconds = 350;

    /// <summary>The simulated duration of staging, in milliseconds.</summary>
    private const int StagingDelayMilliseconds = 850;

    /// <summary>The simulated duration of applying, in milliseconds.</summary>
    private const int ApplyDelayMilliseconds = 900;

    /// <summary>The simulated duration of verification, in milliseconds.</summary>
    private const int VerificationDelayMilliseconds = 300;

    /// <summary>Publishes workflow events.</summary>
    private readonly Subject<DeploymentEvent> _events = new();

    /// <summary>Holds whether an operation is active.</summary>
    private readonly ObservableAsPropertyHelper<bool> _isBusy;

    /// <summary>Holds whether the plan is valid.</summary>
    private readonly ObservableAsPropertyHelper<bool> _planIsValid;

    /// <summary>Holds the validation message.</summary>
    private readonly ObservableAsPropertyHelper<string> _validationSummary;

    /// <summary>The subscription that surfaces command errors.</summary>
    private readonly IDisposable _errorSubscription;

    /// <summary>Cancels the current simulation.</summary>
    private CancellationTokenSource _workflowCancellation;

    /// <summary>The package to inspect.</summary>
    private string _packagePath;

    /// <summary>The proposed installation root.</summary>
    private string _installRoot;

    /// <summary>Non-zero once the view model has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="InstallerViewModel"/> class.</summary>
    public InstallerViewModel()
    {
        var executablePath = GetExecutablePath();
        _packagePath = executablePath;
        _installRoot = Path.Combine(
            SystemEnvironment.GetFolderPath(SystemEnvironment.SpecialFolder.ProgramFiles),
            "Contoso",
            "Orbit Desktop");

        Stages = new ObservableCollection<DeploymentStageViewModel>
        {
            new(InspectStage, "Inventory OS, identity, installed products and active windows"),
            new("Validate", "Normalize paths and verify package, space and policy prerequisites"),
            new("Resolve", "Ask Restart Manager which processes hold the simulated payload"),
            new("Stage", "Model package extraction and environment-variable mutations"),
            new(ApplyStage, "Simulate files, shortcuts, registration and process execution"),
            new("Verify", "Run read-only diagnostics and produce the deployment report"),
        };

        EnvironmentFacts = new();
        PlannedOperations = new();
        Diagnostics = new();

        var validation = this.WhenAnyValue(
                static x => x.PackagePath,
                static x => x.InstallRoot,
                static x => x.AcceptSimulation,
                ValidatePlan)
            .Replay(1)
            .RefCount();

        _validationSummary = validation.ToProperty(this, static x => x.ValidationSummary);
        _planIsValid = validation.Select(static message => string.Equals(message, "Plan is valid", StringComparison.Ordinal))
            .ToProperty(this, static x => x.PlanIsValid);

        InspectEnvironment = ReactiveCommand.CreateFromTask(InspectEnvironmentAsync);
        BrowsePackage = ReactiveCommand.Create(BrowseForPackage);
        RefreshPlan = ReactiveCommand.Create(BuildPlan);
        RunWorkflow = ReactiveCommand.CreateFromTask(RunWorkflowAsync, this.WhenAnyValue(static x => x.PlanIsValid));
        CancelWorkflow = ReactiveCommand.Create(CancelCurrentWorkflow, RunWorkflow.IsExecuting);
        RunReadOnlyProbe = ReactiveCommand.CreateFromTask(RunReadOnlyProbeAsync, RunWorkflow.IsExecuting.Select(static running => !running));
        RevealPackage = ReactiveCommand.Create(RevealPackageInExplorer, this.WhenAnyValue(static x => x.PackagePath).Select(File.Exists));
        ClearDiagnostics = ReactiveCommand.Create(ClearDiagnosticLog);

        _isBusy = Observable.Merge(InspectEnvironment.IsExecuting, RunWorkflow.IsExecuting, RunReadOnlyProbe.IsExecuting)
            .ToProperty(this, static x => x.IsBusy, false);

        _errorSubscription = Observable.Merge(
                InspectEnvironment.ThrownExceptions,
                BrowsePackage.ThrownExceptions,
                RefreshPlan.ThrownExceptions,
                RunWorkflow.ThrownExceptions,
                CancelWorkflow.ThrownExceptions,
                RunReadOnlyProbe.ThrownExceptions,
                RevealPackage.ThrownExceptions)
            .Subscribe(ReportCommandError);

        BuildPlan();
        AddDiagnostic(DiagnosticSeverity.Information, "Studio", "Deployment Studio initialized in dry-run mode.");
    }

    /// <summary>Gets or sets the package to inspect and simulate.</summary>
    public string PackagePath
    {
        get => _packagePath;
        set => this.RaiseAndSetIfChanged(ref _packagePath, value);
    }

    /// <summary>Gets or sets the proposed installation root.</summary>
    public string InstallRoot
    {
        get => _installRoot;
        set => this.RaiseAndSetIfChanged(ref _installRoot, value);
    }

    /// <summary>Gets or sets the selected deployment environment.</summary>
    public string EnvironmentName
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Production";

    /// <summary>Gets or sets the selected release channel.</summary>
    public string ReleaseChannel
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Stable";

    /// <summary>Gets or sets a value indicating whether a Start menu shortcut is planned.</summary>
    public bool CreateStartMenuShortcut
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Gets or sets a value indicating whether a user PATH update is planned.</summary>
    public bool UpdateUserPath
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the studio is in dry-run mode.</summary>
    public bool DryRun
    {
        get;
        set
        {
            if (!value)
            {
                AddDiagnostic(DiagnosticSeverity.Warning, "Safety", "Simulation lock prevented live mode. This example never writes to the machine.");
                this.RaisePropertyChanged();
                return;
            }

            _ = this.RaiseAndSetIfChanged(ref field, true);
        }
    } = true;

    /// <summary>Gets or sets a value indicating acceptance of the simulation notice.</summary>
    public bool AcceptSimulation
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Gets the workflow completion percentage.</summary>
    public double Progress
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the prominent workflow heading.</summary>
    public string Headline
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Ready to inspect this workstation";

    /// <summary>Gets the detailed workflow status.</summary>
    public string Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "No changes are made by this studio.";

    /// <summary>Gets the most recent surfaced command error.</summary>
    public string LastError
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets the latest environment snapshot.</summary>
    public EnvironmentSnapshot Environment
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the active deployment stage.</summary>
    public DeploymentStageViewModel CurrentStage
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets a value indicating whether any asynchronous operation is active.</summary>
    public bool IsBusy => _isBusy.Value;

    /// <summary>Gets a value indicating whether the current plan passes validation.</summary>
    public bool PlanIsValid => _planIsValid.Value;

    /// <summary>Gets the current plan validation message.</summary>
    public string ValidationSummary => _validationSummary.Value;

    /// <summary>Gets the simulated deployment stages.</summary>
    public ObservableCollection<DeploymentStageViewModel> Stages { get; }

    /// <summary>Gets the environment facts displayed by the studio.</summary>
    public ObservableCollection<FactRow> EnvironmentFacts { get; }

    /// <summary>Gets the operations in the generated deployment plan.</summary>
    public ObservableCollection<PlanOperation> PlannedOperations { get; }

    /// <summary>Gets the structured diagnostic log.</summary>
    public ObservableCollection<DiagnosticEntry> Diagnostics { get; }

    /// <summary>Gets the typed workflow event stream.</summary>
    public IObservable<DeploymentEvent> Events => _events.AsObservable();

    /// <summary>Gets the command that refreshes the read-only workstation inventory.</summary>
    public ReactiveCommand<Unit, Unit> InspectEnvironment { get; }

    /// <summary>Gets the command that opens the local Windows file picker.</summary>
    public ReactiveCommand<Unit, Unit> BrowsePackage { get; }

    /// <summary>Gets the command that rebuilds the in-memory deployment plan.</summary>
    public ReactiveCommand<Unit, Unit> RefreshPlan { get; }

    /// <summary>Gets the command that runs the simulated deployment.</summary>
    public ReactiveCommand<Unit, Unit> RunWorkflow { get; }

    /// <summary>Gets the command that cancels the active simulation.</summary>
    public ReactiveCommand<Unit, Unit> CancelWorkflow { get; }

    /// <summary>Gets the command that runs a harmless redirected process probe.</summary>
    public ReactiveCommand<Unit, Unit> RunReadOnlyProbe { get; }

    /// <summary>Gets the command that reveals the selected package in Explorer.</summary>
    public ReactiveCommand<Unit, Unit> RevealPackage { get; }

    /// <summary>Gets the command that clears diagnostics.</summary>
    public ReactiveCommand<Unit, Unit> ClearDiagnostics { get; }

    /// <summary>Adds an environment-change notification from the Windows message stream.</summary>
    /// <param name="area">The changed settings area.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RecordEnvironmentChange(string area) =>
        AddDiagnostic(DiagnosticSeverity.Information, "Environment stream", string.IsNullOrWhiteSpace(area) ? "Windows settings changed." : $"Windows settings changed: {area}");

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _workflowCancellation?.Cancel();
        _workflowCancellation?.Dispose();
        _errorSubscription.Dispose();
        _isBusy.Dispose();
        _planIsValid.Dispose();
        _validationSummary.Dispose();
        _events.OnCompleted();
        _events.Dispose();
        InspectEnvironment.Dispose();
        BrowsePackage.Dispose();
        RefreshPlan.Dispose();
        RunWorkflow.Dispose();
        CancelWorkflow.Dispose();
        RunReadOnlyProbe.Dispose();
        RevealPackage.Dispose();
        ClearDiagnostics.Dispose();
    }

    /// <summary>Gets the path of the running executable.</summary>
    /// <returns>The path, or an empty string when it is unavailable.</returns>
    private static string GetExecutablePath()
    {
        var processId = Kernel32Api.GetCurrentProcessId();
        try
        {
            return Kernel32Api.GetProcessPath(processId);
        }
        catch (Win32Exception)
        {
            using var process = Process.GetCurrentProcess();
            return process.MainModule?.FileName ?? string.Empty;
        }
    }

    /// <summary>Checks the inputs of the plan.</summary>
    /// <param name="packagePath">The package to inspect.</param>
    /// <param name="installRoot">The proposed installation root.</param>
    /// <param name="accepted">Whether the simulation notice is accepted.</param>
    /// <returns>"Plan is valid", or the first problem found.</returns>
    private static string ValidatePlan(string packagePath, string installRoot, bool accepted)
    {
        if (!accepted)
        {
            return "Acknowledge the simulation-only safety notice.";
        }

        if (string.IsNullOrWhiteSpace(packagePath))
        {
            return "Select a package or executable to inspect.";
        }

        if (!File.Exists(packagePath))
        {
            return "The selected package does not exist.";
        }

        if (string.IsNullOrWhiteSpace(installRoot))
        {
            return "Enter a proposed installation root.";
        }

        try
        {
            var fullPath = Path.GetFullPath(installRoot);
            if (string.Equals(Path.GetPathRoot(fullPath), fullPath, StringComparison.OrdinalIgnoreCase))
            {
                return "The installation root must not be a drive root.";
            }
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return "The installation root is not a valid Windows path.";
        }

        return "Plan is valid";
    }

    /// <summary>Reads the workstation inventory.</summary>
    /// <returns>The inventory.</returns>
    private static EnvironmentSnapshot CreateEnvironmentSnapshot()
    {
        var processId = Kernel32Api.GetCurrentProcessId();
        var threadId = Kernel32Api.GetCurrentThreadId();
        var systemDrive = new DriveInfo(Path.GetPathRoot(SystemEnvironment.SystemDirectory));
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        var isAdministrator = principal.IsInRole(WindowsBuiltInRole.Administrator);
        var (installedProductCount, packageMetadataCount) = CountInstalledSoftware();
        var visibleWindowSample = CountRxWindowStream();
        var browserMajor = InternetExplorerVersion.Version;
        var browserMode = browserMajor > 0
            ? $"IE {browserMajor} / emulation {InternetExplorerVersion.GetEmbVersion()}"
            : "Not detected";

        return new()
        {
            OperatingSystem = SystemEnvironment.OSVersion.VersionString,
            Architecture = SystemEnvironment.Is64BitProcess ? "X64" : "X86",
            UserName = $"{SystemEnvironment.UserDomainName}\\{SystemEnvironment.UserName}",
            ProcessId = processId,
            ThreadId = threadId,
            IsAdministrator = isAdministrator,
            SessionId = SafeGetSessionId(),
            InstalledProductCount = installedProductCount,
            PackageMetadataCount = packageMetadataCount,
            VisibleWindowSample = visibleWindowSample,
            BrowserVersion = browserMode,
            AvailableSystemDriveBytes = systemDrive.AvailableFreeSpace,
        };
    }

    /// <summary>Counts the installed products and those in the sample that carry metadata.</summary>
    /// <returns>The product count and the metadata count.</returns>
    private static (int Products, int WithMetadata) CountInstalledSoftware()
    {
        var index = 0;
        var products = 0;
        var withMetadata = 0;
        foreach (var item in InstallationInformation.InstalledSoftware())
        {
            if (!string.IsNullOrWhiteSpace(item.DisplayName) && !item.SystemComponent)
            {
                products++;
            }

            if (index < PackageSampleLimit && (item.Id != Guid.Empty || !string.IsNullOrWhiteSpace(item.DisplayVersion)))
            {
                withMetadata++;
            }

            index++;
        }

        return (products, withMetadata);
    }

    /// <summary>Samples window handles through the Rx API.</summary>
    /// <returns>The number of handles seen.</returns>
    private static int CountRxWindowStream()
    {
        using var completed = new ManualResetEventSlim();
        var count = 0;
        Exception streamError = null;
        using var subscription = WindowsEnumerator.ObserveWindowHandles()
            .Take(WindowSampleLimit)
            .Subscribe(
                _ => Interlocked.Increment(ref count),
                error =>
                {
                    streamError = error;
                    completed.Set();
                },
                completed.Set);
        _ = completed.Wait(TimeSpan.FromSeconds(WindowSampleTimeoutSeconds));
        if (streamError is not null)
        {
            throw streamError;
        }

        return count;
    }

    /// <summary>Reads the logon session identifier.</summary>
    /// <returns>The identifier, or "Unavailable".</returns>
    private static string SafeGetSessionId()
    {
        try
        {
            return Advapi32Api.CurrentSessionId;
        }
        catch (Exception error) when (error is Win32Exception or SecurityException)
        {
            return "Unavailable";
        }
    }

    /// <summary>Normalizes a path for display.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The full path, or a placeholder.</returns>
    private static string NormalizePath(string path)
    {
        try
        {
            return string.IsNullOrWhiteSpace(path) ? "<not configured>" : Path.GetFullPath(path);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return "<invalid path>";
        }
    }

    /// <summary>Formats a byte count with a binary unit.</summary>
    /// <param name="bytes">The byte count.</param>
    /// <returns>The formatted size.</returns>
    private static string FormatBytes(long bytes)
    {
        string[] suffixes = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var suffixIndex = 0;
        while (value >= BytesPerUnit && suffixIndex < suffixes.Length - 1)
        {
            value /= BytesPerUnit;
            suffixIndex++;
        }

        return $"{value.ToString("0.##", CultureInfo.InvariantCulture)} {suffixes[suffixIndex]}";
    }

    /// <summary>Reads the workstation inventory and displays it.</summary>
    /// <returns>A task that completes when the inventory is shown.</returns>
    private async Task InspectEnvironmentAsync()
    {
        Headline = "Inspecting workstation";
        Status = "Reading Windows, identity, registry and desktop state…";
        Publish(InspectStage, "Read-only inventory started", 0);

        var snapshot = await Task.Run(CreateEnvironmentSnapshot);
        Environment = snapshot;
        EnvironmentFacts.Clear();
        EnvironmentFacts.Add(new("Operating system", snapshot.OperatingSystem));
        EnvironmentFacts.Add(new("Process / thread", $"{snapshot.ProcessId} / {snapshot.ThreadId}"));
        EnvironmentFacts.Add(new("Architecture", snapshot.Architecture));
        EnvironmentFacts.Add(new("Identity", snapshot.UserName));
        EnvironmentFacts.Add(new("Administrator", snapshot.IsAdministrator ? "Elevated" : "Standard token"));
        EnvironmentFacts.Add(new("Logon session SID", snapshot.SessionId));
        EnvironmentFacts.Add(new("Installed products", snapshot.InstalledProductCount.ToString(CultureInfo.InvariantCulture)));
        EnvironmentFacts.Add(new("Package metadata", snapshot.PackageMetadataCount.ToString(CultureInfo.InvariantCulture)));
        EnvironmentFacts.Add(new("Top-level windows", $"{snapshot.VisibleWindowSample.ToString(CultureInfo.InvariantCulture)} sampled"));
        EnvironmentFacts.Add(new("Legacy browser mode", snapshot.BrowserVersion));
        EnvironmentFacts.Add(new("Available system drive", FormatBytes(snapshot.AvailableSystemDriveBytes)));

        BuildPlan();
        Headline = snapshot.IsAdministrator ? "Elevated deployment simulation" : "Standard-user deployment simulation";
        Status = "Inventory complete. Review validation and planned operations.";
        Publish(InspectStage, "Inventory completed", CompleteProgress);
        AddDiagnostic(DiagnosticSeverity.Success, "Inspection", "Read-only environment inspection completed.");
    }

    /// <summary>Lets the user choose the package.</summary>
    private void BrowseForPackage()
    {
        var selectedPath = FileDialog.PickFileToOpen();
        if (string.IsNullOrWhiteSpace(selectedPath))
        {
            return;
        }

        PackagePath = selectedPath;
        BuildPlan();
        AddDiagnostic(DiagnosticSeverity.Information, ShellSource, "Package selected through CP file-dialog integration.");
    }

    /// <summary>Rebuilds the planned operations.</summary>
    private void BuildPlan()
    {
        PlannedOperations.Clear();
        var root = NormalizePath(InstallRoot);
        var packageName = string.IsNullOrWhiteSpace(PackagePath) ? "<not selected>" : Path.GetFileName(PackagePath);
        var pathOperation = UpdateUserPath ? $"Append {root} to user PATH" : "Leave user and machine PATH unchanged";
        var shortcutOperation = CreateStartMenuShortcut ? "Model a per-user Start menu shortcut" : "Do not create shortcuts";
        PlannedOperations.Add(new("Filesystem", $"Inspect {packageName} and model extraction to {root}", "SIMULATED"));
        PlannedOperations.Add(new("Environment", pathOperation, UpdateUserPath ? "PLANNED" : "SKIPPED"));
        PlannedOperations.Add(new(ShellSource, shortcutOperation, CreateStartMenuShortcut ? "PLANNED" : "SKIPPED"));
        PlannedOperations.Add(new("Registration", $"Model {ReleaseChannel} channel registration for {EnvironmentName}", "SIMULATED"));
        PlannedOperations.Add(new("Process", "Run only the read-only `cmd /c ver` diagnostic probe", "SAFE"));
        PlannedOperations.Add(new("Recovery", "Inspect package locks with Restart Manager; never shut down a process", "READ ONLY"));
        Publish("Plan", "Deployment plan rebuilt", Progress);
    }

    /// <summary>Runs the six simulated stages.</summary>
    /// <returns>A task that completes when the simulation ends.</returns>
    private async Task RunWorkflowAsync()
    {
        _workflowCancellation?.Dispose();
        _workflowCancellation = new();
        var token = _workflowCancellation.Token;
        LastError = string.Empty;
        Progress = 0;
        ResetStages();
        BuildPlan();
        Headline = "Deployment simulation running";
        AddDiagnostic(DiagnosticSeverity.Information, WorkflowSource, "Six-stage dry-run started. No write operations are implemented.");

        // The order matches the order of Stages.
        (string Detail, Func<Task> Action)[] steps =
        [
            ("Refreshing environment inventory", InspectEnvironmentAsync),
            ("Validating package, path, capacity and elevation policy", ValidateWorkflowAsync),
            ("Inspecting resource locks with Windows Restart Manager", InspectLocksAsync),
            ("Modeling package staging and environment changes", SimulateStagingAsync),
            ("Simulating registration, shortcuts and process launch", SimulateApplyAsync),
            ("Executing read-only verification probe", VerifyAsync),
        ];

        try
        {
            for (var index = 0; index < steps.Length; index++)
            {
                await ExecuteStageAsync(index, steps[index].Detail, steps[index].Action, token);
            }

            Progress = CompleteProgress;
            Headline = "Simulation completed safely";
            Status = "All stages completed. Zero files, registry values, variables or processes were changed.";
            Publish("Complete", Status, CompleteProgress);
            AddDiagnostic(DiagnosticSeverity.Success, WorkflowSource, "Dry-run completed with zero machine changes.");
        }
        catch (OperationCanceledException)
        {
            if (CurrentStage is not null)
            {
                CurrentStage.State = DeploymentStageState.Cancelled;
                CurrentStage.Detail = "Cancelled by operator";
            }

            Headline = "Simulation cancelled";
            Status = "Cancellation observed between safe simulation operations.";
            Publish("Cancelled", Status, Progress);
            AddDiagnostic(DiagnosticSeverity.Warning, WorkflowSource, "Simulation cancelled; no rollback was required.");
        }
    }

    /// <summary>Runs one stage and tracks its state.</summary>
    /// <param name="index">The position in Stages.</param>
    /// <param name="detail">What the stage is doing.</param>
    /// <param name="action">The work of the stage.</param>
    /// <param name="token">Cancels the simulation.</param>
    /// <returns>A task that completes when the stage is done.</returns>
    private async Task ExecuteStageAsync(int index, string detail, Func<Task> action, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var stage = Stages[index];
        CurrentStage = stage;
        stage.State = DeploymentStageState.Running;
        stage.Detail = detail;
        Status = detail;
        Progress = index * (CompleteProgress / Stages.Count);
        Publish(stage.Name, detail, Progress);
        await action();
        token.ThrowIfCancellationRequested();
        stage.State = DeploymentStageState.Complete;
        stage.Detail = "Completed safely";
        Progress = (index + 1) * (CompleteProgress / Stages.Count);
        Publish(stage.Name, "Completed", Progress);
    }

    /// <summary>Validates the plan and package.</summary>
    /// <returns>A task that completes after the simulated delay.</returns>
    /// <exception cref="InvalidOperationException">The plan is not valid.</exception>
    private Task ValidateWorkflowAsync()
    {
        if (!PlanIsValid)
        {
            throw new InvalidOperationException(ValidationSummary);
        }

        var fullRoot = Path.GetFullPath(InstallRoot);
        var package = new FileInfo(PackagePath);
        AddDiagnostic(DiagnosticSeverity.Success, "Validation", $"Package: {package.Name} ({FormatBytes(package.Length)}); normalized target: {fullRoot}");
        return DelaySimulationAsync(ValidationDelayMilliseconds);
    }

    /// <summary>Reports the processes holding the package.</summary>
    /// <returns>A task that completes when the locks are reported.</returns>
    private async Task InspectLocksAsync()
    {
        var token = _workflowCancellation.Token;
        var result = await Task.Run(
            () =>
            {
                token.ThrowIfCancellationRequested();
                using var manager = RestartManager.CreateSession();
                manager.RegisterFile(Path.GetFullPath(PackagePath));
                var holders = manager.GetProcessesUsingResources();
                var rebootReason = manager.GetRebootReason();
                var message = holders.Count == 0
                    ? $"No locking processes. Reboot reason: {rebootReason}."
                    : $"{holders.Count} process(es) reference the package. Reboot reason: {rebootReason}. No shutdown requested.";
                return new DiagnosticEntry(
                    TimeProvider.System.GetLocalNow(),
                    holders.Count == 0 ? DiagnosticSeverity.Success : DiagnosticSeverity.Information,
                    "Restart Manager",
                    message);
            },
            token);
        AddDiagnostic(result.Severity, result.Source, result.Message);
        await DelaySimulationAsync(LockInspectionDelayMilliseconds);
    }

    /// <summary>Describes the staging that would happen.</summary>
    /// <returns>A task that completes after the simulated delay.</returns>
    private async Task SimulateStagingAsync()
    {
        AddDiagnostic(DiagnosticSeverity.Information, "Staging", $"Would create: {NormalizePath(InstallRoot)}");
        AddDiagnostic(DiagnosticSeverity.Information, "Staging", UpdateUserPath ? "Would update the current user's PATH." : "PATH mutation omitted by plan.");
        await DelaySimulationAsync(StagingDelayMilliseconds);
    }

    /// <summary>Describes the changes that would be applied.</summary>
    /// <returns>A task that completes after the simulated delay.</returns>
    private async Task SimulateApplyAsync()
    {
        AddDiagnostic(DiagnosticSeverity.Information, ApplyStage, CreateStartMenuShortcut ? "Would create a per-user Start menu shortcut." : "Shortcut creation skipped.");
        AddDiagnostic(DiagnosticSeverity.Information, ApplyStage, "Registration and file copy are represented as events only.");
        await DelaySimulationAsync(ApplyDelayMilliseconds);
    }

    /// <summary>Runs the verification probe.</summary>
    /// <returns>A task that completes after the simulated delay.</returns>
    private async Task VerifyAsync()
    {
        await RunReadOnlyProbeAsync();
        await DelaySimulationAsync(VerificationDelayMilliseconds);
    }

    /// <summary>Runs <c>cmd /c ver</c> and logs its output.</summary>
    /// <returns>A task that completes when the process has exited.</returns>
    /// <exception cref="InvalidOperationException">The probe did not start or failed.</exception>
    private async Task RunReadOnlyProbeAsync()
    {
        const string fileName = "cmd.exe";
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = "/d /c ver",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("The read-only process probe did not start.");
        }

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await Task.Run(() => process.WaitForExit());
        var output = (await outputTask).Trim();
        var error = (await errorTask).Trim();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Read-only process probe exited with {process.ExitCode}: {error}");
        }

        AddDiagnostic(DiagnosticSeverity.Success, "Process", string.IsNullOrWhiteSpace(output) ? "`cmd /c ver` completed." : output);
    }

    /// <summary>Waits to make a simulated step visible.</summary>
    /// <param name="milliseconds">How long to wait.</param>
    /// <returns>A task that completes after the delay or on cancellation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Task DelaySimulationAsync(int milliseconds) => Task.Delay(milliseconds, _workflowCancellation?.Token ?? CancellationToken.None);

    /// <summary>Requests cancellation of the simulation.</summary>
    private void CancelCurrentWorkflow()
    {
        _workflowCancellation?.Cancel();
        Status = "Cancellation requested…";
    }

    /// <summary>Selects the package in Windows Explorer.</summary>
    private void RevealPackageInExplorer()
    {
        var fullPath = Path.GetFullPath(PackagePath);
        var startInfo = new ProcessStartInfo { FileName = "explorer.exe", UseShellExecute = true };
#if NETFRAMEWORK
        startInfo.Arguments = $"/select,\"{fullPath}\"";
#else
        startInfo.ArgumentList.Add("/select,");
        startInfo.ArgumentList.Add(fullPath);
#endif
        using var process = Process.Start(startInfo);
        AddDiagnostic(DiagnosticSeverity.Information, ShellSource, "Selected package revealed in Windows Explorer.");
    }

    /// <summary>Removes all diagnostics.</summary>
    private void ClearDiagnosticLog()
    {
        Diagnostics.Clear();
        LastError = string.Empty;
        AddDiagnostic(DiagnosticSeverity.Information, "Studio", "Diagnostic log cleared.");
    }

    /// <summary>Returns every stage to pending.</summary>
    private void ResetStages()
    {
        foreach (var stage in Stages)
        {
            stage.State = DeploymentStageState.Pending;
            stage.Detail = stage.Description;
        }

        CurrentStage = null;
    }

    /// <summary>Shows a command failure.</summary>
    /// <param name="error">The failure.</param>
    private void ReportCommandError(Exception error)
    {
        LastError = error.Message;
        Headline = "An operation needs attention";
        Status = error.Message;
        AddDiagnostic(DiagnosticSeverity.Error, "Command", $"{error.GetType().Name}: {error.Message}");
    }

    /// <summary>Adds a diagnostic at the top of the log.</summary>
    /// <param name="severity">The severity.</param>
    /// <param name="source">The source component.</param>
    /// <param name="message">The message.</param>
    private void AddDiagnostic(DiagnosticSeverity severity, string source, string message)
    {
        Diagnostics.Insert(0, new(TimeProvider.System.GetLocalNow(), severity, source, message));
        while (Diagnostics.Count > DiagnosticCapacity)
        {
            Diagnostics.RemoveAt(Diagnostics.Count - 1);
        }
    }

    /// <summary>Publishes a workflow event.</summary>
    /// <param name="stage">The stage name.</param>
    /// <param name="message">The message.</param>
    /// <param name="progress">The completion percentage.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Publish(string stage, string message, double progress) =>
        _events.OnNext(new(TimeProvider.System.GetLocalNow(), stage, message, progress));
}
