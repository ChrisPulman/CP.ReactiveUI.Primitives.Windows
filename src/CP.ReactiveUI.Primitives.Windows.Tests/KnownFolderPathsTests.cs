// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32.UI.Shell;
using RegistryChange = global::ReactiveUI.Primitives.RxVoid;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the paths of the standard folders.</summary>
public sealed class KnownFolderPathsTests
{
    /// <summary>A path of a folder that moves.</summary>
    private const string FirstPath = @"C:\Users\Test\Documents";

    /// <summary>The path after the move.</summary>
    private const string SecondPath = @"D:\Documents";

    /// <summary>The Windows error for a path that does not exist.</summary>
    private const int PathNotFound = 3;

    /// <summary>A folder identifier that no version of Windows has.</summary>
    private static readonly Guid UnknownFolder = new("8D8B9A7C-6D0A-4C5B-8D0B-6E0B5C3D2A19");

    /// <summary>Verifies each folder is found or reported as missing, and that a found path is complete.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetPath_EveryFolder_ReturnsCompletePathOrFalseAsync()
    {
        foreach (var folder in EnumValues.Get<KnownFolder>())
        {
            var exists = KnownFolderPaths.TryGetPath(folder, out var path);

            await Assert.That(path.Length != 0).IsEqualTo(exists);
            if (!exists)
            {
                continue;
            }

            await Assert.That(Path.IsPathRooted(path)).IsTrue();
            await Assert.That(path.EndsWith(@"\", StringComparison.Ordinal)).IsFalse();
            await Assert.That(KnownFolderPaths.GetPath(folder)).IsEqualTo(path);
        }
    }

    /// <summary>Verifies the folders that every Windows installation has are the ones that .NET knows.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="expected">The name of the folder in .NET.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(KnownFolder.Windows, Environment.SpecialFolder.Windows)]
    [Arguments(KnownFolder.System, Environment.SpecialFolder.System)]
    [Arguments(KnownFolder.ProgramFiles, Environment.SpecialFolder.ProgramFiles)]
    [Arguments(KnownFolder.LocalAppData, Environment.SpecialFolder.LocalApplicationData)]
    [Arguments(KnownFolder.RoamingAppData, Environment.SpecialFolder.ApplicationData)]
    [Arguments(KnownFolder.ProgramData, Environment.SpecialFolder.CommonApplicationData)]
    [Arguments(KnownFolder.Profile, Environment.SpecialFolder.UserProfile)]
    [Arguments(KnownFolder.Fonts, Environment.SpecialFolder.Fonts)]
    public async Task GetPath_StandardFolder_MatchesDotNetAsync(KnownFolder folder, Environment.SpecialFolder expected) =>
        await Assert.That(KnownFolderPaths.GetPath(folder)).IsEqualTo(Environment.GetFolderPath(expected));

    /// <summary>Verifies the options reach Windows: a path without a check exists for a folder that is missing or not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetPath_DoNotVerify_DoesNotNeedTheFolderAsync()
    {
        const KnownFolderOptions Options = KnownFolderOptions.DefaultPath | KnownFolderOptions.DoNotVerify;

        await Assert.That(Path.IsPathRooted(KnownFolderPaths.GetPath(KnownFolder.Downloads, Options))).IsTrue();
    }

    /// <summary>Verifies the options have the values of the native flags.</summary>
    /// <param name="options">The option.</param>
    /// <param name="flag">The native flag.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(KnownFolderOptions.None, KNOWN_FOLDER_FLAG.KF_FLAG_DEFAULT)]
    [Arguments(KnownFolderOptions.DefaultPath, KNOWN_FOLDER_FLAG.KF_FLAG_DEFAULT_PATH)]
    [Arguments(KnownFolderOptions.DoNotVerify, KNOWN_FOLDER_FLAG.KF_FLAG_DONT_VERIFY)]
    [Arguments(KnownFolderOptions.Create, KNOWN_FOLDER_FLAG.KF_FLAG_CREATE)]
    public async Task Options_AreNativeFlagsAsync(KnownFolderOptions options, object flag) =>
        await Assert.That(Convert.ToInt64(options, CultureInfo.InvariantCulture)).IsEqualTo(Convert.ToInt64(flag, CultureInfo.InvariantCulture));

    /// <summary>Verifies an identifier that Windows does not know is reported as a Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetPath_UnknownFolder_ThrowsAsync()
    {
        var failure = await Assert.That(static () => KnownFolderPaths.GetPath(UnknownFolder, KnownFolderOptions.None)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsNotEqualTo(0);
    }

    /// <summary>Verifies a value that is not in the enumeration is rejected by every member before a call of Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_UndefinedFolder_ThrowAsync()
    {
        const KnownFolder Undefined = (KnownFolder)(-1);

        _ = await Assert.That(static () => KnownFolderPaths.GetPath(Undefined)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(static () => KnownFolderPaths.TryGetPath(Undefined, out _)).ThrowsExactly<ArgumentOutOfRangeException>();
        _ = await Assert.That(static () => KnownFolderPaths.ObservePath(Undefined)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies each folder has its own identifier, which guards against copy errors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ids_EveryFolder_AreDifferentAsync()
    {
        HashSet<Guid> ids = [];
        foreach (var folder in EnumValues.Get<KnownFolder>())
        {
            await Assert.That(ids.Add(KnownFolderIds.Get(folder))).IsTrue();
        }

        await Assert.That(ids.Contains(Guid.Empty)).IsFalse();
    }

    /// <summary>Verifies the stream starts with the current path, ignores a change to the same path, and keeps the path while a move is not complete.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePath_Changes_ReportsNewPathsAsync()
    {
        var results = new Queue<Func<string>>(
        [
            static () => FirstPath,
            static () => FirstPath.ToUpperInvariant(),
            static () => throw new NativeWin32Exception(PathNotFound),
            static () => SecondPath,
        ]);
        using var changes = new ManualObservable<RegistryChange>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        using var subscription = KnownFolderPaths.ObservePath(() => results.Dequeue()(), changes).Subscribe(observer);

        changes.OnNext(RegistryChange.Default);
        changes.OnNext(RegistryChange.Default);
        await Assert.That(observer.Values).IsEquivalentTo([FirstPath]);

        changes.OnNext(RegistryChange.Default);
        await Assert.That(observer.Values).IsEquivalentTo([FirstPath, SecondPath], CollectionOrdering.Matching);
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies the stream ends with an error when there is no first path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePath_NoFirstPath_EndsWithErrorAsync()
    {
        var failure = new NativeWin32Exception(PathNotFound);
        using var changes = new ManualObservable<RegistryChange>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
        using var subscription = KnownFolderPaths.ObservePath(() => throw failure, changes).Subscribe(observer);

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(changes.HasObservers).IsFalse();
    }

    /// <summary>Verifies the real stream delivers the current path during the subscription, also of a folder that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePath_Windows_StartsWithCurrentPathAsync()
    {
        foreach (var folder in EnumValues.Get<KnownFolder>())
        {
            string expected;
            try
            {
                expected = KnownFolderPaths.GetPath(folder, KnownFolderOptions.DoNotVerify);
            }
            catch (NativeWin32Exception)
            {
                // This version of Windows does not have the folder.
                continue;
            }

            var observer = new CoreInteropCoverageTests.RecordingObserver<string>();
            using (KnownFolderPaths.ObservePath(folder).Subscribe(observer))
            {
                await Assert.That(observer.Values).IsEquivalentTo([expected]);
            }

            await Assert.That(observer.Error).IsNull();
        }
    }
}
