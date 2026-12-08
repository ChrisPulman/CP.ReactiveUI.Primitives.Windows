// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
using ReactiveUI.Builder;

namespace CP.ReactiveUI.Primitives.Windows.Example.WpfExample;

/// <summary>Starts the Windows Interaction Laboratory with DPI awareness enabled.</summary>
[System.Diagnostics.DebuggerDisplay("{GetType().Name,nq}")]
public partial class App : Application
{
    /// <summary>Initializes a new instance of the <see cref="App"/> class and configures lean ReactiveUI WPF services.</summary>
    public App() => RxAppBuilder.CreateReactiveUIBuilder().WithWpf().BuildApp();

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        _ = NativeDpiMethods.EnableDpiAware();
        base.OnStartup(e);
    }
}
