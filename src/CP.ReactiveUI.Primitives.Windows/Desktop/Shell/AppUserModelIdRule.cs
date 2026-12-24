// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
#endif

/// <summary>Knows the rule for an Application User Model ID, which windows, jump lists and shortcuts share.</summary>
internal static class AppUserModelIdRule
{
    /// <summary>The largest number of characters.</summary>
    internal const int MaximumLength = 128;

    /// <summary>Throws when a text is not a valid Application User Model ID.</summary>
    /// <param name="applicationId">The ID.</param>
    /// <param name="parameterName">The name of the parameter that has the ID.</param>
    /// <exception cref="ArgumentNullException">The ID is null.</exception>
    /// <exception cref="ArgumentException">The ID is empty, has white space, or is longer than <see cref="MaximumLength"/>.</exception>
    internal static void Validate(string? applicationId, string parameterName)
    {
        Throw.IfNullOrWhiteSpace(applicationId, parameterName);
        if (applicationId!.Length > MaximumLength)
        {
            throw new ArgumentException($"An Application User Model ID has at most {MaximumLength} characters.", parameterName);
        }

        foreach (var character in applicationId)
        {
            if (char.IsWhiteSpace(character))
            {
                throw new ArgumentException("An Application User Model ID has no white space.", parameterName);
            }
        }
    }
}
