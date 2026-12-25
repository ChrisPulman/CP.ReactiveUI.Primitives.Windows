// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Sets the jump list, which the user opens with a right click on the taskbar button of the application. The methods accept calls from
/// every thread and need no window and no message loop. The user sees the list only for an application with a taskbar button or a pinned icon.
/// </summary>
public static class JumpList
{
    /// <summary>The length of the shortest root of a full path, for example C:\.</summary>
    private const int MinimumRootLength = 3;

    /// <summary>Calls Windows.</summary>
    private static readonly WindowsJumpListApi Api = new();

    /// <summary>Replaces the whole jump list of an application. Without content, the list is empty.</summary>
    /// <param name="content">The new content.</param>
    /// <returns>What the user removed, and whether Windows accepted the categories.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The ID is not valid, or a list of the content has a null item.</exception>
    /// <exception cref="NativeWin32Exception">Windows refused the list, for example in a service. The earlier list stays.</exception>
    public static JumpListUpdate Update(JumpListContent content)
    {
        Throw.IfNull(content, nameof(content));
        ValidateId(content.ApplicationId, nameof(content));
        if (content.Tasks.Contains(null!) || content.Categories.Contains(null!))
        {
            throw new ArgumentException("The tasks and the categories must not contain null.", nameof(content));
        }

        return JumpListWriter.Update(Api, content.ApplicationId ?? AppUserModelId.GetForProcess(), content);
    }

    /// <summary>Deletes the jump list of an application, which then has the standard list again. It is not an error when there is no list.</summary>
    /// <param name="applicationId">The Application User Model ID, or <see langword="null" /> for the ID of this process.</param>
    /// <exception cref="ArgumentException">The ID is not valid.</exception>
    /// <exception cref="NativeWin32Exception">Windows could not delete the list.</exception>
    public static void Delete(string? applicationId)
    {
        ValidateId(applicationId, nameof(applicationId));
        JumpListWriter.Delete(Api, applicationId ?? AppUserModelId.GetForProcess());
    }

    /// <summary>
    /// Adds a file to the recent documents of the user and of this application. Windows ignores a file whose type is not registered for
    /// the application, and every file when the user turned off recent documents. It does not report that.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is blank, contains a null character, or is not a full path.</exception>
    public static void AddRecentDocument(string path)
    {
        // A missing path would clear the recent documents of all applications.
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        ShellPath.ThrowIfCut(path, nameof(path));
        if (Path.GetPathRoot(path)!.Length < MinimumRootLength)
        {
            throw new ArgumentException("The path of a recent document must be a full path.", nameof(path));
        }

        JumpListWriter.AddRecentDocument(Api, path);
    }

    /// <summary>Throws when an optional ID is not valid.</summary>
    /// <param name="applicationId">The ID or null.</param>
    /// <param name="parameterName">The name of the parameter that has the ID.</param>
    private static void ValidateId(string? applicationId, string parameterName)
    {
        if (applicationId is not null)
        {
            AppUserModelIdRule.Validate(applicationId, parameterName);
        }
    }
}
