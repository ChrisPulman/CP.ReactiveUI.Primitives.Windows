// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the metadata which the library gives to compilers and to the trimmer on every target framework.</summary>
public sealed class CompilerMetadataTests
{
    /// <summary>Verifies that a compiler without required members cannot call the constructor of a type which has them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_OfATypeWithRequiredMembers_NamesTheFeatureAsync()
    {
        var constructors = typeof(Kernel32Operations).GetConstructors();

        await Assert.That(constructors.Length).IsEqualTo(One);
        await Assert.That(constructors[0].GetCustomAttribute<CompilerFeatureRequiredAttribute>().FeatureName).IsEqualTo("RequiredMembers");
    }

    /// <summary>Verifies that a compiler allows an init-only member to be set only while the object is created.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Setter_OfAnInitOnlyMember_HasTheInitModifierAsync()
    {
        var setter = typeof(WindowStyleFlags).GetProperty(nameof(WindowStyleFlags.Value)).SetMethod;

        await Assert.That(setter.ReturnParameter.GetRequiredCustomModifiers()).IsEquivalentTo([typeof(IsExternalInit)]);
    }

    /// <summary>Verifies that a compiler prefers the overload which does not round fractional coordinates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Contains_WithFractionalCoordinates_HasAHigherPriorityThanTheIntegerOverloadAsync()
    {
        var fractionalOverload = typeof(NativeRectFloat).GetMethod(nameof(NativeRectFloat.Contains), [typeof(NativePointFloat)]);
        var integerOverload = typeof(NativeRectFloat).GetMethod(nameof(NativeRectFloat.Contains), [typeof(NativePoint)]);

        await Assert.That(fractionalOverload.GetCustomAttribute<OverloadResolutionPriorityAttribute>().Priority).IsGreaterThan(Zero);
        await Assert.That(integerOverload.GetCustomAttribute<OverloadResolutionPriorityAttribute>()).IsNull();
    }

    /// <summary>Verifies that a compiler knows that an object which equals a message is not null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_WithAnEqualObject_TellsThatTheObjectIsNotNullAsync()
    {
        var parameters = typeof(Msg).GetMethod(nameof(Msg.Equals), [typeof(object)]).GetParameters();

        await Assert.That(parameters[0].GetCustomAttribute<NotNullWhenAttribute>().ReturnValue).IsTrue();
    }

    /// <summary>Verifies that the trimmer keeps the constructors of a structure which is read from native memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetSystemParametersInfoForWindow_KeepsTheConstructorsOfItsStructureAsync()
    {
        var structure = typeof(DpiApi).GetMethod(nameof(DpiApi.TryGetSystemParametersInfoForWindow)).GetGenericArguments()[0];

        await Assert.That(structure.GetCustomAttribute<DynamicallyAccessedMembersAttribute>().MemberTypes)
            .IsEqualTo(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors);
    }
}
