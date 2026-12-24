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

/// <summary>Verifies links are told from folders that only have the same attribute, such as the folders of OneDrive.</summary>
public sealed class FolderLinkTests
{
    /// <summary>The attributes of an ordinary folder.</summary>
    private const FileAttributes Folder = FileAttributes.Directory;

    /// <summary>The attributes of a folder with a tag.</summary>
    private const FileAttributes TaggedFolder = FileAttributes.Directory | FileAttributes.ReparsePoint;

    /// <summary>The tag of a link to a folder: <c>IO_REPARSE_TAG_MOUNT_POINT</c>.</summary>
    private const uint MountPointTag = 0xA0000003;

    /// <summary>The tag of a symbolic link: <c>IO_REPARSE_TAG_SYMLINK</c>.</summary>
    private const uint SymbolicLinkTag = 0xA000000C;

    /// <summary>A tag of a folder that OneDrive synchronizes: <c>IO_REPARSE_TAG_CLOUD_1</c>.</summary>
    private const uint CloudTag = 0x9000101A;

    /// <summary>The start of a path that Windows takes as it is.</summary>
    private const string LongPathPrefix = @"\\?\";

    /// <summary>The length of a name that makes a path longer than 260 characters when it is there twice.</summary>
    private const int LongNameLength = 150;

    /// <summary>Verifies the tag decides, and only when the attribute says that there is one.</summary>
    /// <param name="hasTag">Whether the attribute is there.</param>
    /// <param name="tag">The value at the place of the tag.</param>
    /// <param name="isLink">The expected answer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, MountPointTag, true)]
    [Arguments(true, SymbolicLinkTag, true)]
    [Arguments(true, CloudTag, false)]
    [Arguments(false, MountPointTag, false)]
    public async Task DescribesLink_TagDecidesAsync(bool hasTag, uint tag, bool isLink)
    {
        var data = new byte[FolderLink.FindDataSize];
        BitConverter.GetBytes((uint)(hasTag ? TaggedFolder : Folder)).CopyTo(data, 0);
        BitConverter.GetBytes(tag).CopyTo(data, FolderLink.TagOffset);

        await Assert.That(FolderLink.DescribesLink(data)).IsEqualTo(isLink);
    }

    /// <summary>Verifies Windows is asked only for a folder with the attribute, and that a missing folder counts as a link.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsLink_RealFolder_AsksWindowsAsync()
    {
        using var folder = new TemporaryFolder();
        var missing = folder.GetPath("None");

        await Assert.That(FolderLink.IsLink(TaggedFolder, folder.FullPath)).IsFalse();
        await Assert.That(FolderLink.IsLink(TaggedFolder, LongPathPrefix + folder.FullPath)).IsFalse();
        await Assert.That(FolderLink.IsLink(TaggedFolder, missing)).IsTrue();
        await Assert.That(FolderLink.IsLink(Folder, missing)).IsFalse();
    }

    /// <summary>Verifies a folder with a very long path is found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsLink_LongPath_IsFoundAsync()
    {
        using var folder = new TemporaryFolder();
        var parent = folder.GetPath(new('a', LongNameLength));
        var path = Path.Combine(parent, new('b', LongNameLength));
        _ = Directory.CreateDirectory(LongPathPrefix + path);
        var isLink = FolderLink.IsLink(TaggedFolder, path);
        Directory.Delete(LongPathPrefix + path);
        Directory.Delete(parent);

        await Assert.That(isLink).IsFalse();
    }

    /// <summary>Verifies a real link is found, also when its folder is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsLink_RealLink_IsFoundAsync()
    {
        using var folder = new TemporaryFolder();
        var target = Directory.CreateDirectory(folder.GetPath("Target"));
        var link = folder.CreateLink("Link", target.FullName);

        await Assert.That(FolderLink.IsLink(File.GetAttributes(link), link)).IsTrue();
        target.Delete();
        await Assert.That(FolderLink.IsLink(File.GetAttributes(link), link)).IsTrue();
    }
}
