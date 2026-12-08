// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media.Enums;
#endif
/// <summary>Default system sounds.</summary>
public enum SystemSounds
{
    /// <summary>Sound/event that is associated with the Windows "Information" alert type.</summary>
    SystemAsterisk = 0,
    /// <summary>Sound/event that is associated with the Windows "default" alert type.</summary>
    SystemDefault = 1,
    /// <summary>Sound/event that is associated with the Windows "Exclamation" alert type.</summary>
    SystemExclamation = 2,
    /// <summary>Sound/event that is associated with the Windows "Exit" alert type.</summary>
    SystemExit = 3,
    /// <summary>Sound/event that is associated with the Windows "Hand" alert type.</summary>
    SystemHand = 4,
    /// <summary>Sound/event that is associated with the Windows "Question" alert type.</summary>
    SystemQuestion = 5,
    /// <summary>Sound/event that is associated with the Windows "Start".</summary>
    SystemStart = 6,
    /// <summary>Sound/event that is associated with the Windows "Welcome".</summary>
    SystemWelcome = 7,
}
