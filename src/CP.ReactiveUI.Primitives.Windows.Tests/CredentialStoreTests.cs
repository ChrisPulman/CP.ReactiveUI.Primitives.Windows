// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Text;
using CP.ReactiveUI.Primitives.Windows.Native;
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the credentials of the user. The real credentials have unique names, and every test removes its own.</summary>
public sealed class CredentialStoreTests
{
    /// <summary>The name of the fake credential.</summary>
    private const string Target = "fixture";

    /// <summary>The user name of the credentials.</summary>
    private const string User = "user";

    /// <summary>The password of the credentials.</summary>
    private const string Password = "p\u00e4ssword";

    /// <summary>The comment of the credentials.</summary>
    private const string Comment = "comment";

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The Windows error for a missing credential.</summary>
    private const int NotFound = 1168;

    /// <summary>One byte more than Windows accepts for a secret.</summary>
    private const int TooManyBytes = 2561;

    /// <summary>The CRED_PERSIST value for a credential of this computer.</summary>
    private const uint LocalMachine = 2;

    /// <summary>Verifies a stored credential can be read, listed and deleted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_Credential_RoundTripsAsync()
    {
        var target = CreateTarget();
        try
        {
            CredentialStore.Write(new(target, User, Password) { Comment = Comment, Persistence = CredentialPersistence.Session });
            var read = CredentialStore.Read(target.ToUpperInvariant());
            var listed = CredentialStore.GetCredentials($"{target}*");

            await Assert.That(read).IsNotNull();
            await Assert.That(read!.TargetName).IsEqualTo(target);
            await Assert.That(read.UserName).IsEqualTo(User);
            await Assert.That(read.Comment).IsEqualTo(Comment);
            await Assert.That(read.GetPassword()).IsEqualTo(Password);
            await Assert.That(read.Kind).IsEqualTo(CredentialKind.Generic);
            await Assert.That(read.Persistence).IsEqualTo(CredentialPersistence.Session);
            await Assert.That(read.LastWritten).IsNotNull();
            await Assert.That(listed.Count).IsEqualTo(One);
            await Assert.That(listed[0].GetPassword()).IsEqualTo(Password);
            await Assert.That(Contains(CredentialStore.GetCredentials(), target)).IsTrue();
        }
        finally
        {
            await Assert.That(CredentialStore.Delete(target)).IsTrue();
        }

        await Assert.That(CredentialStore.Read(target)).IsNull();
        await Assert.That(CredentialStore.Delete(target)).IsFalse();
    }

    /// <summary>Verifies a credential without the optional values, and that writing replaces the credential with the same name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_SecondWrite_ReplacesCredentialAsync()
    {
        var target = CreateTarget();
        try
        {
            CredentialStore.Write(new(target, null, (byte[])[]) { Persistence = CredentialPersistence.Session });
            var first = CredentialStore.Read(target, CredentialKind.Generic);
            CredentialStore.Write(new(target, User, Password) { Comment = Comment, Persistence = CredentialPersistence.Session });
            var second = CredentialStore.Read(target, CredentialKind.Generic);

            await Assert.That(first).IsNotNull();
            await Assert.That(string.IsNullOrEmpty(first!.UserName)).IsTrue();
            await Assert.That(string.IsNullOrEmpty(first.Comment)).IsTrue();
            await Assert.That(first.GetSecret().Length).IsEqualTo(0);
            await Assert.That(second!.UserName).IsEqualTo(User);
            await Assert.That(second.Comment).IsEqualTo(Comment);
            await Assert.That(second.GetPassword()).IsEqualTo(Password);
        }
        finally
        {
            await Assert.That(CredentialStore.Delete(target, CredentialKind.Generic)).IsTrue();
        }
    }

    /// <summary>Verifies a name that does not exist gives no credential.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_MissingCredential_IsEmptyAsync()
    {
        var target = CreateTarget();

        await Assert.That(CredentialStore.Read(target)).IsNull();
        await Assert.That(CredentialStore.GetCredentials($"{target}*").Count).IsEqualTo(0);
        await Assert.That(CredentialStore.Delete(target)).IsFalse();
    }

