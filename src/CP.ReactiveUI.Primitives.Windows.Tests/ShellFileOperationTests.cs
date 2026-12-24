// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies real file operations of Windows in a temporary folder.</summary>
public sealed class ShellFileOperationTests
{
    /// <summary>The error of an item that cannot go to the Recycle Bin.</summary>
    private const int RecycleBinNotFound = unchecked((int)0x8027003A);

    /// <summary>The Windows error for a missing file.</summary>
    private const int FileNotFound = 2;

    /// <summary>The name of the first file.</summary>
    private const string FirstName = "a.txt";

    /// <summary>The name of the second file.</summary>
    private const string SecondName = "b.txt";

    /// <summary>The name of a copy.</summary>
    private const string CopyName = "copy.txt";

    /// <summary>The new name of a renamed file.</summary>
    private const string NewName = "renamed.txt";

    /// <summary>The name of the destination.</summary>
    private const string TargetName = "Target";

    /// <summary>Verifies files are copied, moved, renamed and permanently deleted, with an outcome for each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_AllActions_ChangeFilesAsync()
    {
        using var folder = new TemporaryFolder();
        var target = Directory.CreateDirectory(folder.GetPath(TargetName)).FullName;
        var copied = folder.WriteFile(FirstName);
        var moved = folder.WriteFile(SecondName);
        var renamed = folder.WriteFile("c.txt");
        var deleted = folder.WriteFile("d.txt");
        var result = new ShellFileOperationBuilder()
            .Copy(copied, target)
            .Copy(copied, target, CopyName)
            .Move(moved, target)
            .Rename(renamed, NewName)
            .Delete(deleted)
            .WithDeleteMode(ShellDeleteMode.Permanent)
            .WithoutUserInterface()
            .Execute();

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Describe(result)).IsEquivalentTo(
        [
            $"Copy {copied} {Path.Combine(target, FirstName)}",
            $"Copy {copied} {Path.Combine(target, CopyName)}",
            $"Move {moved} {Path.Combine(target, SecondName)}",
            $"Rename {renamed} {folder.GetPath(NewName)}",
            $"Delete {deleted} ",
        ]);
        await Assert.That(File.Exists(copied)).IsTrue();
        await Assert.That(File.Exists(Path.Combine(target, CopyName))).IsTrue();
        await Assert.That(File.Exists(moved)).IsFalse();
        await Assert.That(File.Exists(Path.Combine(target, SecondName))).IsTrue();
        await Assert.That(File.Exists(folder.GetPath(NewName))).IsTrue();
        await Assert.That(File.Exists(deleted)).IsFalse();
    }

    /// <summary>Verifies a deleted file is in the Recycle Bin, or that it is still there on a drive without one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_RecycleOnly_NeverDestroysFileAsync()
    {
        using var folder = new TemporaryFolder();
        var path = folder.WriteFile(FirstName);
        var result = new ShellFileOperationBuilder().Delete(path).WithoutUserInterface().Execute();
        var recycled = result.Items.Count == 0 ? null : result.Items[0].ResultPath;
        var isInRecycleBin = File.Exists(recycled);
        DeletePermanently(recycled);

        await Assert.That(result.Items.Count).IsEqualTo(One);
        var item = result.Items[0];
        await Assert.That(item.SourcePath).IsEqualTo(path);
        await Assert.That(result.IsSuccess).IsEqualTo(!File.Exists(path));
        await Assert.That(item.IsSuccess || item.ErrorCode == RecycleBinNotFound).IsTrue();
        await Assert.That(isInRecycleBin).IsEqualTo(item.IsSuccess);
    }

    /// <summary>Verifies a missing file is an error before anything changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Execute_MissingFile_ThrowsAsync()
    {
        using var folder = new TemporaryFolder();
        var path = folder.WriteFile(FirstName);
        var builder = new ShellFileOperationBuilder()
            .Delete(path)
            .Rename(folder.GetPath(SecondName), "c.txt")
            .WithDeleteMode(ShellDeleteMode.Permanent)
            .WithoutUserInterface();
        var failure = await Assert.That(builder.Execute).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(FileNotFound);
        await Assert.That(File.Exists(path)).IsTrue();
    }

    /// <summary>Verifies the reports of a real operation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_Copy_ReportsProgressAsync()
    {
        using var folder = new TemporaryFolder();
        var target = Directory.CreateDirectory(folder.GetPath(TargetName)).FullName;
        var observer = new QueueObserver<ShellFileOperationProgress>();
        using var subscription = new ShellFileOperationBuilder()
            .Copy(folder.WriteFile(FirstName), target)
            .Copy(folder.WriteFile(SecondName), target)
            .WithoutUserInterface()
            .Observe()
            .Subscribe(observer);
        var first = await observer.NextAsync();
        var last = await observer.NextAsync(static progress => progress.Kind == ShellFileOperationProgressKind.Completed);

        await Assert.That(first.Kind).IsEqualTo(ShellFileOperationProgressKind.Started);
        await Assert.That(last.Result!.IsSuccess).IsTrue();
        await Assert.That(last.Result.Items.Count).IsEqualTo(Two);
        await Assert.That(last.Fraction).IsEqualTo(1D);
        await Assert.That(File.Exists(Path.Combine(target, SecondName))).IsTrue();
    }

    /// <summary>Verifies the end of the subscription cancels the files that wait.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_Dispose_CancelsLaterFilesAsync()
    {
        using var folder = new TemporaryFolder();
        var target = Directory.CreateDirectory(folder.GetPath(TargetName)).FullName;
        var ended = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? subscription = null;
        var stream = new ShellFileOperationBuilder()
            .Copy(folder.WriteFile(FirstName), target)
            .Copy(folder.WriteFile(SecondName), target)
            .WithoutUserInterface()
            .Observe(new ShellFileOperationEngine(), run => ComApartment.Start(
                () =>
                {
                    run();
                    _ = ended.TrySetResult(true);
                },
                "Copy"));
        using var isSubscribed = new ManualResetEventSlim();
        subscription = stream.Subscribe(progress =>
        {
            isSubscribed.Wait();
            if (progress.Kind == ShellFileOperationProgressKind.ItemCompleted)
            {
                subscription!.Dispose();
            }
        });
        isSubscribed.Set();
        _ = await TaskTimeout.WithinAsync(ended.Task, TimeSpan.FromSeconds(Thirty));

        await Assert.That(File.Exists(Path.Combine(target, FirstName))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(target, SecondName))).IsFalse();
    }

    /// <summary>Describes the outcomes.</summary>
    /// <param name="result">The outcome of the operation.</param>
    /// <returns>The descriptions.</returns>
    private static List<string> Describe(ShellFileOperationResult result)
    {
        List<string> texts = [];
        foreach (var item in result.Items)
        {
            texts.Add($"{item.Action} {item.SourcePath} {item.ResultPath}");
        }

        return texts;
    }

    /// <summary>Removes the file of a test from the Recycle Bin.</summary>
    /// <param name="path">The path in the Recycle Bin, or null.</param>
    private static void DeletePermanently(string? path)
    {
        if (path is null)
        {
            return;
        }

        // The Recycle Bin keeps the original path in a second file, whose name differs in the second letter.
        var name = Path.GetFileName(path);
        File.Delete(Path.Combine(Path.GetDirectoryName(path)!, $"$I{name.Substring(Two)}"));
        File.Delete(path);
    }
}
