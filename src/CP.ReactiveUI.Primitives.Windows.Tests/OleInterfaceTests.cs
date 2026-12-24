// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETFRAMEWORK
using System.Runtime.InteropServices.Marshalling;
#endif
using CP.ReactiveUI.Primitives.Windows.Interop.Com;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the native layout of the OLE interfaces through their function tables.</summary>
#if NETFRAMEWORK
public sealed class OleInterfaceTests
#else
public sealed partial class OleInterfaceTests
#endif
{
    /// <summary>Defines the slot of the first method after the IUnknown methods.</summary>
    private const int FirstMethodSlot = 3;

    /// <summary>Defines a synthetic command identifier.</summary>
    private const int CommandId = 40;

    /// <summary>Defines synthetic command options.</summary>
    private const int CommandOptions = 2;

    /// <summary>Defines a synthetic pointer argument.</summary>
    private const int FirstPointer = 0x1111;

    /// <summary>Defines another synthetic pointer argument.</summary>
    private const int SecondPointer = 0x2222;

    /// <summary>Defines a synthetic window handle.</summary>
    private const int WindowHandle = 0x3333;

    /// <summary>Defines a command group.</summary>
    private static readonly Guid CommandGroup = new("F38BC242-B950-11D1-8918-00C04FC2C836");

    /// <summary>Verifies native callers of the command target reach the managed methods with every argument in place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task CommandTarget_BuiltInCom_ReceivesNativeArgumentsAsync() =>
        VerifyCommandTargetAsync(Marshal.GetIUnknownForObject);

    /// <summary>Verifies native callers of the window interface reach the managed methods.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task OleWindow_BuiltInCom_ReceivesNativeArgumentsAsync() =>
        VerifyWindowAsync(Marshal.GetIUnknownForObject);

#if !NETFRAMEWORK
    /// <summary>Verifies the command target works without the COM support built into the runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task CommandTarget_GeneratedCom_ReceivesNativeArgumentsAsync() =>
        VerifyCommandTargetAsync(GetGeneratedUnknown);

    /// <summary>Verifies the window interface works without the COM support built into the runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task OleWindow_GeneratedCom_ReceivesNativeArgumentsAsync() =>
        VerifyWindowAsync(GetGeneratedUnknown);

    /// <summary>Verifies managed callers of a wrapped native object pass their arguments in place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WrappedObjects_GeneratedCom_PassManagedArgumentsAsync()
    {
        CommandTarget target = new();
        OleWindow window = new();
        var wrappedTarget = (IOleCommandTarget)Wrap(target);
        var wrappedWindow = (IOleWindow)Wrap(window);

        await Assert.That(wrappedTarget.QueryStatus(IntPtr.Zero, One, new(FirstPointer), new(SecondPointer))).IsEqualTo(CommandTarget.QueryResult);
        await Assert.That(target.Group).IsNull();
        await Assert.That(target.Arguments).IsEqualTo($"{One},{FirstPointer},{SecondPointer}");
        wrappedWindow.GetWindow(out var handle);
        wrappedWindow.ContextSensitiveHelp(enterMode: true);
        await Assert.That(handle).IsEqualTo(new(WindowHandle));
        await Assert.That(window.IsHelpMode).IsTrue();
    }

    /// <summary>Gets a source-generated COM pointer of a managed object.</summary>
    /// <param name="instance">The managed object.</param>
    /// <returns>The COM pointer, which the caller releases.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IntPtr GetGeneratedUnknown(object instance) =>
        new StrategyBasedComWrappers().GetOrCreateComInterfaceForObject(instance, CreateComInterfaceFlags.None);

    /// <summary>Wraps a managed object as if a native component had created it.</summary>
    /// <param name="instance">The managed object.</param>
    /// <returns>The COM wrapper.</returns>
    private static object Wrap(object instance)
    {
        var unknown = GetGeneratedUnknown(instance);
        try
        {
            return new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.UniqueInstance);
        }
        finally
        {
            _ = Marshal.Release(unknown);
        }
    }

