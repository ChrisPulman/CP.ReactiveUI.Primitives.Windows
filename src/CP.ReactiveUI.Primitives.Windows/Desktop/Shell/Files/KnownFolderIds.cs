// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Holds the native identifier (<c>KNOWNFOLDERID</c>) of each folder.</summary>
internal static class KnownFolderIds
{
    /// <summary>The identifiers.</summary>
    private static readonly Dictionary<KnownFolder, Guid> Ids = new()
    {
        [KnownFolder.Desktop] = new("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"),
        [KnownFolder.Documents] = new("FDD39AD0-238F-46AF-ADB4-6C85480369C7"),
        [KnownFolder.Downloads] = new("374DE290-123F-4565-9164-39C4925E467B"),
        [KnownFolder.Music] = new("4BD8D571-6D19-48D3-BE97-422220080E43"),
        [KnownFolder.Pictures] = new("33E28130-4E1E-4676-835A-98395C3BC3BB"),
        [KnownFolder.Videos] = new("18989B1D-99B5-455B-841C-AB7C74E4DDFC"),
        [KnownFolder.Screenshots] = new("B7BEDE81-DF94-4682-A7D8-57A52620B86F"),
        [KnownFolder.CameraRoll] = new("AB5FB87B-7CE2-4F83-915D-550846C9537B"),
        [KnownFolder.Favorites] = new("1777F761-68AD-4D8A-87BD-30B759FA33DD"),
        [KnownFolder.Contacts] = new("56784854-C6CB-462B-8169-88E350ACB882"),
        [KnownFolder.Links] = new("BFB9D5E0-C6A9-404C-B2B2-AE6DB6AF4968"),
        [KnownFolder.SavedGames] = new("4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4"),
        [KnownFolder.Profile] = new("5E6C858F-0E22-4760-9AFE-EA3317B67173"),
        [KnownFolder.LocalAppData] = new("F1B32785-6FBA-4FCF-9D55-7B8E7F157091"),
        [KnownFolder.LocalAppDataLow] = new("A520A1A4-1780-4FF6-BD18-167343C5AF16"),
        [KnownFolder.RoamingAppData] = new("3EB685DB-65F9-4CF6-A03A-E3EF65729F3D"),
        [KnownFolder.UserProgramFiles] = new("5CD7AEE2-2219-4A67-B85D-6C9CE15660CB"),
        [KnownFolder.StartMenu] = new("625B53C3-AB48-4EC1-BA1F-A1EF4146FC19"),
        [KnownFolder.Programs] = new("A77F5D77-2E2B-44C3-A6A2-ABA601054A51"),
        [KnownFolder.Startup] = new("B97D20BB-F46A-4C97-BA10-5E3608430854"),
        [KnownFolder.SendTo] = new("8983036C-27C0-404B-8F08-102D10DCFD74"),
        [KnownFolder.Recent] = new("AE50C081-EBD2-438A-8655-8A092E34987A"),
        [KnownFolder.Templates] = new("A63293E8-664E-48DB-A079-DF759E0509F7"),
        [KnownFolder.OneDrive] = new("A52BBA46-E9E1-435F-B3D9-28DAA648C0F6"),
        [KnownFolder.Public] = new("DFDF76A2-C82A-4D63-906A-5644AC457385"),
        [KnownFolder.PublicDesktop] = new("C4AA340D-F20F-4863-AFEF-F87EF2E6BA25"),
        [KnownFolder.PublicDocuments] = new("ED4824AF-DCE4-45A8-81E2-FC7965083634"),
        [KnownFolder.PublicDownloads] = new("3D644C9B-1FB8-4F30-9B45-F670235F79C0"),
        [KnownFolder.PublicMusic] = new("3214FAB5-9757-4298-BB61-92A9DEAA44FF"),
        [KnownFolder.PublicPictures] = new("B6EBFB86-6907-413C-9AF7-4FC2ABF07CC5"),
        [KnownFolder.PublicVideos] = new("2400183A-6185-49FB-A2D8-4A392A602BA3"),
        [KnownFolder.ProgramData] = new("62AB5D82-FDC1-4DC3-A9DD-070D1D495D97"),
        [KnownFolder.CommonStartMenu] = new("A4115719-D62E-491D-AA7C-E74B8BE3B067"),
        [KnownFolder.CommonPrograms] = new("0139D44E-6AFE-49F2-8690-3DAFCAE6FFB8"),
        [KnownFolder.CommonStartup] = new("82A5EA35-D9CD-47C5-9629-E15D2F714E6E"),
        [KnownFolder.ProgramFiles] = new("905E63B6-C1BF-494E-B29C-65B732D3D21A"),
        [KnownFolder.ProgramFilesX64] = new("6D809377-6AF0-444B-8957-A3773F02200E"),
        [KnownFolder.ProgramFilesX86] = new("7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E"),
        [KnownFolder.Windows] = new("F38BF404-1D43-42F2-9305-67DE0B28FC23"),
        [KnownFolder.System] = new("1AC14E77-02E7-4E5D-B744-2EB1AE5198B7"),
        [KnownFolder.Fonts] = new("FD228CB7-AE11-4AE3-864C-16F3910AB8FE"),
        [KnownFolder.UserProfiles] = new("0762D272-C50A-4BB0-A382-697DCD729B80"),
    };

    /// <summary>Gets the identifier of a folder.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The identifier.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="folder"/> is not a defined value.</exception>
    internal static Guid Get(KnownFolder folder) => Ids.TryGetValue(folder, out var id)
        ? id
        : throw new ArgumentOutOfRangeException(nameof(folder), folder, "The value does not name a known folder.");
}
