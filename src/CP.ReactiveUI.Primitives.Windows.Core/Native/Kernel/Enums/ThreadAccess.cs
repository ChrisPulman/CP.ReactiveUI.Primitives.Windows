// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

/// <summary>Thread access rights.</summary>
[Flags]
public enum ThreadAccess
{
    /// <summary>The TERMINATE value.</summary>
    None = 0,

    /// <summary>The TERMINATE value.</summary>
    TERMINATE = 1 << 0,

    /// <summary>SUSPEND RESUME.</summary>
    SUSPEND_RESUME = 1 << 1,

    /// <summary>GET CONTEXT.</summary>
    GET_CONTEXT = 1 << 3,

    /// <summary>SET CONTEXT.</summary>
    SET_CONTEXT = 1 << 4,

    /// <summary>SET INFORMATION.</summary>
    SET_INFORMATION = 1 << 5,

    /// <summary>QUERY INFORMATION.</summary>
    QUERY_INFORMATION = 1 << 6,

    /// <summary>SET THREAD TOKEN.</summary>
    SET_THREAD_TOKEN = 1 << 7,

    /// <summary>The IMPERSONATE value.</summary>
    IMPERSONATE = 1 << 8,

    /// <summary>DIRECT IMPERSONATION.</summary>
    DIRECT_IMPERSONATION = 1 << 9,
}
