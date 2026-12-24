// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace CPDeploymentStudio.Example;

/// <summary>Hosts the reactive, simulation-only deployment experience.</summary>
[DebuggerDisplay("Deployment Studio")]
public partial class InstallerWindow : ReactiveWindow<InstallerViewModel>
{
    /// <summary>The column width of a stage name in the event line.</summary>
    private const int StageColumnWidth = 10;

    /// <summary>Initializes a new instance of the <see cref="InstallerWindow"/> class.</summary>
    public InstallerWindow()
    {
        InitializeComponent();
        ViewModel = new();
        DataContext = ViewModel;

        _ = this.WhenActivated(disposables =>
        {
            var viewModel = ViewModel;
            if (viewModel is null)
            {
                return;
            }

            disposables.Add(viewModel.Events.Subscribe(deploymentEvent =>
            {
                EventStreamText.Text = FormattableString.Invariant(
                    $"{deploymentEvent.Timestamp:HH':'mm':'ss}  {deploymentEvent.Stage,-StageColumnWidth}  {deploymentEvent.Message}  ·  {deploymentEvent.Progress:0}%");
            }));

            disposables.Add(EnvironmentMonitor.EnvironmentChangeEvents
                .Subscribe(change => viewModel.RecordEnvironmentChange(change.Area)));

            disposables.Add(viewModel.InspectEnvironment.Execute().Subscribe());
        });

        Closed += (_, _) => ViewModel?.Dispose();
    }
}
