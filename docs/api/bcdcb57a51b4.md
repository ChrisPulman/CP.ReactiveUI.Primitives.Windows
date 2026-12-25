<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.AddApplyAction(System.Action{\`1},\`0)](#api-e3f2286d54db)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.AddApplyAction(System.Action{\`1},\`0,System.Boolean)](#api-13d6d1318050)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.AddTarget(System.Windows.Forms.Button,\`0,System.Func{\`1,System.Drawing.Bitmap})](#api-30927e8515a6)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.AddTarget(System.Windows.Forms.Button,\`0,System.Func{\`1,System.Drawing.Bitmap},System.Boolean)](#api-5f691ae9cbc7)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.AddTarget(System.Windows.Forms.ToolStripItem,\`0,System.Func{\`1,System.Drawing.Bitmap})](#api-8f34f706ee5e)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.AddTarget(System.Windows.Forms.ToolStripItem,\`0,System.Func{\`1,System.Drawing.Bitmap},System.Boolean)](#api-d2c3d82c48e0)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.Dispose](#api-06898d473c67)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler\`2.RemoveTarget(System.Object)](#api-8418310c0aa9)

<a id="api-e3f2286d54db"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.AddApplyAction(System.Action{`1},`0)`

Add an action which applies a bitmap. The action runs each time the DPI changes, and at once when the DPI is already known.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.AddApplyAction(System.Action<TValue> apply, TKey imageKey)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:61`.

- `apply` (`System.Action<TValue>`): Action which assigns a bitmap.
- `imageKey` (`TKey`): Key of the image.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.Action<TValue> @apply, TKey @imageKey, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddApplyAction(@apply, @imageKey)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-13d6d1318050"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.AddApplyAction(System.Action{`1},`0,System.Boolean)`

Add an action which applies a bitmap. The action runs each time the DPI changes, and at once when the DPI is already known.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.AddApplyAction(System.Action<TValue> apply, TKey imageKey, bool execute)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:70`.

- `apply` (`System.Action<TValue>`): Action which assigns a bitmap.
- `imageKey` (`TKey`): Key of the image.
- `execute` (`bool`): A value indicating whether the action also runs at once while the DPI is not known, with a bitmap for the default screen DPI.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.Action<TValue> @apply, TKey @imageKey, global::System.Boolean @execute, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddApplyAction(@apply, @imageKey, @execute)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-30927e8515a6"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.AddTarget(System.Windows.Forms.Button,`0,System.Func{`1,System.Drawing.Bitmap})`

Add a button as a bitmap target.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.AddTarget(System.Windows.Forms.Button button, TKey imageKey, System.Func<TValue, System.Drawing.Bitmap> valueConverter)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:82`.

- `button` (`System.Windows.Forms.Button`): The target button.
- `imageKey` (`TKey`): Key of the image.
- `valueConverter` (`System.Func<TValue, System.Drawing.Bitmap>`): Function that converts the value to a bitmap.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.Windows.Forms.Button @button, TKey @imageKey, global::System.Func<TValue, global::System.Drawing.Bitmap> @valueConverter, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddTarget(@button, @imageKey, @valueConverter)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-5f691ae9cbc7"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.AddTarget(System.Windows.Forms.Button,`0,System.Func{`1,System.Drawing.Bitmap},System.Boolean)`

Add a button as a bitmap target.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.AddTarget(System.Windows.Forms.Button button, TKey imageKey, System.Func<TValue, System.Drawing.Bitmap> valueConverter, bool execute)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:90`.

- `button` (`System.Windows.Forms.Button`): The target button.
- `imageKey` (`TKey`): Key of the image.
- `valueConverter` (`System.Func<TValue, System.Drawing.Bitmap>`): Function that converts the value to a bitmap.
- `execute` (`bool`): A value indicating whether the bitmap is also assigned at once while the DPI is not known.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.Windows.Forms.Button @button, TKey @imageKey, global::System.Func<TValue, global::System.Drawing.Bitmap> @valueConverter, global::System.Boolean @execute, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddTarget(@button, @imageKey, @valueConverter, @execute)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8f34f706ee5e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.AddTarget(System.Windows.Forms.ToolStripItem,`0,System.Func{`1,System.Drawing.Bitmap})`

Add a tool strip item as a bitmap target.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.AddTarget(System.Windows.Forms.ToolStripItem toolStripItem, TKey imageKey, System.Func<TValue, System.Drawing.Bitmap> valueConverter)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:102`.

- `toolStripItem` (`System.Windows.Forms.ToolStripItem`): The target tool strip item.
- `imageKey` (`TKey`): Key of the image.
- `valueConverter` (`System.Func<TValue, System.Drawing.Bitmap>`): Function that converts the value to a bitmap.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.Windows.Forms.ToolStripItem @toolStripItem, TKey @imageKey, global::System.Func<TValue, global::System.Drawing.Bitmap> @valueConverter, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddTarget(@toolStripItem, @imageKey, @valueConverter)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d2c3d82c48e0"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.AddTarget(System.Windows.Forms.ToolStripItem,`0,System.Func{`1,System.Drawing.Bitmap},System.Boolean)`

Add a tool strip item as a bitmap target.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.AddTarget(System.Windows.Forms.ToolStripItem toolStripItem, TKey imageKey, System.Func<TValue, System.Drawing.Bitmap> valueConverter, bool execute)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:114`.

- `toolStripItem` (`System.Windows.Forms.ToolStripItem`): The target tool strip item.
- `imageKey` (`TKey`): Key of the image.
- `valueConverter` (`System.Func<TValue, System.Drawing.Bitmap>`): Function that converts the value to a bitmap.
- `execute` (`bool`): A value indicating whether the bitmap is also assigned at once while the DPI is not known.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.Windows.Forms.ToolStripItem @toolStripItem, TKey @imageKey, global::System.Func<TValue, global::System.Drawing.Bitmap> @valueConverter, global::System.Boolean @execute, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddTarget(@toolStripItem, @imageKey, @valueConverter, @execute)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-06898d473c67"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.Dispose`

Stops following the DPI and disposes the cached bitmaps.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.Dispose()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:121`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Dispose()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8418310c0aa9"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler`2.RemoveTarget(System.Object)`

Remove a previously added target.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>.RemoveTarget(object target)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/BitmapScaleHandler{TKey,TValue}.cs:135`.

- `target` (`object`): The target to remove.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call<TKey, TValue>(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue> receiver, global::System.Object @target, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.BitmapScaleHandler<TKey, TValue>> operationObserver)
    where TValue : global::System.IDisposable
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@RemoveTarget(@target)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
