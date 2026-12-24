// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Runs every Native AOT check and reports the result as the process exit code.</summary>
internal static class Program
{
    /// <summary>Runs the checks on a single-threaded apartment, which the clipboard requires.</summary>
    /// <returns>Zero when every check passed; otherwise, the number of failed checks.</returns>
    [STAThread]
    private static int Main()
    {
        var output = Console.Out;
        var failures = 0;
        foreach (var check in AotChecks.All)
        {
            try
            {
                output.WriteLine($"PASS {check.Name}: {check.Run()}");
            }
            catch (Exception exception)
            {
                failures++;
                output.WriteLine($"FAIL {check.Name}: {exception}");
            }
        }

        output.WriteLine($"{AotChecks.All.Count - failures} of {AotChecks.All.Count} Native AOT checks passed.");
        return failures;
    }
}