    /// <summary>Verifies Windows rejects a secret that is too long.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_TooLongSecret_ReportsErrorAsync()
    {
        var target = CreateTarget();
        try
        {
            var credential = new StoredCredential(target, User, new byte[TooManyBytes]) { Persistence = CredentialPersistence.Session };
            await Assert.That(() => CredentialStore.Write(credential)).ThrowsExactly<Win32Exception>();
        }
        finally
        {
            _ = CredentialStore.Delete(target);
        }
    }

    /// <summary>Verifies every other error of Windows is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_OtherErrors_AreReportedAsync()
    {
        var api = new FakeApi { Error = AccessDenied };

        await Assert.That(() => CredentialStore.Write(api, new(Target, User, Password))).ThrowsExactly<Win32Exception>();
        await Assert.That(() => CredentialStore.Read(api, Target, CredentialKind.Generic)).ThrowsExactly<Win32Exception>();
        await Assert.That(() => CredentialStore.ReadAll(api, null)).ThrowsExactly<Win32Exception>();
        await Assert.That(() => CredentialStore.Delete(api, Target, CredentialKind.Generic)).ThrowsExactly<Win32Exception>();
    }

    /// <summary>Verifies a missing credential is an error for a write, and an expected result for the other calls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_NotFound_IsAnErrorOnlyForWriteAsync()
    {
        var api = new FakeApi { Error = NotFound };

        var failure = await Assert.That(() => CredentialStore.Write(api, new(Target, User, Password))).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(NotFound);
        await Assert.That(CredentialStore.Read(api, Target, CredentialKind.Generic)).IsNull();
        await Assert.That(CredentialStore.ReadAll(api, Target).Length).IsEqualTo(0);
        await Assert.That(CredentialStore.Delete(api, Target, CredentialKind.Generic)).IsFalse();
    }

    /// <summary>Verifies the write passes every field, and clears its copy of the secret, also after a failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_Credential_ClearsItsCopyAsync()
    {
        var api = new FakeApi();
        var credential = new StoredCredential(Target, User, Password) { Comment = Comment, Kind = CredentialKind.DomainPassword };
        CredentialStore.Write(api, credential);

        await Assert.That(api.Written.TargetName).IsEqualTo(Target);
        await Assert.That(api.Written.UserName).IsEqualTo(User);
        await Assert.That(api.Written.Comment).IsEqualTo(Comment);
        await Assert.That(api.Written.Type).IsEqualTo((uint)CredentialKind.DomainPassword);
        await Assert.That(api.Written.Persist).IsEqualTo(LocalMachine);
        await Assert.That(api.WrittenSecret).IsEqualTo(Password);
        await Assert.That(Array.TrueForAll(api.Written.Secret, static value => value == 0)).IsTrue();
        await Assert.That(credential.GetPassword()).IsEqualTo(Password);

        api.Error = AccessDenied;
        await Assert.That(() => CredentialStore.Write(api, credential)).ThrowsExactly<Win32Exception>();
        await Assert.That(Array.TrueForAll(api.Written.Secret, static value => value == 0)).IsTrue();
    }

    /// <summary>Verifies a domain password without its secret, a missing time, and that a caller cannot change the kept secret.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_NativeFields_AreConvertedAsync()
    {
        var secret = Encoding.Unicode.GetBytes(Password);
        var api = new FakeApi
        {
            Stored =
            [
                new((uint)CredentialKind.DomainPassword, Target, null, 0, [], (uint)CredentialPersistence.Enterprise, User),
                new((uint)CredentialKind.Generic, Target, Comment, One, secret, (uint)CredentialPersistence.LocalMachine, null),
            ],
        };
        var domain = CredentialStore.Read(api, Target, CredentialKind.DomainPassword);
        var all = CredentialStore.ReadAll(api, null);

        await Assert.That(domain!.Kind).IsEqualTo(CredentialKind.DomainPassword);
        await Assert.That(domain.Persistence).IsEqualTo(CredentialPersistence.Enterprise);
        await Assert.That(domain.GetSecret().Length).IsEqualTo(0);
        await Assert.That(domain.LastWritten).IsNull();
        await Assert.That(all.Length).IsEqualTo(Two);
        await Assert.That(all[1].GetPassword()).IsEqualTo(Password);
        await Assert.That(all[1].LastWritten).IsEqualTo(DateTimeOffset.FromFileTime(One));
        await Assert.That(all[1].GetSecret()).IsNotSameReferenceAs(secret);
    }

