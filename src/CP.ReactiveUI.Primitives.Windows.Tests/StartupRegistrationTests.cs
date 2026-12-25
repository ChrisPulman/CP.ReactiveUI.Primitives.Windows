// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Collections.Concurrent;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the registration of an application for the sign-in of the user.</summary>
public sealed class StartupRegistrationTests
{
    /// <summary>The name of the test entry.</summary>
    private const string EntryName = "Entry";

    /// <summary>The path of a program that need not exist.</summary>
    private const string ProgramPath = @"C:\Program Files\Contoso\Editor.exe";

    /// <summary>The number of characters of a registry key name that Windows does not accept.</summary>
    private const int TooLongKeyName = 256;

    /// <summary>The Windows error for a parameter that is not allowed.</summary>
    private const int InvalidParameter = 87;

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The content that Task Manager writes for an entry that is turned on.</summary>
    private static readonly byte[] TurnedOn = [2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

    /// <summary>The content that Task Manager writes for an entry that is turned off.</summary>
    private static readonly byte[] TurnedOff = [3, 0, 0, 0, 0xE0, 0x51, 0x6D, 0x3B, 0x2C, 0xD0, 0xDA, 1];

    /// <summary>The longest time to wait for a notification.</summary>
    private static readonly TimeSpan WaitTime = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the registration, a new command line and the removal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_NewAndChangedCommandLine_IsWrittenAsync()
    {
        using var keys = new TemporaryKeys();
        var registration = keys.CreateRegistration();
        await Assert.That(registration.Name).IsEqualTo(EntryName);
        await Assert.That(registration.GetCommandLine()).IsNull();
        registration.Unregister();

        registration.Register(ProgramPath);
        await Assert.That(registration.GetCommandLine()).IsEqualTo("\"C:\\Program Files\\Contoso\\Editor.exe\"");

        registration.Register(ProgramPath, "--open", "a b");
        registration.Register(ProgramPath, "--open", "a b");
        await Assert.That(registration.GetCommandLine()).IsEqualTo("\"C:\\Program Files\\Contoso\\Editor.exe\" --open \"a b\"");
        await Assert.That(registration.GetState()).IsEqualTo(StartupState.Enabled);

        registration.Register(@"C:\Editor.exe");
        await Assert.That(registration.GetCommandLine()).IsEqualTo("\"C:\\Editor.exe\"");

        registration.Unregister();
        registration.Unregister();
        await Assert.That(registration.GetCommandLine()).IsNull();
        await Assert.That(registration.GetState()).IsEqualTo(StartupState.NotRegistered);
    }

    /// <summary>Verifies the same command line is not written again, because Microsoft advises programs that start at sign-in not to write to the key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_SameCommandLine_IsNotWrittenAsync()
    {
        using var keys = new TemporaryKeys();
        var registration = keys.CreateRegistration();
        registration.Register(ProgramPath);
        using (keys.DenyAccess(RegistryRights.SetValue))
        {
            registration.Register(ProgramPath);
            await Assert.That(() => registration.Register(ProgramPath, "--new")).ThrowsExactly<NativeWin32Exception>();
        }
    }

    /// <summary>Verifies the choice of the user, which is read and never written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetState_EachChoice_IsReadAsync()
    {
        const byte OnAgain = 6;
        const byte OffAgain = 7;
        using var keys = new TemporaryKeys();
        var registration = keys.CreateRegistration();
        keys.WriteChoice(TurnedOff);
        await Assert.That(registration.GetState()).IsEqualTo(StartupState.NotRegistered);
        registration.Register(ProgramPath);

        foreach (var (content, expected) in new (object, StartupState)[]
        {
            (TurnedOn, StartupState.Enabled),
            (TurnedOff, StartupState.DisabledByUser),
            (new byte[] { OnAgain }, StartupState.Enabled),
            (new byte[] { OffAgain }, StartupState.DisabledByUser),
            (Array.Empty<byte>(), StartupState.Enabled),
            ("text", StartupState.Enabled),
        })
        {
            keys.WriteChoice(content);
            await Assert.That(registration.GetState()).IsEqualTo(expected);
        }

        registration.Unregister();
        registration.Register(ProgramPath);
        await Assert.That(keys.ReadChoice()).IsEqualTo("text");
    }

    /// <summary>Verifies wrong names, paths and command lines are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_WrongArguments_AreRefusedAsync()
    {
        using var keys = new TemporaryKeys();
        var registration = keys.CreateRegistration();
        foreach (var path in new[] { string.Empty, " ", "Editor.exe", "C:Editor.exe", @"\Editor.exe" })
        {
            await Assert.That(() => registration.Register(path)).ThrowsExactly<ArgumentException>();
        }

        const int QuotesAndSpace = 3;
        var longest = new string('a', StartupRegistration.MaxCommandLineLength - ProgramPath.Length - QuotesAndSpace);
        await Assert.That(() => registration.Register(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => registration.Register(ProgramPath, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => registration.Register(ProgramPath, "a", null!)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => registration.Register(ProgramPath, $"{longest}a")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => registration.Register("C:\\Editor\0.exe")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
        await Assert.That(() => registration.Register(ProgramPath, "--profile", "a\0b")).ThrowsExactly<ArgumentException>().WithParameterName("arguments");
        await Assert.That(registration.GetCommandLine()).IsNull();
        registration.Register(ProgramPath, longest);
        await Assert.That(registration.GetCommandLine()!.Length).IsEqualTo(StartupRegistration.MaxCommandLineLength);
        registration.Register(@"\\server\share\Editor.exe");

        await Assert.That(static () => StartupRegistration.ForCurrentUser(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => StartupRegistration.ForCurrentUser(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => StartupRegistration.ForCurrentUser(@"a\b")).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Verifies a key that Windows does not accept ends each operation with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Operations_WrongKey_ReportWindowsErrorAsync()
    {
        using var keys = new TemporaryKeys();
        var invalid = new string('x', TooLongKeyName);
        var registration = new StartupRegistration(EntryName, invalid, keys.Approved);
        Action[] operations = [() => registration.GetCommandLine(), () => registration.GetState(), () => registration.Register(ProgramPath), registration.Unregister];
        foreach (var operation in operations)
        {
            var failure = await Assert.That(operation).ThrowsExactly<NativeWin32Exception>();
            await Assert.That(failure!.NativeErrorCode).IsEqualTo(InvalidParameter);
        }

        var observer = new CoreInteropCoverageTests.RecordingObserver<StartupState>();
        using var subscription = new StartupRegistration(EntryName, keys.Run, invalid).ObserveState().Subscribe(observer);
        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidParameter);
    }

    /// <summary>Verifies a key that this process may not read or write is reported as a refused access. .NET has two exceptions for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Operations_RefusedAccess_ReportWindowsErrorAsync()
    {
        using var keys = new TemporaryKeys();
        var registration = keys.CreateRegistration();
        registration.Register(ProgramPath);
        using (keys.DenyAccess(RegistryRights.ReadKey | RegistryRights.SetValue))
        {
            Action[] operations = [() => registration.GetCommandLine(), () => registration.GetState(), () => registration.Register(ProgramPath), registration.Unregister];
            foreach (var operation in operations)
            {
                var failure = await Assert.That(operation).ThrowsExactly<NativeWin32Exception>();
                await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
            }

            var observer = new CoreInteropCoverageTests.RecordingObserver<StartupState>();
            using var subscription = registration.ObserveState().Subscribe(observer);
            await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(AccessDenied);
        }

        await Assert.That(registration.GetState()).IsEqualTo(StartupState.Enabled);
        await Assert.That(StartupRegistration.GetErrorCode(new UnauthorizedAccessException())).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies each different state is reported, also when the key of the choice does not exist first, and nothing creates it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveState_ReportsEachStateAsync()
    {
        using var keys = new TemporaryKeys();
        var registration = keys.CreateRegistration();
        using var states = new BlockingCollection<StartupState>();
        using (registration.ObserveState().Subscribe(states.Add))
        {
            await Assert.That(Take(states)).IsEqualTo(StartupState.NotRegistered);
            await Assert.That(keys.HasChoiceKey()).IsFalse();

            registration.Register(ProgramPath);
            await Assert.That(Take(states)).IsEqualTo(StartupState.Enabled);

            keys.WriteChoice(TurnedOff);
            await Assert.That(Take(states)).IsEqualTo(StartupState.DisabledByUser);

            keys.WriteChoice(TurnedOn);
            await Assert.That(Take(states)).IsEqualTo(StartupState.Enabled);

            registration.Unregister();
            await Assert.That(Take(states)).IsEqualTo(StartupState.NotRegistered);
        }

        await Assert.That(states.Count).IsEqualTo(0);
    }

    /// <summary>Verifies an observer that changes the entry gets the new state too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveState_ObserverChangesEntry_ReportsNewStateAsync()
    {
        using var keys = new TemporaryKeys();
        var registration = keys.CreateRegistration();
        registration.Register(ProgramPath);
        using var states = new BlockingCollection<StartupState>();
        using var subscription = registration.ObserveState().Subscribe(state =>
        {
            states.Add(state);
            registration.Unregister();
        });

        await Assert.That(Take(states)).IsEqualTo(StartupState.Enabled);
        await Assert.That(Take(states)).IsEqualTo(StartupState.NotRegistered);
    }

    /// <summary>Verifies the real key of the current user. The entry is removed at the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForCurrentUser_RealKey_IsUsedAsync()
    {
        var name = $"CP.ReactiveUI.Primitives.Windows.Tests.{Guid.NewGuid():N}";
        var registration = StartupRegistration.ForCurrentUser(name);
        try
        {
            registration.Register(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c", "exit");
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");

            await Assert.That(key?.GetValue(name)).IsEqualTo(registration.GetCommandLine());
            await Assert.That(registration.GetState()).IsEqualTo(StartupState.Enabled);
        }
        finally
        {
            registration.Unregister();
        }

        await Assert.That(registration.GetState()).IsEqualTo(StartupState.NotRegistered);
    }

    /// <summary>Waits for the next state.</summary>
    /// <param name="states">The states.</param>
    /// <returns>The state, or null when none arrived in time.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static StartupState? Take(BlockingCollection<StartupState> states) => states.TryTake(out var state, WaitTime) ? state : null;

    /// <summary>The keys of one test, which are deleted afterwards.</summary>
    private sealed class TemporaryKeys : IDisposable
    {
        /// <summary>The path of the parent key.</summary>
        private readonly string _path = $@"Software\CP.ReactiveUI.Primitives.Windows.Tests.{Guid.NewGuid():N}";

        /// <summary>Initializes a new instance of the <see cref="TemporaryKeys"/> class, which creates the parent key only.</summary>
        internal TemporaryKeys() => Registry.CurrentUser.CreateSubKey(_path).Dispose();

        /// <summary>Gets the path of the key with the command lines.</summary>
        internal string Run => $@"{_path}\Run";

        /// <summary>Gets the path of the key with the choice of the user.</summary>
        internal string Approved => $@"{_path}\StartupApproved\Run";

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_path, throwOnMissingSubKey: false);

        /// <summary>Creates a registration with these keys.</summary>
        /// <returns>The registration.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal StartupRegistration CreateRegistration() => new(EntryName, Run, Approved);

        /// <summary>Refuses this user access to the key with the command lines.</summary>
        /// <param name="rights">The refused rights.</param>
        /// <returns>An object that allows it again.</returns>
        internal IDisposable DenyAccess(RegistryRights rights)
        {
            using var identity = WindowsIdentity.GetCurrent();
            var rule = new RegistryAccessRule(identity.User!, rights, AccessControlType.Deny);
            var key = Registry.CurrentUser.OpenSubKey(Run, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions | RegistryRights.ReadPermissions)!;
            var security = key.GetAccessControl(AccessControlSections.Access);
            security.AddAccessRule(rule);
            key.SetAccessControl(security);
            return Scope.Create((Key: key, Security: security, Rule: rule), static access =>
            {
                _ = access.Security.RemoveAccessRule(access.Rule);
                access.Key.SetAccessControl(access.Security);
                access.Key.Dispose();
            });
        }

        /// <summary>Checks whether the key of the choice or its parent exists.</summary>
        /// <returns><see langword="true"/> when one exists.</returns>
        internal bool HasChoiceKey()
        {
            using var key = Registry.CurrentUser.OpenSubKey($@"{_path}\StartupApproved");
            return key is not null;
        }

        /// <summary>Writes the choice as Task Manager does.</summary>
        /// <param name="value">The value.</param>
        internal void WriteChoice(object value)
        {
            using var key = Registry.CurrentUser.CreateSubKey(Approved);
            key.SetValue(EntryName, value);
        }

        /// <summary>Reads the choice.</summary>
        /// <returns>The value.</returns>
        internal object? ReadChoice()
        {
            using var key = Registry.CurrentUser.OpenSubKey(Approved);
            return key?.GetValue(EntryName);
        }
    }
}
