// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Security;
using Microsoft.Win32;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how uninstall entries are located, converted, and skipped.</summary>
public sealed class InstalledSoftwareRegistryTests
{
    /// <summary>The fixture entry name.</summary>
    private const string Entry = "entry";

    /// <summary>The fixture number, which fits every numeric property.</summary>
    private const int Number = 1033;

    /// <summary>The fixture number as text.</summary>
    private const string NumberText = "1033";

    /// <summary>A number that only fits a 64-bit property.</summary>
    private const long LargeNumber = 5_000_000_000L;

    /// <summary>The software details properties that hold text.</summary>
    private static readonly string[] TextNames =
    [
        nameof(SoftwareDetails.AuthorizedCDFPrefix),
        nameof(SoftwareDetails.Contact),
        nameof(SoftwareDetails.Comments),
        nameof(SoftwareDetails.DisplayName),
        nameof(SoftwareDetails.DisplayVersion),
        nameof(SoftwareDetails.HelpLink),
        nameof(SoftwareDetails.HelpTelephone),
        nameof(SoftwareDetails.InstallDate),
        nameof(SoftwareDetails.InstallLocation),
        nameof(SoftwareDetails.InstallSource),
        nameof(SoftwareDetails.ModifyPath),
        nameof(SoftwareDetails.Publisher),
        nameof(SoftwareDetails.Readme),
        nameof(SoftwareDetails.UninstallString),
        nameof(SoftwareDetails.URLInfoAbout),
        nameof(SoftwareDetails.URLUpdateInfo),
    ];

    /// <summary>The software details properties that hold a number.</summary>
    private static readonly string[] NumberNames =
    [
        nameof(SoftwareDetails.EstimatedSize),
        nameof(SoftwareDetails.Language),
        nameof(SoftwareDetails.Size),
        nameof(SoftwareDetails.Version),
        nameof(SoftwareDetails.VersionMajor),
        nameof(SoftwareDetails.VersionMinor),
    ];

    /// <summary>The software details properties that hold a flag.</summary>
    private static readonly string[] FlagNames =
    [
        nameof(SoftwareDetails.SystemComponent),
        nameof(SoftwareDetails.WindowsInstaller),
        nameof(SoftwareDetails.NoModify),
        nameof(SoftwareDetails.NoRepair),
    ];

    /// <summary>Verifies every property accepts a DWORD, a QWORD, and a text.</summary>
    /// <param name="kind">The registry value kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(RegistryValueKind.DWord)]
    [Arguments(RegistryValueKind.QWord)]
    [Arguments(RegistryValueKind.String)]
    public async Task Map_EveryProperty_AcceptsEveryKindAsync(RegistryValueKind kind)
    {
        foreach (var name in TextNames)
        {
            await Assert.That(Read(name, kind, CreateValue(kind, Number))).IsEqualTo(NumberText);
        }

        foreach (var name in NumberNames)
        {
            await Assert.That(Convert.ToInt64(Read(name, kind, CreateValue(kind, Number)), CultureInfo.InvariantCulture)).IsEqualTo(Number);
        }

        foreach (var name in FlagNames)
        {
            var enabled = kind == RegistryValueKind.String ? "True" : CreateValue(kind, 1);
            await Assert.That(Read(name, kind, enabled) is true).IsTrue();
        }
    }

    /// <summary>Verifies the fixture lists cover every property that the registry can set.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Map_Fixture_CoversEveryPropertyAsync()
    {
        foreach (var property in typeof(SoftwareDetails).GetProperties())
        {
            var isKnown = SoftwareDetailsFields.TryFind(property.Name.ToUpperInvariant(), out _);
            var isListed = Array.IndexOf(TextNames, property.Name) >= 0
                || Array.IndexOf(NumberNames, property.Name) >= 0
                || Array.IndexOf(FlagNames, property.Name) >= 0;
            await Assert.That(isKnown).IsEqualTo(property.Name != nameof(SoftwareDetails.Id));
            await Assert.That(isListed).IsEqualTo(isKnown);
        }
    }

