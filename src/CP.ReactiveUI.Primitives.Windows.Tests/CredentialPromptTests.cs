// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the credential dialog. No test opens a dialog, because it would wait for a user.</summary>
public sealed class CredentialPromptTests
{
    /// <summary>The Windows error for a canceled dialog.</summary>
    private const int Cancelled = 1223;

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The Windows error for a wrong password.</summary>
    private const int LogonFailure = 1326;

    /// <summary>The flag CREDUIWIN_GENERIC.</summary>
    private const uint Generic = 0x1;

    /// <summary>The flags CREDUIWIN_GENERIC and CREDUIWIN_CHECKBOX.</summary>
    private const uint GenericWithSave = 0x3;

    /// <summary>The flag CREDUIWIN_IN_CRED_ONLY.</summary>
    private const uint InputOnly = 0x20;

    /// <summary>The user name.</summary>
    private const string User = "ada";

    /// <summary>The title.</summary>
    private const string Caption = "caption";

    /// <summary>The text above the fields.</summary>
    private const string Message = "message";

    /// <summary>The password.</summary>
    private const string Password = "p\u00e4ss word";

    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>Verifies the answer of the user is converted, and the packed password is cleared.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_Answer_IsConvertedAsync()
    {
        var api = new FakePromptApi { Fields = (User, "domain", Password), SelectsSave = true };
        var options = new CredentialPromptOptions { Caption = Caption, Message = Message, UserName = User, PreviousError = LogonFailure, ShowsSaveOption = true };
        var result = CredentialPrompt.Show(api, options, Two)!;

        await Assert.That(result.UserName).IsEqualTo(User);
        await Assert.That(result.DomainName).IsEqualTo("domain");
        await Assert.That(result.Password).IsEqualTo(Password);
        await Assert.That(result.IsSaveSelected).IsTrue();
        await Assert.That(api.Request).IsEqualTo(new(Caption, Message, LogonFailure, api.Packed));
        await Assert.That(api.Owner).IsEqualTo(Two);
        await Assert.That(api.Flags).IsEqualTo(GenericWithSave);
        await Assert.That(api.InitialSave).IsFalse();
        await Assert.That(api.Output[0]).IsEqualTo((byte)0);
    }

    /// <summary>Verifies a dialog without a name and without the check box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_MinimalOptions_HasNoSaveOptionAsync()
    {
        var api = new FakePromptApi { Fields = (User, string.Empty, Password), SelectsSave = true };
        var result = CredentialPrompt.Show(api, new() { IsSaveSelected = true }, 0)!;

        await Assert.That(result.DomainName).IsNull();
        await Assert.That(result.IsSaveSelected).IsFalse();
        await Assert.That(api.Flags).IsEqualTo(Generic);
        await Assert.That(api.InitialSave).IsTrue();
        await Assert.That(api.Request.Input.Length).IsEqualTo(0);
    }

    /// <summary>Verifies a canceled dialog gives null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_Canceled_ReturnsNullAsync() =>
        await Assert.That(CredentialPrompt.Show(new FakePromptApi { PromptError = Cancelled }, new(), 0)).IsNull();

