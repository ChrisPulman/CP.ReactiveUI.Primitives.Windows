// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Native.Extensions;

/// <summary>Some enum extensions used throughout the code.</summary>
public static class EnumExtensions
{
    /// <summary>Provides extension members for the target value.</summary>
    /// <param name="enumVal">The target value.</param>
    extension(Enum enumVal)
    {
        /// <summary>Get an attribute of a certain type, placed upon an enum value.</summary>
        /// <param name="attributeType">The attribute type to retrieve.</param>
        /// <returns>The matching attribute, or null when the value does not have it, is undefined, or combines several flags.</returns>
        public Attribute GetAttributeOfType(Type attributeType)
        {
            Throw.IfNull(enumVal);
            Throw.IfNull(attributeType);
            var field = enumVal.GetType().GetField(enumVal.ToString());
            return field is null ? null : Attribute.GetCustomAttribute(field, attributeType, inherit: false);
        }

        /// <summary>Get the description of an enum.</summary>
        /// <returns>The enum description, or null when no description attribute exists.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string GetEnumDescription() =>
            (
                (DescriptionAttribute)enumVal.GetAttributeOfType(typeof(DescriptionAttribute)))?.Description;
    }
}
