// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Enums;

/// <summary>A Win32 error code.</summary>
public enum Win32Error
{
    /// <summary>The operation completed successfully.</summary>
    Success = 0,

    /// <summary>The function is invalid.</summary>
    InvalidFunction = 1,

    /// <summary>The file was not found.</summary>
    FileNotFound = 2,

    /// <summary>The path was not found.</summary>
    PathNotFound = 3,

    /// <summary>Too many files are open.</summary>
    TooManyOpenFiles = 4,

    /// <summary>Access is denied.</summary>
    AccessDenied = 5,

    /// <summary>The handle is invalid.</summary>
    InvalidHandle = 6,

    /// <summary>The storage control blocks were destroyed.</summary>
    ArenaTrashed = 7,

    /// <summary>There is not enough memory to complete the operation.</summary>
    NotEnoughMemory = 8,

    /// <summary>The storage control block address is invalid.</summary>
    InvalidBlock = 9,

    /// <summary>The environment is incorrect.</summary>
    BadEnvironment = 10,

    /// <summary>An attempt was made to load a program with an incorrect format.</summary>
    BadFormat = 11,

    /// <summary>The access code is invalid.</summary>
    InvalidAccess = 12,

    /// <summary>The data is invalid.</summary>
    InvalidData = 13,

    /// <summary>Not enough storage is available to complete the operation.</summary>
    OutOfMemory = 14,

    /// <summary>The system cannot find the drive specified.</summary>
    InvalidDrive = 15,

    /// <summary>The directory cannot be removed.</summary>
    CurrentDirectory = 16,

    /// <summary>The system cannot move the file to a different disk drive.</summary>
    NotSameDevice = 17,

    /// <summary>There are no more files.</summary>
    NoMoreFiles = 18,

    /// <summary>The media is write protected.</summary>
    WriteProtect = 19,

    /// <summary>The system cannot find the device specified.</summary>
    BadUnit = 20,

    /// <summary>The device is not ready.</summary>
    NotReady = 21,

    /// <summary>The device does not recognize the command.</summary>
    BadCommand = 22,

    /// <summary>Data error caused by cyclic redundancy check.</summary>
    Crc = 23,

    /// <summary>The program issued a command but the command length is incorrect.</summary>
    BadLength = 24,

    /// <summary>The drive cannot locate a specific area or track on the disk.</summary>
    Seek = 25,

    /// <summary>The specified disk cannot be accessed.</summary>
    NotDosDisk = 26,

    /// <summary>The drive cannot find the sector requested.</summary>
    SectorNotFound = 27,

    /// <summary>The printer is out of paper.</summary>
    OutOfPaper = 28,

    /// <summary>The system cannot write to the specified device.</summary>
    WriteFault = 29,

    /// <summary>The system cannot read from the specified device.</summary>
    ReadFault = 30,

    /// <summary>A device attached to the system is not functioning.</summary>
    GenFailure = 31,

    /// <summary>The process cannot access the file because another process is using it.</summary>
    SharingViolation = 32,

    /// <summary>The process cannot access the file because another process has locked a portion of it.</summary>
    LockViolation = 33,

    /// <summary>The wrong disk is in the drive.</summary>
    WrongDisk = 34,

    /// <summary>Too many files are opened for sharing.</summary>
    SharingBufferExceeded = 36,

    /// <summary>The end of the file has been reached.</summary>
    HandleEof = 38,

    /// <summary>The disk is full.</summary>
    HandleDiskFull = 39,

    /// <summary>The request is not supported.</summary>
    NotSupported = 50,

    /// <summary>The remote computer is not available.</summary>
    RemNotList = 51,

    /// <summary>A duplicate name exists on the network.</summary>
    DupName = 52,

    /// <summary>The network path was not found.</summary>
    BadNetPath = 53,

    /// <summary>The network is busy.</summary>
    NetworkBusy = 54,

    /// <summary>The specified network resource or device is no longer available.</summary>
    DevNotExist = 55,

    /// <summary>Too many commands were issued.</summary>
    TooManyCmds = 56,

    /// <summary>The file exists.</summary>
    FileExists = 80,

    /// <summary>The directory or file cannot be created.</summary>
    CannotMake = 82,

    /// <summary>The local device name is already in use.</summary>
    AlreadyAssigned = 85,

    /// <summary>The specified network password is not correct.</summary>
    InvalidPassword = 86,

    /// <summary>The parameter is incorrect.</summary>
    InvalidParameter = 87,

    /// <summary>A write fault occurred on the network.</summary>
    NetWriteFault = 88,

    /// <summary>The system cannot start another process at this time.</summary>
    NoProcSlots = 89,

    /// <summary>Cannot create another system semaphore.</summary>
    TooManySemaphores = 100,

    /// <summary>The exclusive semaphore is owned by another process.</summary>
    ExclSemAlreadyOwned = 101,

    /// <summary>The semaphore is set and cannot be closed.</summary>
    SemIsSet = 102,

    /// <summary>The semaphore cannot be set again.</summary>
    TooManySemRequests = 103,

    /// <summary>The semaphore cannot be requested at interrupt time.</summary>
    InvalidAtInterruptTime = 104,

