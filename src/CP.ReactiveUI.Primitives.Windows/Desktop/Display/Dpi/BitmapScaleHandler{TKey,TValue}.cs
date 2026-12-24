// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
#endif
/// <summary>Provides disposable bitmap values scaled for the current DPI.</summary>
/// <typeparam name="TKey">The bitmap key type.</typeparam>
/// <typeparam name="TValue">The disposable bitmap value type.</typeparam>
[System.Diagnostics.DebuggerDisplay("DPI = {_dpi}, Disposed = {_disposed}")]
public sealed class BitmapScaleHandler<TKey, TValue> : IDisposable
    where TValue : IDisposable
{
    /// <summary>Synchronizes access to cached images.</summary>
    private readonly ReaderWriterLockSlim _imagesLock = new();

    /// <summary>Synchronizes access to apply actions.</summary>
    private readonly ReaderWriterLockSlim _actionsLock = new();

    /// <summary>Cached images by key.</summary>
    private readonly Dictionary<TKey, TValue> _images = new();

    /// <summary>Registered image apply actions by target.</summary>
    private readonly Dictionary<object, Action> _applyActions = new();

    /// <summary>Is one when disposal has started.</summary>
    private int _disposed;

    /// <summary>The DPI that bitmaps are requested for.</summary>
    private int _dpi = DpiCalculator.DefaultScreenDpi;

    /// <summary>Indicates that a message has reported the DPI.</summary>
    private bool _isDpiKnown;

    /// <summary>The DPI change subscription.</summary>
    private IDisposable _dpiChangeSubscription;

    /// <summary>The bitmap provider.</summary>
    private Func<TKey, int, TValue> _bitmapProvider;

    /// <summary>The optional bitmap scaler.</summary>
    private Func<TValue, int, TValue> _bitmapScaler;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2" /> class.</summary>
    internal BitmapScaleHandler()
    {
    }

    /// <summary>
    /// Add an action which applies a bitmap. The action runs each time the DPI changes, and at once when the DPI is already known.
    /// </summary>
    /// <param name="apply">Action which assigns a bitmap.</param>
    /// <param name="imageKey">Key of the image.</param>
    /// <returns>The current bitmap scale handler.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public BitmapScaleHandler<TKey, TValue> AddApplyAction(Action<TValue> apply, TKey imageKey) => AddApplyAction(apply, imageKey, execute: false);

    /// <summary>
    /// Add an action which applies a bitmap. The action runs each time the DPI changes, and at once when the DPI is already known.
    /// </summary>
    /// <param name="apply">Action which assigns a bitmap.</param>
    /// <param name="imageKey">Key of the image.</param>
    /// <param name="execute">A value indicating whether the action also runs at once while the DPI is not known, with a bitmap for the default screen DPI.</param>
    /// <returns>The current bitmap scale handler.</returns>
    public BitmapScaleHandler<TKey, TValue> AddApplyAction(Action<TValue> apply, TKey imageKey, bool execute)
    {
        return AddTarget(apply, ApplyAction, execute);
        void ApplyAction() => apply(GetBitmap(imageKey));
    }

    /// <summary>Add a button as a bitmap target.</summary>
    /// <param name="button">The target button.</param>
    /// <param name="imageKey">Key of the image.</param>
    /// <param name="valueConverter">Function that converts the value to a bitmap.</param>
    /// <returns>The current bitmap scale handler.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public BitmapScaleHandler<TKey, TValue> AddTarget(Button button, TKey imageKey, Func<TValue, Bitmap> valueConverter) => AddTarget(button, imageKey, valueConverter, execute: false);

    /// <summary>Add a button as a bitmap target.</summary>
    /// <param name="button">The target button.</param>
    /// <param name="imageKey">Key of the image.</param>
    /// <param name="valueConverter">Function that converts the value to a bitmap.</param>
    /// <param name="execute">A value indicating whether the bitmap is also assigned at once while the DPI is not known.</param>
    /// <returns>The current bitmap scale handler.</returns>
    public BitmapScaleHandler<TKey, TValue> AddTarget(Button button, TKey imageKey, Func<TValue, Bitmap> valueConverter, bool execute)
    {
        return AddTarget(button, ApplyAction, execute);
        void ApplyAction() => button.Image = valueConverter(GetBitmap(imageKey));
    }

    /// <summary>Add a tool strip item as a bitmap target.</summary>
    /// <param name="toolStripItem">The target tool strip item.</param>
    /// <param name="imageKey">Key of the image.</param>
    /// <param name="valueConverter">Function that converts the value to a bitmap.</param>
    /// <returns>The current bitmap scale handler.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public BitmapScaleHandler<TKey, TValue> AddTarget(
        ToolStripItem toolStripItem,
        TKey imageKey,
        Func<TValue, Bitmap> valueConverter) =>
        AddTarget(toolStripItem, imageKey, valueConverter, execute: false);

    /// <summary>Add a tool strip item as a bitmap target.</summary>
    /// <param name="toolStripItem">The target tool strip item.</param>
    /// <param name="imageKey">Key of the image.</param>
    /// <param name="valueConverter">Function that converts the value to a bitmap.</param>
    /// <param name="execute">A value indicating whether the bitmap is also assigned at once while the DPI is not known.</param>
    /// <returns>The current bitmap scale handler.</returns>
    public BitmapScaleHandler<TKey, TValue> AddTarget(ToolStripItem toolStripItem, TKey imageKey, Func<TValue, Bitmap> valueConverter, bool execute)
    {
        return AddTarget(toolStripItem, ApplyAction, execute);
        void ApplyAction() => toolStripItem.Image = valueConverter(GetBitmap(imageKey));
    }

    /// <summary>Stops following the DPI and disposes the cached bitmaps.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _dpiChangeSubscription?.Dispose();
        ReleaseResources();
    }

    /// <summary>Remove a previously added target.</summary>
    /// <param name="target">The target to remove.</param>
    /// <returns>The current bitmap scale handler.</returns>
    public BitmapScaleHandler<TKey, TValue> RemoveTarget(object target)
    {
        _actionsLock.EnterWriteLock();
        try
        {
            _ = _applyActions.Remove(target);
        }
        finally
        {
            _actionsLock.ExitWriteLock();
        }

        return this;
    }

    /// <summary>Initializes the handler.</summary>
    /// <param name="dpiHandler">DPI handler.</param>
    /// <param name="bitmapProvider">A function which provides the requested bitmap.</param>
    /// <param name="bitmapScaler">A function to provide a newly scaled bitmap.</param>
    internal void Initialize(DpiHandler dpiHandler, Func<TKey, int, TValue> bitmapProvider, Func<TValue, int, TValue> bitmapScaler)
    {
        _bitmapProvider = bitmapProvider;
        _bitmapScaler = bitmapScaler;
        _dpi = dpiHandler.EffectiveDpi;
        _isDpiKnown = dpiHandler.CurrentDpi > 0;
        _dpiChangeSubscription = dpiHandler.ObserveDpiChanges().Subscribe(ProcessDpiChange);
    }

    /// <summary>Adds a target apply action.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="applyAction">The action to run.</param>
    /// <param name="execute">A value indicating whether the action also runs at once while the DPI is not known.</param>
    /// <returns>The current bitmap scale handler.</returns>
    private BitmapScaleHandler<TKey, TValue> AddTarget(object target, Action applyAction, bool execute)
    {
        _actionsLock.EnterWriteLock();
        try
        {
            _applyActions[target] = applyAction;
        }
        finally
        {
            _actionsLock.ExitWriteLock();
        }

        if (execute || _isDpiKnown)
        {
            applyAction();
        }

        return this;
    }

    /// <summary>Get bitmaps for displaying.</summary>
    /// <param name="imageKey">The image key.</param>
    /// <returns>The bitmap value.</returns>
    private TValue GetBitmap(TKey imageKey)
    {
        if (Volatile.Read(ref _disposed) != 0 || _bitmapProvider is null)
        {
            return default;
        }

        _imagesLock.EnterUpgradeableReadLock();
        try
        {
            if (_images.TryGetValue(imageKey, out var result))
            {
                return result;
            }

            var image = _bitmapProvider(imageKey, _dpi);
            if (image is null)
            {
                return default;
            }

            result = _bitmapScaler is null ? image : ScaleImage(image);
            if (result is null)
            {
                return default;
            }

            _imagesLock.EnterWriteLock();
            try
            {
                _images.Add(imageKey, result);
            }
            finally
            {
                _imagesLock.ExitWriteLock();
            }

            return result;
        }
        finally
        {
            _imagesLock.ExitUpgradeableReadLock();
        }
    }

    /// <summary>Scales an image of the provider, and disposes it unless the scaler returned the same image.</summary>
    /// <param name="image">The image of the provider.</param>
    /// <returns>The image of the scaler.</returns>
    private TValue ScaleImage(TValue image)
    {
        var isReplaced = true;
        try
        {
            var result = _bitmapScaler(image, _dpi);
            isReplaced = !EqualityComparer<TValue>.Default.Equals(image, result);
            return result;
        }
        finally
        {
            if (isReplaced)
            {
                image.Dispose();
            }
        }
    }

    /// <summary>Processes DPI Change information.</summary>
    /// <param name="dpiChangeInfo">DPI change information.</param>
    private void ProcessDpiChange(DpiChangeInfo dpiChangeInfo)
    {
        TValue[] replacedImages;
        _imagesLock.EnterWriteLock();
        try
        {
            replacedImages = [.. _images.Values];
            _images.Clear();
            _dpi = dpiChangeInfo.NewDpi;
            _isDpiKnown = true;
        }
        finally
        {
            _imagesLock.ExitWriteLock();
        }

        try
        {
            RunApplyActions();
        }
        finally
        {
            foreach (var image in replacedImages)
            {
                image.Dispose();
            }
        }
    }

    /// <summary>Runs the registered actions without holding a lock, so that an action can add or remove targets.</summary>
    private void RunApplyActions()
    {
        Action[] applyActions;
        _actionsLock.EnterReadLock();
        try
        {
            applyActions = [.. _applyActions.Values];
        }
        finally
        {
            _actionsLock.ExitReadLock();
        }

        foreach (var applyAction in applyActions)
        {
            applyAction();
        }
    }

    /// <summary>Forgets the targets and disposes the cached images.</summary>
    private void ReleaseResources()
    {
        _actionsLock.EnterWriteLock();
        try
        {
            _applyActions.Clear();
        }
        finally
        {
            _actionsLock.ExitWriteLock();
        }

        _imagesLock.EnterWriteLock();
        try
        {
            foreach (var value in _images.Values)
            {
                value.Dispose();
            }

            _images.Clear();
        }
        finally
        {
            _imagesLock.ExitWriteLock();
        }

        _imagesLock.Dispose();
        _actionsLock.Dispose();
    }
}
