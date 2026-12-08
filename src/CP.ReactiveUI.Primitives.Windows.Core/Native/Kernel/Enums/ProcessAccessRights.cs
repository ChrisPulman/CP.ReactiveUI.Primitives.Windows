// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

/// <summary>Process security and access rights.</summary>
[Flags]
public enum ProcessAccessRights
{
    /// <summary>No process access rights.</summary>
    None = 0,

    /// <summary>Enables usage of the process handle in the TerminateProcess function to terminate the process.</summary>
    Terminate = 1 << 0,

    /// <summary>Enables usage of the process handle in the CreateRemoteThread function to create a thread in the process.</summary>
    CreateThread = 1 << 1,

    /// <summary>Enables usage of the process handle in the SetProcessAffinityUpdateMode function to set session information.</summary>
    SetSessionId = 1 << 2,

    /// <summary>Enables usage of the process handle in the VirtualProtectEx and WriteProcessMemory functions to modify the virtual memory of the process.</summary>
    VirtualMemoryOperation = 1 << 3,

    /// <summary>Enables usage of the process handle in the ReadProcessMemory function to' read from the virtual memory of the process.</summary>
    VirtualMemoryRead = 1 << 4,

    /// <summary>Enables usage of the process handle in the WriteProcessMemory function to write to the virtual memory of the process.</summary>
    VirtualMemoryWrite = 1 << 5,

    /// <summary>Enables usage of the process handle as either the source or target process in the DuplicateHandle function to duplicate a handle.</summary>
    DuplicateHandle = 1 << 6,

    /// <summary>Enables usage of the process handle in the CreateProcess function as a parent process.</summary>
    CreateProcess = 1 << 7,

    /// <summary>Enables usage of the process handle in quota-management functions.</summary>
    SetQuota = 1 << 8,

    /// <summary>Enables usage of the process handle in the SetPriorityClass function to set the priority class of the process.</summary>
    SetInformation = 1 << 9,

    /// <summary>Enables usage of the process handle in the GetExitCodeProcess and GetPriorityClass functions to read information from the process object.</summary>
    QueryInformation = 1 << 10,

    /// <summary>Enables usage of the process handle in the SuspendThread and ResumeThread functions.</summary>
    SuspendResume = 1 << 11,

    /// <summary>Required to retrieve certain limited information about a process.</summary>
    QueryLimitedInformation = 1 << 12,

    /// <summary>Required to delete the object.</summary>
    Delete = 1 << 16,

    /// <summary>Required to read information in the security descriptor for the object.</summary>
    ReadControl = 1 << 17,

    /// <summary>Required to modify the discretionary access control list in the security descriptor for the object.</summary>
    WriteDac = 1 << 18,

    /// <summary>Required to change the owner in the security descriptor for the object.</summary>
    WriteOwner = 1 << 19,

    /// <summary>The right to use the object for synchronization. This enables a thread to wait until the object is in the signaled state.</summary>
    Synchronize = 1 << 20,

    /// <summary>Combined value for all process access rights exposed by this enum.</summary>
    All =
        Terminate
        | CreateThread
        | SetSessionId
        | VirtualMemoryOperation
        | VirtualMemoryRead
        | VirtualMemoryWrite
        | DuplicateHandle
        | CreateProcess
        | SetQuota
        | SetInformation
        | QueryInformation
        | SuspendResume
        | QueryLimitedInformation
        | Delete
        | ReadControl
        | WriteDac
        | WriteOwner
        | Synchronize,
}
