// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Wpf;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Wpf;
#endif
/// <summary>Extensions for the WPF Window class.</summary>
public static class WindowDpiExtensions
{
    /// <summary>The logger for WPF DPI extension operations.</summary>
    private static readonly HostLogger Log = new(typeof(WindowDpiExtensions));

    /// <summary>Creates the window-message stream for a WPF window.</summary>
    private static Func<Window, IObservable<WindowMessageInfo>> _windowMessageSource =
        static window => window.ObserveWindowMessages();

    /// <summary>Extension methods for framework elements.</summary>
    /// <param name="frameworkElement">The framework element to scale.</param>
    extension(FrameworkElement frameworkElement)
    {
        /// <summary>This can be used to change the scaling of the FrameworkElement.</summary>
        /// <param name="scaleFactor">double with the factor (1.0 = 100% = 96 dpi).</param>
        public void UpdateLayoutTransform(double scaleFactor)
        {
            Log.LayoutScaled(frameworkElement.GetType(), scaleFactor);
            if (VisualTreeHelper.GetChildrenCount(frameworkElement) == 0)
            {
                return;
            }

            var child = VisualTreeHelper.GetChild(frameworkElement, 0);
            if (Math.Abs(scaleFactor - 1.0) > double.Epsilon)
            {
                ScaleTransform scaleTransform = new(scaleFactor, scaleFactor);
                child.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform);
            }
            else
            {
                child.SetValue(FrameworkElement.LayoutTransformProperty, null);
            }
        }
    }

    /// <summary>Extension methods for WPF windows.</summary>
    /// <param name="window">The WPF window to attach DPI behavior to.</param>
    extension(Window window)
    {
        /// <summary>
        /// Handle DPI changes for the specified Window. WPF scales a window for its DPI itself, so the content gets a layout transform only
        /// when WPF does not follow the DPI, such as before Windows 10 version 1607. A window without a handle gets one at once, while the
        /// calling thread uses a per-monitor DPI awareness context, so set properties that WPF accepts only before the handle exists, such
        /// as <see cref="Window.AllowsTransparency" />, and subscribe to <see cref="Window.SourceInitialized" /> before this call.
        /// </summary>
        /// <returns>DpiHandler.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the window has no handle because it was closed.</exception>
        public DpiHandler AttachDpiHandler()
        {
            Throw.IfNull(window);

            var windowMessages = _windowMessageSource(window);
            DpiHandler dpiHandler = new(needsListenerWorkaround: false, changesThreadContext: false);
            AttachDpiHandlerCore(
                window,
                dpiHandler,
                windowMessages,
                static (targetWindow, scaleFactor) => targetWindow.UpdateLayoutTransform(scaleFactor));
            WindowInteropHelper interopHelper = new(window);
            if (interopHelper.Handle == IntPtr.Zero)
            {
                dpiHandler.CreatePerMonitorWindow(() => _ = interopHelper.EnsureHandle());
            }

            return dpiHandler;
        }

        /// <summary>
        /// Attach a DpiHandler to the specified window using supplied message and layout hooks. A message arrives before WPF handles it, so
        /// the layout scale is reset when WPF reports that it changed its own scale.
        /// </summary>
        /// <param name="dpiHandler">DpiHandler.</param>
        /// <param name="windowMessages">The window message observable.</param>
        /// <param name="updateLayoutTransform">The layout transform callback.</param>
        internal void AttachDpiHandlerCore(DpiHandler dpiHandler, IObservable<WindowMessageInfo> windowMessages, Action<Window, double> updateLayoutTransform)
        {
            Log.DpiHandlerAttached(window.GetType());
            DpiChangedEventHandler resetLayoutTransform = (_, change) =>
            {
                // The event of an image in the window also arrives here, for example when the image is measured for the first time.
                if (ReferenceEquals(change.OriginalSource, window))
                {
                    updateLayoutTransform(window, 1.0);
                }
            };
            window.DpiChanged += resetLayoutTransform;
            var changeSubscription = dpiHandler.ObserveDpiChanges().Subscribe(dpiChangeInfo =>
            {
                updateLayoutTransform(window, GetLayoutScale(window, dpiChangeInfo.NewDpi));
            });
            var transformSubscription = Scope.Create(
                Tuple.Create(window, resetLayoutTransform, changeSubscription),
                static transform =>
            {
                transform.Item1.DpiChanged -= transform.Item2;
                transform.Item3.Dispose();
            });
            var messageSubscription = windowMessages.Subscribe(message =>
            {
                _ = dpiHandler.HandleWindowMessages(message);
                if (message.Message == WindowsMessages.WM_NCCREATE)
                {
                    updateLayoutTransform(window, GetLayoutScale(window, NativeDpiMethods.GetDpi((nint)message.Handle)));
                }
                else if (message.Message == WindowsMessages.WM_DESTROY)
                {
                    Log.DpiHandlerDetached(window.GetType());
                    transformSubscription.Dispose();
                }
            });
            dpiHandler.MessageHandler = Scope.Create(
                Tuple.Create(transformSubscription, messageSubscription),
                static subscriptions =>
            {
                subscriptions.Item2.Dispose();
                subscriptions.Item1.Dispose();
            });
        }
    }

    /// <summary>Exchanges the WPF message source for deterministic tests.</summary>
    /// <param name="windowMessageSource">The replacement message source.</param>
    /// <returns>The previous message source.</returns>
    internal static Func<Window, IObservable<WindowMessageInfo>> ExchangeWindowMessageSource(
        Func<Window, IObservable<WindowMessageInfo>> windowMessageSource)
    {
        Throw.IfNull(windowMessageSource);
        var previousWindowMessageSource = _windowMessageSource;
        _windowMessageSource = windowMessageSource;
        return previousWindowMessageSource;
    }

    /// <summary>Gets the part of the DPI of a window that WPF does not apply itself.</summary>
    /// <param name="window">The window. WPF renders it with the default scale while it has no handle.</param>
    /// <param name="dpi">The DPI of the window.</param>
    /// <returns>The scale for the content of the window, which is 1.0 when WPF renders the window for the DPI.</returns>
    private static double GetLayoutScale(Window window, int dpi)
    {
        var windowHandle = new WindowInteropHelper(window).Handle;
        var source = windowHandle == IntPtr.Zero ? null : HwndSource.FromHwnd(windowHandle);
        var renderScale = source?.CompositionTarget.TransformToDevice.M11 ?? 1.0;
        return (double)dpi / DpiCalculator.DefaultScreenDpi / renderScale;
    }
}
