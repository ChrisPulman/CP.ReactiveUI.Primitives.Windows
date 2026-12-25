// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the balloon of a notification icon.</summary>
public sealed class NotificationBalloonTests
{
    /// <summary>Verifies the initial values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_Texts_HasInitialValuesAsync()
    {
        NotificationBalloon balloon = new(string.Empty, "text");

        await Assert.That(balloon.Title).IsEmpty();
        await Assert.That(balloon.Text).IsEqualTo("text");
        await Assert.That(balloon.Icon).IsEqualTo(NotificationBalloonIcon.None);
        await Assert.That(balloon.CustomIcon).IsNull();
        await Assert.That(balloon.IsLargeIcon).IsFalse();
        await Assert.That(balloon.IsSilent).IsFalse();
        await Assert.That(balloon.IsRealTime).IsFalse();
        await Assert.That(balloon.RespectsQuietTime).IsTrue();
    }

    /// <summary>Verifies the required texts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_MissingText_ThrowsAsync()
    {
        await Assert.That(static () => new NotificationBalloon(null!, "text")).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new NotificationBalloon("title", null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new NotificationBalloon("title", string.Empty)).ThrowsExactly<ArgumentException>();
    }
}
