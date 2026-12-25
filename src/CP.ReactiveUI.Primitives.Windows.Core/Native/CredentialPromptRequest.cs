// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>The content of the credential dialog.</summary>
/// <param name="Caption">The title, or null.</param>
/// <param name="Message">The text above the fields, or null.</param>
/// <param name="PreviousError">The Windows error whose text the dialog shows, or zero.</param>
/// <param name="Input">The packed credential that fills the fields, or an empty array.</param>
internal readonly record struct CredentialPromptRequest(string? Caption, string? Message, int PreviousError, byte[] Input);