#endif
    /// <summary>Calls both command methods natively, with and without a command group.</summary>
    /// <param name="getUnknown">Gets the COM pointer of a managed object.</param>
    /// <returns>A task representing the asynchronous verification.</returns>
    private static async Task VerifyCommandTargetAsync(Func<object, IntPtr> getUnknown)
    {
        CommandTarget target = new();
        var pointer = QueryInterface(getUnknown(target), new("B722BCCB-4E68-101B-A2BC-00AA00404770"));
        try
        {
            await Assert.That(CallQueryStatus(pointer, group: null)).IsEqualTo(CommandTarget.QueryResult);
            await Assert.That(target.Group).IsNull();
            await Assert.That(target.Arguments).IsEqualTo($"{One},{FirstPointer},{SecondPointer}");

            await Assert.That(CallQueryStatus(pointer, CommandGroup)).IsEqualTo(CommandTarget.QueryResult);
            await Assert.That(target.Group).IsEqualTo(CommandGroup);

            await Assert.That(CallExec(pointer, group: null)).IsEqualTo(CommandTarget.ExecResult);
            await Assert.That(target.Group).IsNull();
            await Assert.That(target.Arguments).IsEqualTo($"{CommandId},{CommandOptions},{FirstPointer},{SecondPointer}");

            await Assert.That(CallExec(pointer, CommandGroup)).IsEqualTo(CommandTarget.ExecResult);
            await Assert.That(target.Group).IsEqualTo(CommandGroup);
        }
        finally
        {
            _ = Marshal.Release(pointer);
        }
    }

    /// <summary>Calls both window methods natively.</summary>
    /// <param name="getUnknown">Gets the COM pointer of a managed object.</param>
    /// <returns>A task representing the asynchronous verification.</returns>
    private static async Task VerifyWindowAsync(Func<object, IntPtr> getUnknown)
    {
        OleWindow window = new();
        var pointer = QueryInterface(getUnknown(window), new("00000114-0000-0000-C000-000000000046"));
        try
        {
            await Assert.That(CallGetWindow(pointer)).IsEqualTo(new(WindowHandle));
            await Assert.That(CallContextSensitiveHelp(pointer, One)).IsEqualTo(0);
            await Assert.That(window.IsHelpMode).IsTrue();
            await Assert.That(CallContextSensitiveHelp(pointer, 0)).IsEqualTo(0);
            await Assert.That(window.IsHelpMode).IsFalse();
        }
        finally
        {
            _ = Marshal.Release(pointer);
        }
    }

    /// <summary>Exchanges a COM pointer for one of its interfaces.</summary>
    /// <param name="unknown">The COM pointer, which is released.</param>
    /// <param name="interfaceIdentifier">The interface identifier.</param>
    /// <returns>The interface pointer, which the caller releases.</returns>
    private static unsafe IntPtr QueryInterface(IntPtr unknown, Guid interfaceIdentifier)
    {
        try
        {
            IntPtr pointer;
            var method = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)(*(void***)unknown)[0];
            Marshal.ThrowExceptionForHR(method(unknown, &interfaceIdentifier, &pointer));
            return pointer;
        }
        finally
        {
            _ = Marshal.Release(unknown);
        }
    }

    /// <summary>Calls the native QueryStatus slot.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <param name="group">The command group, or null for a null pointer.</param>
    /// <returns>The result code.</returns>
    private static unsafe int CallQueryStatus(IntPtr pointer, Guid? group)
    {
        var value = group.GetValueOrDefault();
        var method = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, uint, IntPtr, IntPtr, int>)(*(void***)pointer)[FirstMethodSlot];
        return method(pointer, group.HasValue ? &value : null, 1U, new(FirstPointer), new(SecondPointer));
    }

    /// <summary>Calls the native Exec slot.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <param name="group">The command group, or null for a null pointer.</param>
    /// <returns>The result code.</returns>
    private static unsafe int CallExec(IntPtr pointer, Guid? group)
    {
        var value = group.GetValueOrDefault();
        var method = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, uint, uint, IntPtr, IntPtr, int>)(*(void***)pointer)[FirstMethodSlot + 1];
        return method(pointer, group.HasValue ? &value : null, CommandId, CommandOptions, new(FirstPointer), new(SecondPointer));
    }

    /// <summary>Calls the native GetWindow slot.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <returns>The window handle.</returns>
    private static unsafe IntPtr CallGetWindow(IntPtr pointer)
    {
        IntPtr handle;
        var method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)(*(void***)pointer)[FirstMethodSlot];
        Marshal.ThrowExceptionForHR(method(pointer, &handle));
        return handle;
    }

    /// <summary>Calls the native ContextSensitiveHelp slot.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <param name="enterMode">The native Boolean value.</param>
    /// <returns>The result code.</returns>
    private static unsafe int CallContextSensitiveHelp(IntPtr pointer, int enterMode)
    {
        var method = (delegate* unmanaged[Stdcall]<IntPtr, int, int>)(*(void***)pointer)[FirstMethodSlot + 1];
        return method(pointer, enterMode);
    }

    /// <summary>Records the arguments of command calls.</summary>
#if NETFRAMEWORK
    [ComVisible(true)]
    private sealed class CommandTarget : IOleCommandTarget
#else
    [GeneratedComClass]
    [ComVisible(true)]
    private sealed partial class CommandTarget : IOleCommandTarget
#endif
    {
        /// <summary>Defines the result of a status query.</summary>
        public const int QueryResult = 11;

        /// <summary>Defines the result of a command.</summary>
        public const int ExecResult = 12;

        /// <summary>Gets the last command group, or null for the standard group.</summary>
        public Guid? Group { get; private set; }

        /// <summary>Gets the last arguments after the command group.</summary>
        public string Arguments { get; private set; }

        /// <inheritdoc/>
        public int QueryStatus(IntPtr commandGroup, int commandCount, IntPtr commands, IntPtr commandText)
        {
            Group = ReadGroup(commandGroup);
            Arguments = $"{commandCount},{commands},{commandText}";
            return QueryResult;
        }

        /// <inheritdoc/>
        public int Exec(IntPtr commandGroup, int commandId, int commandOptions, IntPtr input, IntPtr output)
        {
            Group = ReadGroup(commandGroup);
            Arguments = $"{commandId},{commandOptions},{input},{output}";
            return ExecResult;
        }

        /// <summary>Reads a command group.</summary>
        /// <param name="commandGroup">The pointer to the command group.</param>
        /// <returns>The command group, or null.</returns>
        private static Guid? ReadGroup(IntPtr commandGroup) =>
            commandGroup == IntPtr.Zero ? null : Marshal.PtrToStructure<Guid>(commandGroup);
    }

    /// <summary>Records window calls.</summary>
#if NETFRAMEWORK
    [ComVisible(true)]
    private sealed class OleWindow : IOleWindow
#else
    [GeneratedComClass]
    [ComVisible(true)]
    private sealed partial class OleWindow : IOleWindow
#endif
    {
        /// <summary>Gets a value indicating whether help mode is active.</summary>
        public bool IsHelpMode { get; private set; }

        /// <inheritdoc/>
        public void GetWindow(out IntPtr windowHandle) => windowHandle = new(WindowHandle);

        /// <inheritdoc/>
        public void ContextSensitiveHelp(bool enterMode) => IsHelpMode = enterMode;
    }
}
