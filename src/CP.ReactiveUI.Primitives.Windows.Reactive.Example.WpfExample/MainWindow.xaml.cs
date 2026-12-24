// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>ReactiveUI view for the Windows Interaction Laboratory.</summary>
[System.Diagnostics.DebuggerDisplay("{Title,nq}")]
public partial class MainWindow : ReactiveLabWindow<MainViewModel>
{
    /// <summary>The resolution of the dashboard preview.</summary>
    private const double PreviewDpi = 96;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class and scopes view resources to activation.</summary>
    public MainWindow()
    {
        InitializeComponent();
        _ = this.WhenActivated(AttachViewResources);
        Closed += (_, _) => ViewModel?.Dispose();
    }

    /// <inheritdoc />
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);

        // The service needs the window itself, so the view model is created once the window is initialized.
        ViewModel = new(new WindowsLabService(this));
        DataContext = ViewModel;
    }

    /// <summary>Connects the view to the view model for one activation.</summary>
    /// <param name="disposables">Ties a resource to the activation.</param>
    private void AttachViewResources(Action<IDisposable> disposables)
    {
        ViewModel.CaptureDashboard.RegisterHandler(context => context.SetOutput(CaptureDashboard())).TrackWith(disposables);
        Observable.Switch(ViewModel.WhenAnyValue(static viewModel => viewModel.GuardMode)
            .Select(ViewModel.CreateWindowGuard))
            .Subscribe(static _ => { }, ViewModel.ReportGuardFailure)
            .TrackWith(disposables);
    }

    /// <summary>Renders only this dashboard to an in-memory preview; no screen or file capture is performed.</summary>
    /// <returns>The frozen dashboard preview.</returns>
    private RenderTargetBitmap CaptureDashboard()
    {
        var width = Math.Max(1, checked((int)DashboardRoot.ActualWidth));
        var height = Math.Max(1, checked((int)DashboardRoot.ActualHeight));
        RenderTargetBitmap bitmap = new(width, height, PreviewDpi, PreviewDpi, PixelFormats.Pbgra32);
        bitmap.Render(DashboardRoot);
        bitmap.Freeze();
        return bitmap;
    }
}
