// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Enums;

/// <summary>The HRESULT represents Windows error codes.</summary>
public enum HResult
{
    /// <summary>The operation is pending.</summary>
    Pending = unchecked((int)0x8000000A),

    /// <summary>The method is not implemented.</summary>
    NotImplemented = unchecked((int)0x80004001),

    /// <summary>No such interface is supported.</summary>
    NoInterface = unchecked((int)0x80004002),

    /// <summary>A pointer is invalid.</summary>
    Pointer = unchecked((int)0x80004003),

    /// <summary>The operation was aborted.</summary>
    Abort = unchecked((int)0x80004004),

    /// <summary>Unspecified failure.</summary>
    Fail = unchecked((int)0x80004005),

    /// <summary>An unexpected failure occurred.</summary>
    Unexpected = unchecked((int)0x8000FFFF),

    /// <summary>The requested type element was not found.</summary>
    TypeElementNotFound = unchecked((int)0x8002802B),

    /// <summary>The file was not found.</summary>
    FileNotFound = unchecked((int)0x80070002),

    /// <summary>The path was not found.</summary>
    PathNotFound = unchecked((int)0x80070003),

    /// <summary>General access denied error.</summary>
    AccessDenied = unchecked((int)0x80070005),

    /// <summary>An invalid handle was used.</summary>
    Handle = unchecked((int)0x80070006),

    /// <summary>The data is invalid.</summary>
    InvalidData = unchecked((int)0x8007000D),

    /// <summary>There is not enough memory to complete the operation.</summary>
    OutOfMemory = unchecked((int)0x8007000E),

    /// <summary>The request is not supported.</summary>
    NotSupported = unchecked((int)0x80070032),

    /// <summary>Too many commands were issued.</summary>
    TooManyCommands = unchecked((int)0x80070038),

    /// <summary>One or more arguments are invalid.</summary>
    InvalidArgument = unchecked((int)0x80070057),

    /// <summary>The supplied buffer is too small.</summary>
    InsufficientBuffer = unchecked((int)0x8007007A),

    /// <summary>The connection was aborted.</summary>
    ConnectionAborted = unchecked((int)0x80072745),

    /// <summary>The connection was reset.</summary>
    ConnectionReset = unchecked((int)0x80072746),
    /// <summary>The operation completed successfully.</summary>
    Ok = 0,

    /// <summary>The operation completed successfully and returned false.</summary>
    False = 1,
}