    /// <summary>Verifies a credential of another program is listed, also when its name is one that this library does not accept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadAll_ForeignName_IsListedAsync()
    {
        var api = new FakeApi { Stored = [new((uint)CredentialKind.Generic, " ", null, 0, [], LocalMachine, null)] };
        var all = CredentialStore.ReadAll(api, null);

        await Assert.That(all.Length).IsEqualTo(One);
        await Assert.That(all[0].TargetName).IsEqualTo(" ");
    }

    /// <summary>Verifies a secret is copied out of the memory of Windows, and that this memory is cleared.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeSecret_Move_ClearsTheSourceAsync()
    {
        byte[] source = [One, Two, Three];
        await Assert.That(NativeSecret.Move(source)).IsEquivalentTo([(byte)One, (byte)Two, (byte)Three], CollectionOrdering.Matching);
        await Assert.That(source).IsEquivalentTo(new byte[Three], CollectionOrdering.Matching);
        await Assert.That(NativeSecret.Move(default).Length).IsEqualTo(0);
    }

    /// <summary>Verifies a credential copies its secret and never shows it as text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Credential_Secret_IsCopiedAndHiddenAsync()
    {
        byte[] secret = [One, Two];
        var credential = new StoredCredential(Target, User, secret);
        secret[0] = Three;
        credential.GetSecret()[0] = Four;

        await Assert.That(credential.GetSecret()).IsEquivalentTo([(byte)One, (byte)Two], CollectionOrdering.Matching);
        await Assert.That(credential.ToString()).IsEqualTo(Target);
        await Assert.That(credential.LastWritten).IsNull();
    }

    /// <summary>Verifies invalid arguments are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arguments_Invalid_AreRejectedAsync()
    {
        await Assert.That(static () => new StoredCredential(null!, User, Password)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new StoredCredential(" ", User, Password)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new StoredCredential(null!, User, new byte[One])).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new StoredCredential(string.Empty, User, new byte[One])).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new StoredCredential(Target, User, (string)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new StoredCredential(Target, User, (byte[])null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => CredentialStore.Write(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => CredentialStore.Read(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => CredentialStore.Delete(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => CredentialStore.GetCredentials(" ")).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Creates a name that no other credential has.</summary>
    /// <returns>The name.</returns>
    private static string CreateTarget() => $"CP.ReactiveUI.Primitives.Windows.Tests/{Guid.NewGuid():N}";

    /// <summary>Determines whether a list contains a name.</summary>
    /// <param name="credentials">The list.</param>
    /// <param name="target">The name.</param>
    /// <returns>Whether the name is in the list.</returns>
    private static bool Contains(IReadOnlyList<StoredCredential> credentials, string target)
    {
        foreach (var credential in credentials)
        {
            if (credential.TargetName == target)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Keeps credentials without Windows.</summary>
    private sealed class FakeApi : ICredentialApi
    {
        /// <summary>Gets or sets the error of every call.</summary>
        internal int Error { get; set; }

        /// <summary>Gets the stored credentials.</summary>
        internal CredentialData[] Stored { get; init; } = [];

        /// <summary>Gets the last written credential.</summary>
        internal CredentialData Written { get; private set; }

        /// <summary>Gets the secret that the last write received.</summary>
        internal string? WrittenSecret { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Delete(string targetName, uint type) => Error;

        /// <inheritdoc />
        public int Enumerate(string? filter, out CredentialData[] credentials)
        {
            credentials = Stored;
            return Error;
        }

        /// <inheritdoc />
        public int Read(string targetName, uint type, out CredentialData credential)
        {
            credential = Array.Find(Stored, stored => stored.TargetName == targetName && stored.Type == type);
            return Error;
        }

        /// <inheritdoc />
        public int Write(in CredentialData credential)
        {
            Written = credential;
            WrittenSecret = Encoding.Unicode.GetString(credential.Secret);
            return Error;
        }
    }
}
