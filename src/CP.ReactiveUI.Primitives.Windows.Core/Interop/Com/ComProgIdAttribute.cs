// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace CP.ReactiveUI.Primitives.Windows.Interop.Com;

/// <summary>An attribute to specify the ProgID of the COM class to create.</summary>
[System.Diagnostics.DebuggerDisplay("ComProgIdAttribute: {Value}")]
[AttributeUsage(AttributeTargets.Interface, AllowMultiple = false, Inherited = true)]
public sealed class ComProgIdAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Interop.Com.ComProgIdAttribute" /> class.</summary>
    /// <param name="value">The COM ProgID.</param>
    public ComProgIdAttribute(string value) => Value = value;

    /// <summary>Gets the COM ProgID.</summary>
    public string Value { get; }

    /// <summary>Extracts the attribute from the specified type.</summary>
    /// <param name="interfaceType">
    /// The interface type.
    /// </param>
    /// <returns>
    /// The <see cref="T:CP.ReactiveUI.Primitives.Windows.Interop.Com.ComProgIdAttribute" />.
    /// </returns>
    /// <exception cref="T:System.ArgumentNullException">
    /// <paramref name="interfaceType" /> is <see langword="null" />.
    /// </exception>
    public static ComProgIdAttribute GetAttribute([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] Type interfaceType)
    {
        Throw.IfNull(interfaceType);
        var attributeType = typeof(ComProgIdAttribute);
        var attributes = interfaceType.GetCustomAttributes(attributeType, inherit: false);
        if (attributes.Length != 0)
        {
            return (ComProgIdAttribute)attributes[0];
        }

        foreach (var inheritedInterface in interfaceType.GetInterfaces())
        {
            attributes = inheritedInterface.GetCustomAttributes(attributeType, inherit: false);
            if (attributes.Length != 0)
            {
                return (ComProgIdAttribute)attributes[0];
            }
        }

        return null;
    }
}