    /// <summary>Verifies a value that does not fit is skipped and the later values are still read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Map_UnsuitableValues_AreSkippedAsync()
    {
        var values = new Dictionary<string, (RegistryValueKind Kind, object? Value)>
        {
            [nameof(SoftwareDetails.EstimatedSize)] = (RegistryValueKind.QWord, LargeNumber),
            [nameof(SoftwareDetails.Language)] = (RegistryValueKind.String, "english"),
            [nameof(SoftwareDetails.Version)] = (RegistryValueKind.QWord, new byte[1]),
            [nameof(SoftwareDetails.Comments)] = (RegistryValueKind.MultiString, TextNames),
            [nameof(SoftwareDetails.Contact)] = (RegistryValueKind.String, string.Empty),
            [nameof(SoftwareDetails.Readme)] = (RegistryValueKind.String, null),
            ["Unknown"] = (RegistryValueKind.String, "ignored"),
            [nameof(SoftwareDetails.Size)] = (RegistryValueKind.QWord, LargeNumber),
        };
        var details = InstallationInformation.MapFromRegistryValues(Entry, values.Keys, name => values[name].Value!, name => values[name].Kind);

        await Assert.That(details.DisplayName).IsEqualTo(Entry);
        await Assert.That(details.EstimatedSize).IsEqualTo(0);
        await Assert.That(details.Language).IsEqualTo(0);
        await Assert.That(details.Version).IsEqualTo(0);
        await Assert.That(details.Comments).IsNull();
        await Assert.That(details.Contact).IsNull();
        await Assert.That(details.Readme).IsNull();
        await Assert.That(details.Size).IsEqualTo(LargeNumber);
    }

    /// <summary>Verifies a value that is deleted or denied during the scan is skipped and the later values are still read.</summary>
    /// <param name="failureType">The registry failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(SecurityException))]
    [Arguments(typeof(UnauthorizedAccessException))]
    [Arguments(typeof(IOException))]
    public async Task Map_UnreadableValue_IsSkippedAsync(Type failureType)
    {
        var failure = (Exception)Activator.CreateInstance(failureType)!;
        var details = InstallationInformation.MapFromRegistryValues(
            Entry,
            [nameof(SoftwareDetails.Comments), nameof(SoftwareDetails.Publisher)],
            name => name == nameof(SoftwareDetails.Comments) ? throw failure : name,
            static _ => RegistryValueKind.String);

        await Assert.That(details.Comments).IsNull();
        await Assert.That(details.Publisher).IsEqualTo(nameof(SoftwareDetails.Publisher));
    }

    /// <summary>Verifies a failure that is not about the registry or the value reaches the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Map_UnexpectedFailure_PropagatesAsync() =>
        await Assert.That(static () => InstallationInformation.MapFromRegistryValues(
            Entry,
            [nameof(SoftwareDetails.Comments)],
            static _ => throw new InvalidOperationException(),
            static _ => RegistryValueKind.String)).Throws<InvalidOperationException>();

    /// <summary>Verifies the registry locations of both system types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetLocations_CoversMachineViewsAndCurrentUserAsync()
    {
        await Assert.That(InstallationInformation.GetLocations(is64BitSystem: true)).IsEquivalentTo(
        [
            (RegistryHive.LocalMachine, RegistryView.Registry64),
            (RegistryHive.LocalMachine, RegistryView.Registry32),
            (RegistryHive.CurrentUser, RegistryView.Default),
        ]);
        await Assert.That(InstallationInformation.GetLocations(is64BitSystem: false)).IsEquivalentTo(
        [
            (RegistryHive.LocalMachine, RegistryView.Default),
            (RegistryHive.CurrentUser, RegistryView.Default),
        ]);
    }

    /// <summary>Verifies every location is read, and that an unreadable location or entry does not hide the others.</summary>
    /// <param name="failureType">The registry failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(SecurityException))]
    [Arguments(typeof(UnauthorizedAccessException))]
    [Arguments(typeof(IOException))]
    public async Task InstalledSoftware_UnreadableKeys_AreSkippedAsync(Type failureType)
    {
        var failure = (Exception)Activator.CreateInstance(failureType)!;
        var locations = InstallationInformation.GetLocations(Environment.Is64BitOperatingSystem);
        var registry = new FakeRegistry(locations[0], failure);
        var previous = InstallationInformation.SetRegistryForTesting(registry);
        try
        {
            var names = new List<string>();
            foreach (var details in InstallationInformation.InstalledSoftware())
            {
                names.Add(details.DisplayName);
            }

            var expected = new List<string>();
            for (var index = 1; index < locations.Length; index++)
            {
                expected.Add($"{locations[index].Hive}:{locations[index].View}");
            }

            await Assert.That(names).IsEquivalentTo(expected);
            await Assert.That(registry.OpenKeyCount).IsEqualTo(0);
        }
        finally
        {
            _ = InstallationInformation.SetRegistryForTesting(previous);
        }
    }

