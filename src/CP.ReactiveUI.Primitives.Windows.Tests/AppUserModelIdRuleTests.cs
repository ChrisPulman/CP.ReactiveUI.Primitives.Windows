// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the rule for an Application User Model ID.</summary>
public sealed class AppUserModelIdRuleTests
{
    /// <summary>Verifies valid IDs are accepted, also with the largest length.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Validate_ValidIds_DoesNotThrowAsync()
    {
        await Assert.That(static () => AppUserModelIdRule.Validate("Company.Product.Part.1", "id")).ThrowsNothing();
        await Assert.That(static () => AppUserModelIdRule.Validate(new('x', AppUserModelIdRule.MaximumLength), "id")).ThrowsNothing();
    }

    /// <summary>Verifies invalid IDs are refused with the name of the parameter.</summary>
    /// <param name="applicationId">The ID.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments("Company Product")]
    [Arguments("Company.Product\t")]
    public async Task Validate_InvalidId_ThrowsAsync(string applicationId)
    {
        var failure = await Assert.That(() => AppUserModelIdRule.Validate(applicationId, "id")).Throws<ArgumentException>();

        await Assert.That(failure!.ParamName).IsEqualTo("id");
    }

    /// <summary>Verifies a missing ID and an ID that is one character too long are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Validate_MissingOrLongId_ThrowsAsync()
    {
        await Assert.That(static () => AppUserModelIdRule.Validate(null, "id")).Throws<ArgumentNullException>();
        await Assert.That(static () => AppUserModelIdRule.Validate(new('x', AppUserModelIdRule.MaximumLength + 1), "id")).ThrowsExactly<ArgumentException>();
    }
}