    /// <summary>Verifies the failure of each function is reported, and that the packed password is cleared also then.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_Failures_AreReportedAsync()
    {
        var api = new FakePromptApi { UnpackError = AccessDenied };
        FakePromptApi[] failing = [new() { PackError = AccessDenied }, new() { PromptError = AccessDenied }, api];
        foreach (var prompt in failing)
        {
            var failure = await Assert.That(() => CredentialPrompt.Show(prompt, new() { UserName = User }, 0)).ThrowsExactly<Win32Exception>();
            await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
        }

        await Assert.That(api.Output[0]).IsEqualTo((byte)0);
        await Assert.That(static () => CredentialPrompt.Show(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => CredentialPrompt.Show(null!, IntPtr.Zero)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Verifies a packed credential can be read again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pack_Credential_CanBeUnpackedAsync()
    {
        await Assert.That(CredentialPromptNative.Pack(User, Password, out var packed)).IsEqualTo(0);
        await Assert.That(packed.Length).IsGreaterThan(0);
        await Assert.That(CredentialPromptNative.Unpack(packed, out var fields)).IsEqualTo(0);
        await Assert.That(fields.UserName).IsEqualTo(User);
        await Assert.That(fields.Domain).IsEqualTo(string.Empty);
        await Assert.That(fields.Password).IsEqualTo(Password);
        await Assert.That(new WindowsCredentialPromptApi().Pack(User, out packed)).IsEqualTo(0);
        await Assert.That(new WindowsCredentialPromptApi().Unpack(packed, out fields)).IsEqualTo(0);
        await Assert.That(fields.Password).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies bytes that are no credential are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unpack_InvalidBytes_ReturnsErrorAsync()
    {
        await Assert.That(CredentialPromptNative.Unpack([One, Two, Three], out var fields)).IsNotEqualTo(0);
        await Assert.That(fields.UserName).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies Windows rejects a dialog that has only given credentials but gets none, so no dialog opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Prompt_InputOnlyWithoutInput_ReturnsErrorAsync()
    {
        var prompt = Task.Run(
            static () =>
            {
                var isSaveSelected = true;
                var request = new CredentialPromptRequest(Caption, Message, 0, []);
                var error = new WindowsCredentialPromptApi().Prompt(0, request, InputOnly, ref isSaveSelected, out var output);
                return (error, isSaveSelected, output.Length);
            });
        var (error, isSaveSelected, length) = await TaskTimeout.WithinAsync(prompt, Timeout);
        await Assert.That(error).IsNotEqualTo(0);
        await Assert.That(isSaveSelected).IsTrue();
        await Assert.That(length).IsEqualTo(0);
    }

    /// <summary>Verifies the native memory is copied, cleared and freed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Take_NativeMemory_IsCopiedAsync()
    {
        await Assert.That(TakeCopy([One, Two, Three]).Length).IsEqualTo(Three);
        await Assert.That(TakeCopy([Four])[0]).IsEqualTo((byte)Four);
    }

    /// <summary>Lets the wrapper take bytes from COM task memory.</summary>
    /// <param name="value">The bytes.</param>
    /// <returns>The copy.</returns>
    private static unsafe byte[] TakeCopy(byte[] value)
    {
        var address = Marshal.AllocCoTaskMem(value.Length);
        Marshal.Copy(value, 0, address, value.Length);
        return CredentialPromptNative.Take((void*)address, (uint)value.Length);
    }

    /// <summary>Answers without a dialog.</summary>
    private sealed class FakePromptApi : ICredentialPromptApi
    {
        /// <summary>Gets the credentials of the user.</summary>
        internal (string UserName, string Domain, string Password) Fields { get; init; }

        /// <summary>Gets a value indicating whether the user selects the check box.</summary>
        internal bool SelectsSave { get; init; }

        /// <summary>Gets the error of the function that packs.</summary>
        internal int PackError { get; init; }

        /// <summary>Gets the error of the dialog.</summary>
        internal int PromptError { get; init; }

        /// <summary>Gets the error of the function that unpacks.</summary>
        internal int UnpackError { get; init; }

        /// <summary>Gets the received owner window.</summary>
        internal nint Owner { get; private set; }

        /// <summary>Gets the received content.</summary>
        internal CredentialPromptRequest Request { get; private set; }

        /// <summary>Gets the received flags.</summary>
        internal uint Flags { get; private set; }

        /// <summary>Gets a value indicating whether the check box was selected at the start.</summary>
        internal bool InitialSave { get; private set; }

        /// <summary>Gets the packed user name.</summary>
        internal byte[] Packed { get; } = [Two];

        /// <summary>Gets the packed answer.</summary>
        internal byte[] Output { get; } = [One];

        /// <inheritdoc />
        public int Prompt(nint owner, in CredentialPromptRequest request, uint flags, ref bool isSaveSelected, out byte[] output)
        {
            Owner = owner;
            Request = request;
            Flags = flags;
            InitialSave = isSaveSelected;
            isSaveSelected = SelectsSave;
            output = Output;
            return PromptError;
        }

        /// <inheritdoc />
        public int Pack(string userName, out byte[] packed)
        {
            packed = Packed;
            return PackError;
        }

        /// <inheritdoc />
        public int Unpack(byte[] packed, out (string UserName, string Domain, string Password) fields)
        {
            fields = Fields;
            return UnpackError;
        }
    }
}