    /// <summary>The previous ownership of this semaphore has ended.</summary>
    SemOwnerDied = 105,

    /// <summary>The limit for the number of semaphores has been reached.</summary>
    SemUserLimit = 106,

    /// <summary>The disk is in use or locked by another process.</summary>
    DriveLocked = 108,

    /// <summary>The pipe has been ended.</summary>
    BrokenPipe = 109,

    /// <summary>The system cannot open the device or file specified.</summary>
    OpenFailed = 110,

    /// <summary>The file name is too long.</summary>
    BufferOverflow = 111,

    /// <summary>There is not enough space on the disk.</summary>
    DiskFull = 112,

    /// <summary>This function is not supported on this system.</summary>
    CallNotImplemented = 120,

    /// <summary>The semaphore timeout period has expired.</summary>
    SemTimeout = 121,

    /// <summary>The data area passed to a system call is too small.</summary>
    InsufficientBuffer = 122,

    /// <summary>The filename, directory name, or volume label syntax is incorrect.</summary>
    InvalidName = 123,

    /// <summary>The system call level is not correct.</summary>
    InvalidLevel = 124,

    /// <summary>The specified module could not be found.</summary>
    ModNotFound = 126,

    /// <summary>The specified procedure could not be found.</summary>
    ProcNotFound = 127,

    /// <summary>The directory is not empty.</summary>
    DirNotEmpty = 145,

    /// <summary>The requested resource is in use.</summary>
    Busy = 170,

    /// <summary>Cannot create a file when that file already exists.</summary>
    AlreadyExists = 183,

    /// <summary>The system could not find the environment option that was entered.</summary>
    EnvVarNotFound = 203,

    /// <summary>The filename or extension is too long.</summary>
    FilenameExceedsRange = 206,

    /// <summary>All pipe instances are busy.</summary>
    PipeBusy = 231,

    /// <summary>The pipe is being closed.</summary>
    NoData = 232,

    /// <summary>No process is on the other end of the pipe.</summary>
    PipeNotConnected = 233,

    /// <summary>More data is available.</summary>
    MoreData = 234,

    /// <summary>The wait operation timed out.</summary>
    WaitTimeout = 258,

    /// <summary>No more data is available.</summary>
    NoMoreItems = 259,

    /// <summary>The directory name is invalid.</summary>
    InvalidDirectory = 267,

    /// <summary>Only part of a read or write memory request was completed.</summary>
    PartialCopy = 299,

    /// <summary>The attempt to access the address is invalid.</summary>
    InvalidAddress = 487,

    /// <summary>The requested operation requires elevation.</summary>
    ElevationRequired = 740,

    /// <summary>The I/O operation has been aborted because of either a thread exit or an application request.</summary>
    OperationAborted = 995,

    /// <summary>The overlapped I/O event is not in a signaled state.</summary>
    IoIncomplete = 996,

    /// <summary>The overlapped I/O operation is in progress.</summary>
    IoPending = 997,

    /// <summary>The access to the memory location is invalid.</summary>
    NoAccess = 998,

    /// <summary>The flags are invalid.</summary>
    InvalidFlags = 1004,

    /// <summary>An attempt was made to reference a token that does not exist.</summary>
    NoToken = 1008,

    /// <summary>The registry key has been marked for deletion.</summary>
    KeyDeleted = 1018,

    /// <summary>The element was not found.</summary>
    NotFound = 1168,

    /// <summary>The operation was canceled by the user.</summary>
    Cancelled = 1223,

    /// <summary>Not all referenced privileges or groups are assigned to the caller.</summary>
    NotAllAssigned = 1300,

    /// <summary>A required privilege is not held by the client.</summary>
    PrivilegeNotHeld = 1314,

    /// <summary>The user name or password is incorrect.</summary>
    LogonFailure = 1326,

    /// <summary>The window handle is invalid.</summary>
    InvalidWindowHandle = 1400,

    /// <summary>The menu handle is invalid.</summary>
    InvalidMenuHandle = 1401,

    /// <summary>The cursor handle is invalid.</summary>
    InvalidCursorHandle = 1402,

    /// <summary>The hook handle is invalid.</summary>
    InvalidHookHandle = 1404,

    /// <summary>The window class could not be found.</summary>
    CannotFindWindowClass = 1407,

    /// <summary>The window belongs to another thread.</summary>
    WindowOfOtherThread = 1408,

    /// <summary>The hot key is already registered.</summary>
    HotkeyAlreadyRegistered = 1409,

    /// <summary>The window class already exists.</summary>
    ClassAlreadyExists = 1410,

    /// <summary>The window class does not exist.</summary>
    ClassDoesNotExist = 1411,

    /// <summary>The thread does not have a clipboard open.</summary>
    ClipboardNotOpen = 1418,

    /// <summary>The hot key is not registered.</summary>
    HotkeyNotRegistered = 1419,

    /// <summary>There are not enough system resources to complete the requested service.</summary>
    NoSystemResources = 1450,

    /// <summary>The operation returned because the timeout period expired.</summary>
    Timeout = 1460,

    /// <summary>The RPC server is unavailable.</summary>
    RpcServerUnavailable = 1722,

    /// <summary>The remote procedure call failed.</summary>
    RpcCallFailed = 1726,
}
