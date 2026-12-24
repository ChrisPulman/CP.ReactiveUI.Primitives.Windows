// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests Software Installation Tests behavior.</summary>
public class SoftwareInstallationTests
{
    /// <summary>Tests Installed Software.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Test_InstalledSoftwareAsync()
    {
        List<SoftwareDetails> software = [];
        foreach (var softwareDetails in InstallationInformation.InstalledSoftware())
        {
            software.Add(softwareDetails);
        }

        software.Sort(static (left, right) => string.CompareOrdinal(left.DisplayName, right.DisplayName));

        await Assert.That(software.Count > 0).IsTrue();
        foreach (var softwareDetails in software)
        {
            TestLogging.Write(softwareDetails);
            if (!string.IsNullOrEmpty(softwareDetails.HelpLink))
            {
                TestLogging.Write("Help - {0}", softwareDetails.HelpLink);
            }
        }
    }
}
