// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Names the standard folders of Windows and of the current user.</summary>
public enum KnownFolder
{
    /// <summary>The desktop of the user.</summary>
    Desktop = 0,

    /// <summary>The documents of the user.</summary>
    Documents = 1,

    /// <summary>The downloads of the user.</summary>
    Downloads = 2,

    /// <summary>The music of the user.</summary>
    Music = 3,

    /// <summary>The pictures of the user.</summary>
    Pictures = 4,

    /// <summary>The videos of the user.</summary>
    Videos = 5,

    /// <summary>The screenshots of the user. Windows 8 or later.</summary>
    Screenshots = 6,

    /// <summary>The camera roll of the user. Windows 8.1 or later.</summary>
    CameraRoll = 7,

    /// <summary>The favorites of the user.</summary>
    Favorites = 8,

    /// <summary>The contacts of the user.</summary>
    Contacts = 9,

    /// <summary>The links of the user.</summary>
    Links = 10,

    /// <summary>The saved games of the user.</summary>
    SavedGames = 11,

    /// <summary>The profile folder of the user.</summary>
    Profile = 12,

    /// <summary>The application data of the user that stays on this computer.</summary>
    LocalAppData = 13,

    /// <summary>The application data for processes with low integrity.</summary>
    LocalAppDataLow = 14,

    /// <summary>The application data that follows the user to other computers.</summary>
    RoamingAppData = 15,

    /// <summary>The programs that are installed for one user only. Windows 7 or later.</summary>
    UserProgramFiles = 16,

    /// <summary>The Start menu of the user.</summary>
    StartMenu = 17,

    /// <summary>The programs in the Start menu of the user.</summary>
    Programs = 18,

    /// <summary>The programs that start when the user signs in.</summary>
    Startup = 19,

    /// <summary>The Send to menu of the user.</summary>
    SendTo = 20,

    /// <summary>The recently used items of the user.</summary>
    Recent = 21,

    /// <summary>The document templates of the user.</summary>
    Templates = 22,

    /// <summary>The OneDrive folder of the user. Windows 8.1 or later.</summary>
    OneDrive = 23,

    /// <summary>The folder that all users share.</summary>
    Public = 24,

    /// <summary>The desktop items of all users.</summary>
    PublicDesktop = 25,

    /// <summary>The documents of all users.</summary>
    PublicDocuments = 26,

    /// <summary>The downloads of all users.</summary>
    PublicDownloads = 27,

    /// <summary>The music of all users.</summary>
    PublicMusic = 28,

    /// <summary>The pictures of all users.</summary>
    PublicPictures = 29,

    /// <summary>The videos of all users.</summary>
    PublicVideos = 30,

    /// <summary>The application data of all users.</summary>
    ProgramData = 31,

    /// <summary>The Start menu items of all users.</summary>
    CommonStartMenu = 32,

    /// <summary>The Start menu programs of all users.</summary>
    CommonPrograms = 33,

    /// <summary>The programs that start when any user signs in.</summary>
    CommonStartup = 34,

    /// <summary>The installed programs.</summary>
    ProgramFiles = 35,

    /// <summary>The installed 64-bit programs. Only for 64-bit processes.</summary>
    ProgramFilesX64 = 36,

    /// <summary>The installed 32-bit programs.</summary>
    ProgramFilesX86 = 37,

    /// <summary>The Windows folder.</summary>
    Windows = 38,

    /// <summary>The system folder.</summary>
    System = 39,

    /// <summary>The installed fonts.</summary>
    Fonts = 40,

    /// <summary>The folder that contains the user profiles.</summary>
    UserProfiles = 41,
}
