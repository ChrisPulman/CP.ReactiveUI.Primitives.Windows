// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;

/// <summary>Specifies the status result returned by a GDI+ call.</summary>
public enum GdiPlusStatus
{
    /// <summary>Specifies success.</summary>
    Ok = 0,

    /// <summary>Specifies an unspecified error.</summary>
    GenericError = 1,

    /// <summary>Specifies an invalid parameter.</summary>
    InvalidParameter = 2,

    /// <summary>Specifies insufficient memory.</summary>
    OutOfMemory = 3,

    /// <summary>Specifies a busy object.</summary>
    ObjectBusy = 4,

    /// <summary>Specifies an insufficient buffer.</summary>
    InsufficientBuffer = 5,

    /// <summary>Specifies an unimplemented operation.</summary>
    NotImplemented = 6,

    /// <summary>Specifies a Win32 error.</summary>
    Win32Error = 7,

    /// <summary>Specifies an invalid object state.</summary>
    WrongState = 8,

    /// <summary>Specifies an aborted operation.</summary>
    Aborted = 9,

    /// <summary>Specifies a missing file.</summary>
    FileNotFound = 10,

    /// <summary>Specifies a value overflow.</summary>
    ValueOverflow = 11,

    /// <summary>Specifies access denial.</summary>
    AccessDenied = 12,

    /// <summary>Specifies an unknown image format.</summary>
    UnknownImageFormat = 13,

    /// <summary>Specifies a missing font family.</summary>
    FontFamilyNotFound = 14,

    /// <summary>Specifies a missing font style.</summary>
    FontStyleNotFound = 15,

    /// <summary>Specifies a non-TrueType font.</summary>
    NotTrueTypeFont = 16,

    /// <summary>Specifies an unsupported GDI+ version.</summary>
    UnsupportedGdiplusVersion = 17,

    /// <summary>Specifies an uninitialized GDI+ runtime.</summary>
    GdiplusNotInitialized = 18,

    /// <summary>Specifies a missing property.</summary>
    PropertyNotFound = 19,

    /// <summary>Specifies an unsupported property.</summary>
    PropertyNotSupported = 20,

    /// <summary>Specifies a missing color profile.</summary>
    ProfileNotFound = 21,
}