    /// <summary>Creates a registry value.</summary>
    /// <param name="kind">The registry value kind.</param>
    /// <param name="number">The number.</param>
    /// <returns>The value as the registry returns it.</returns>
    private static object CreateValue(RegistryValueKind kind, int number) => kind switch
    {
        RegistryValueKind.DWord => number,
        RegistryValueKind.QWord => (long)number,
        _ => number.ToString(CultureInfo.InvariantCulture),
    };

    /// <summary>Maps one registry value and reads the property.</summary>
    /// <param name="name">The property and value name.</param>
    /// <param name="kind">The registry value kind.</param>
    /// <param name="value">The registry value.</param>
    /// <returns>The property value.</returns>
    private static object? Read(string name, RegistryValueKind kind, object value)
    {
        var details = InstallationInformation.MapFromRegistryValues(Entry, [name], _ => value, _ => kind);
        return typeof(SoftwareDetails).GetProperty(name)!.GetValue(details);
    }

    /// <summary>Provides an unreadable location, and one readable entry in every other location.</summary>
    /// <param name="unreadable">The location that cannot be read.</param>
    /// <param name="failure">The registry failure.</param>
    private sealed class FakeRegistry((RegistryHive Hive, RegistryView View) unreadable, Exception failure) : IInstalledSoftwareRegistry
    {
        /// <summary>Gets the registry failure.</summary>
        internal Exception Failure { get; } = failure;

        /// <summary>Gets the number of keys that are still open.</summary>
        internal int OpenKeyCount { get; private set; }

        /// <inheritdoc />
        public IInstalledSoftwareRegistryKey OpenSubKey(RegistryHive hive, RegistryView view, string subkeyName) =>
            (hive, view) == unreadable ? throw Failure : Open($"{hive}:{view}");

        /// <summary>Opens a fixture key.</summary>
        /// <param name="displayName">The display name of the readable entry.</param>
        /// <returns>The key.</returns>
        private FakeKey Open(string displayName)
        {
            OpenKeyCount++;
            return new(this, displayName);
        }

        /// <summary>Provides a denied, a broken, a missing, and a readable entry.</summary>
        /// <param name="registry">The registry that counts open keys.</param>
        /// <param name="displayName">The display name of the readable entry.</param>
        private sealed class FakeKey(FakeRegistry registry, string displayName) : IInstalledSoftwareRegistryKey
        {
            /// <summary>The entry that cannot be opened.</summary>
            private const string Denied = "denied";

            /// <summary>The entry that is deleted while it is read.</summary>
            private const string Deleted = "deleted";

            /// <summary>The entry that is deleted before it is read.</summary>
            private const string Missing = "missing";

            /// <summary>Whether reading the value names fails.</summary>
            private bool _isDeleted;

            /// <inheritdoc />
            public string[] GetSubKeyNames() => [Denied, Deleted, Missing, Entry];

            /// <inheritdoc />
            public IInstalledSoftwareRegistryKey? OpenSubKey(string subkeyName)
            {
                if (subkeyName == Missing)
                {
                    return null;
                }

                if (subkeyName == Denied)
                {
                    throw registry.Failure;
                }

                var key = registry.Open(displayName);
                key._isDeleted = subkeyName == Deleted;
                return key;
            }

            /// <inheritdoc />
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public object GetValue(string valueName) => displayName;

            /// <inheritdoc />
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public RegistryValueKind GetValueKind(string valueName) => RegistryValueKind.String;

            /// <inheritdoc />
            public string[] GetValueNames() => _isDeleted ? throw registry.Failure : [nameof(SoftwareDetails.DisplayName)];

            /// <inheritdoc />
            public void Dispose() => registry.OpenKeyCount--;
        }
    }
}
