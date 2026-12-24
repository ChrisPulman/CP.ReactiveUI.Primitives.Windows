// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the shutdown privilege and the native power signatures without ending the session.</summary>
public sealed class ShutdownPrivilegeTests
{
    /// <summary>The fixture token handle.</summary>
    private const int TokenHandle = 0x77;

    /// <summary>The fixture privilege identifier, which needs more than 32 bits.</summary>
    private const long PrivilegeIdentifier = 0x1_0000_0013L;

    /// <summary>The SE_PRIVILEGE_ENABLED attribute.</summary>
    private const uint EnabledAttribute = 2;

    /// <summary>The ERROR_NOT_ALL_ASSIGNED result for an account that does not hold the privilege.</summary>
    private const int NotAllAssigned = 1300;

    /// <summary>The size of a TOKEN_PRIVILEGES structure with one privilege.</summary>
    private const int NativePrivilegeSize = 16;

    /// <summary>The number of flags of the native suspend call.</summary>
    private const int SuspendParameterCount = 3;

    /// <summary>Verifies the documented calls run in order and the token is closed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Enable_HeldPrivilege_EnablesAndClosesTokenAsync()
    {
        var api = new FakeTokenApi();
        await Assert.That(ShutdownPrivilege.Enable(api)).IsTrue();
        await Assert.That(api.Name).IsEqualTo("SeShutdownPrivilege");
        await Assert.That(api.Privilege).IsEqualTo(new(1, PrivilegeIdentifier, EnabledAttribute));
        await Assert.That(api.AdjustedToken).IsEqualTo(new(TokenHandle));
        await Assert.That(api.ClosedToken).IsEqualTo(new(TokenHandle));
    }

    /// <summary>Verifies a token that does not open is not used or closed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Enable_TokenDenied_ReturnsFalseAsync()
    {
        var api = new FakeTokenApi { DenyToken = true };
        await Assert.That(ShutdownPrivilege.Enable(api)).IsFalse();
        await Assert.That(api.Name).IsNull();
        await Assert.That(api.ClosedToken).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Verifies an unknown privilege leaves the token unchanged and closes it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Enable_UnknownPrivilege_ReturnsFalseAsync()
    {
        var api = new FakeTokenApi { HidePrivilege = true };
        await Assert.That(ShutdownPrivilege.Enable(api)).IsFalse();
        await Assert.That(api.AdjustedToken).IsEqualTo(IntPtr.Zero);
        await Assert.That(api.ClosedToken).IsEqualTo(new(TokenHandle));
    }

    /// <summary>Verifies an account without the privilege is reported, although the native call succeeds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Enable_PrivilegeNotHeld_ReturnsFalseAsync()
    {
        var api = new FakeTokenApi { AdjustResult = NotAllAssigned };
        await Assert.That(ShutdownPrivilege.Enable(api)).IsFalse();
        await Assert.That(api.ClosedToken).IsEqualTo(new(TokenHandle));
    }

    /// <summary>Verifies the privilege structure has the packed native layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TokenPrivilege_Layout_MatchesWindowsAsync() =>
        await Assert.That(Marshal.SizeOf<TokenPrivilege>()).IsEqualTo(NativePrivilegeSize);

    /// <summary>Verifies a shutdown and a restart enable the privilege first, and that a failure does not hide the Windows result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownAndRestart_EnablePrivilegeFirstAsync()
    {
        var calls = new List<string>();
        using var scope = PowerManagementApi.OverrideOperationsForTesting(
            static (_, _, _) => true,
            (flags, _) =>
            {
                calls.Add(flags.ToString());
                return false;
            },
            () =>
            {
                calls.Add("privilege");
                return false;
            });

        await Assert.That(PowerManagementApi.Shutdown()).IsFalse();
        await Assert.That(PowerManagementApi.Restart()).IsFalse();
        await Assert.That(PowerManagementApi.LogOff()).IsFalse();
        await Assert.That(PowerManagementApi.EnableShutdownPrivilege()).IsFalse();
        await Assert.That(string.Join(",", calls)).IsEqualTo(
            $"privilege,{ExitWindowsFlags.EWX_SHUTDOWN},privilege,{ExitWindowsFlags.EWX_REBOOT},{ExitWindowsFlags.None},privilege");
    }

    /// <summary>Verifies sleep and hibernation enable the privilege first, and that a failure does not hide the Windows result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SleepAndHibernate_EnablePrivilegeFirstAsync()
    {
        var calls = new List<string>();
        using var scope = PowerManagementApi.OverrideOperationsForTesting(
            (hibernate, _, _) =>
            {
                calls.Add(hibernate ? "hibernate" : "sleep");
                return false;
            },
            static (_, _) => true,
            () =>
            {
                calls.Add("privilege");
                return false;
            });

        await Assert.That(PowerManagementApi.Sleep()).IsFalse();
        await Assert.That(PowerManagementApi.Hibernate()).IsFalse();
        await Assert.That(string.Join(",", calls)).IsEqualTo("privilege,sleep,privilege,hibernate");
    }

    /// <summary>Verifies Windows enables the privilege for an account that may shut the computer down.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnableShutdownPrivilege_CurrentProcess_SucceedsAsync() =>
        await Assert.That(PowerManagementApi.EnableShutdownPrivilege()).IsTrue();

    /// <summary>Verifies the suspend call uses the one-byte BOOLEAN type, whose upper return bytes are undefined.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetSuspendState_NativeSignature_UsesByteBooleansAsync()
    {
        Func<bool, bool, bool, bool> call = PowerManagementApi.NativeMethods.SetSuspendState;
        var method = call.Method;

        await Assert.That(method.ReturnParameter.GetCustomAttribute<MarshalAsAttribute>()!.Value).IsEqualTo(UnmanagedType.U1);
        await Assert.That(method.GetParameters().Length).IsEqualTo(SuspendParameterCount);
        foreach (var parameter in method.GetParameters())
        {
            await Assert.That(parameter.GetCustomAttribute<MarshalAsAttribute>()!.Value).IsEqualTo(UnmanagedType.U1);
        }
    }

    /// <summary>Records token calls and returns configured results.</summary>
    private sealed class FakeTokenApi : IPrivilegeTokenApi
    {
        /// <summary>Gets a value indicating whether the token does not open.</summary>
        internal bool DenyToken { get; init; }

        /// <summary>Gets a value indicating whether the privilege is unknown.</summary>
        internal bool HidePrivilege { get; init; }

        /// <summary>Gets the result of the privilege change.</summary>
        internal int AdjustResult { get; init; }

        /// <summary>Gets the requested privilege name.</summary>
        internal string? Name { get; private set; }

        /// <summary>Gets the requested privilege state.</summary>
        internal TokenPrivilege Privilege { get; private set; }

        /// <summary>Gets the changed token.</summary>
        internal IntPtr AdjustedToken { get; private set; }

        /// <summary>Gets the closed token.</summary>
        internal IntPtr ClosedToken { get; private set; }

        /// <inheritdoc />
        public bool TryOpenToken(out IntPtr token)
        {
            token = new(TokenHandle);
            return !DenyToken;
        }

        /// <inheritdoc />
        public bool TryFindPrivilege(string name, out long identifier)
        {
            Name = name;
            identifier = PrivilegeIdentifier;
            return !HidePrivilege;
        }

        /// <inheritdoc />
        public int Adjust(IntPtr token, in TokenPrivilege privilege)
        {
            AdjustedToken = token;
            Privilege = privilege;
            return AdjustResult;
        }

        /// <inheritdoc />
        public void Close(IntPtr token) => ClosedToken = token;
    }
}
