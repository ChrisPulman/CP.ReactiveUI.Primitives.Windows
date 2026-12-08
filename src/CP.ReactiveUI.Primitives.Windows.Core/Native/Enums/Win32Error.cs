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
}
