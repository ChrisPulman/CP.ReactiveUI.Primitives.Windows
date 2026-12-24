// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETSTANDARD2_0
namespace CP.ReactiveUI.Primitives.Windows.Integrations.Browser;

/// <summary>
/// Used to show an extended embedded web-browser. See the IOleCommandTarget
/// documentation for more information on this interface.
/// </summary>
/// <remarks>The control needs built-in COM interop, which is not available in trimmed and Native AOT applications.</remarks>
#if NETFRAMEWORK
public class ExtendedWebBrowser : WebBrowser
#else
[System.Diagnostics.CodeAnalysis.RequiresDynamicCode(BuiltInComMessage)]
[System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode(BuiltInComMessage)]
public partial class ExtendedWebBrowser : WebBrowser
#endif
{
#if !NETFRAMEWORK
    /// <summary>Explains why the control cannot be used in trimmed and Native AOT applications.</summary>
    private const string BuiltInComMessage = "The WebBrowser control needs built-in COM interop.";

#endif
    /// <inheritdoc />
    protected override WebBrowserSiteBase CreateWebBrowserSiteBase() => new ExtendedWebBrowserSite(this);

    /// <summary>The extended web browser site implementation.</summary>
#if NETFRAMEWORK
    protected class ExtendedWebBrowserSite : WebBrowserSite, IOleCommandTarget
#else
    [System.Runtime.InteropServices.Marshalling.GeneratedComClass]
    protected partial class ExtendedWebBrowserSite : WebBrowserSite, IOleCommandTarget
#endif
    {
        /// <summary>The command identifier used when a script error was shown.</summary>
        private const int OleCmdDidShowScriptError = 40;

        /// <summary>The successful operation result.</summary>
        private const int Ok = 0;

        /// <summary>The unsupported OLE command result.</summary>
        private const int OleCmmdErrENotsupported = -2_147_221_248;

        /// <summary>The document host command handler identifier.</summary>
        private static readonly Guid CGID_DocHostCommandHandler = new("F38BC242-B950-11D1-8918-00C04FC2C836");

        /// <summary>Initializes a new instance of the <see cref="ExtendedWebBrowserSite"/> class.</summary>
        /// <param name="webBrowser">The web browser.</param>
        public ExtendedWebBrowserSite(WebBrowser webBrowser)
            : base(webBrowser)
        {
        }

        /// <inheritdoc />
        int IOleCommandTarget.QueryStatus(IntPtr commandGroup, int commandCount, IntPtr commands, IntPtr commandText) =>
            OleCmmdErrENotsupported;

        /// <inheritdoc />
        int IOleCommandTarget.Exec(IntPtr commandGroup, int commandId, int commandOptions, IntPtr input, IntPtr output) =>
            commandGroup != IntPtr.Zero
            && commandId == OleCmdDidShowScriptError
            && Marshal.PtrToStructure<Guid>(commandGroup) == CGID_DocHostCommandHandler
                ? Ok
                : OleCmmdErrENotsupported;
    }
}
#endif
