// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>Defines flags for the PrintWindow function.</summary>
public enum PrintWindowFlags
{
    /// <summary>Copy the complete window.</summary>
    PW_COMPLETE = 0,

    /// <summary>Only the client area of the window is copied. By default, the entire window is copied.</summary>
    PW_CLIENTONLY = 1,

    /// <summary>Works on windows that use DirectX or DirectComposition.</summary>
    PW_RENDERFULLCONTENT = 2,
}
