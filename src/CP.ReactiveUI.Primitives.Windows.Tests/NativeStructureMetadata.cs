// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETFRAMEWORK
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Calculates the native layout of the structures of an assembly for any process architecture, without loading them.</summary>
internal sealed class NativeStructureMetadata : IDisposable
{
    /// <summary>The assembly file.</summary>
    private readonly PEReader _image;

    /// <summary>The metadata of the assembly.</summary>
    private readonly MetadataReader _metadata;

    /// <summary>Initializes a new instance of the <see cref="NativeStructureMetadata"/> class.</summary>
    /// <param name="assembly">The assembly.</param>
    internal NativeStructureMetadata(Assembly assembly)
    {
        _image = new(File.OpenRead(assembly.Location));
        _metadata = _image.GetMetadataReader();
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _image.Dispose();

    /// <summary>Gets the names of the fields of a structure in the order of their declaration.</summary>
    /// <param name="structureName">The name of the structure without its namespace.</param>
    /// <returns>The field names.</returns>
    internal List<string> GetFieldNames(string structureName)
    {
        List<string> names = [];
        foreach (var field in GetFields(Find(structureName)))
        {
            names.Add(_metadata.GetString(field.Name));
        }

        return names;
    }

    /// <summary>Describes the layout that a C compiler gives a structure.</summary>
    /// <param name="structureName">The name of the structure without its namespace.</param>
    /// <param name="pointerSize">The number of bytes of a pointer.</param>
    /// <returns>The field offsets and the size.</returns>
    internal string Describe(string structureName, int pointerSize)
    {
        List<int> offsets = [];
        var (size, _) = Measure(Find(structureName), pointerSize, offsets);
        return $"{string.Join(' ', offsets)} = {size}";
    }

    /// <summary>Gets the calling conventions of the function pointers that a type keeps.</summary>
    /// <param name="typeName">The name of the type without its namespace.</param>
    /// <returns>The calling conventions by field name.</returns>
    internal Dictionary<string, SignatureCallingConvention> GetFunctionPointers(string typeName)
    {
        Dictionary<string, SignatureCallingConvention> conventions = [with(StringComparer.Ordinal)];
        foreach (var field in GetFields(Find(typeName)))
        {
            var signature = _metadata.GetBlobReader(field.Signature);
            _ = signature.ReadSignatureHeader();
            if (signature.ReadSignatureTypeCode() == SignatureTypeCode.FunctionPointer)
            {
                conventions.Add(_metadata.GetString(field.Name), signature.ReadSignatureHeader().CallingConvention);
            }
        }

        return conventions;
    }

    /// <summary>Moves a position to the next multiple of an alignment.</summary>
    /// <param name="position">The position.</param>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The aligned position.</returns>
    private static int Align(int position, int alignment) => (position + alignment - 1) / alignment * alignment;

    /// <summary>Finds a structure.</summary>
    /// <param name="structureName">The name of the structure without its namespace.</param>
    /// <returns>The structure.</returns>
    /// <exception cref="InvalidOperationException">The assembly does not have the structure.</exception>
    private TypeDefinition Find(string structureName)
    {
        foreach (var handle in _metadata.TypeDefinitions)
        {
            var type = _metadata.GetTypeDefinition(handle);
            if (_metadata.StringComparer.Equals(type.Name, structureName))
            {
                return type;
            }
        }

        throw new InvalidOperationException($"The structure {structureName} does not exist.");
    }

    /// <summary>Gets the instance fields of a structure in the order of their declaration.</summary>
    /// <param name="type">The structure.</param>
    /// <returns>The fields.</returns>
    private List<FieldDefinition> GetFields(TypeDefinition type)
    {
        List<FieldDefinition> fields = [];
        foreach (var handle in type.GetFields())
        {
            var field = _metadata.GetFieldDefinition(handle);
            if ((field.Attributes & FieldAttributes.Static) == 0)
            {
                fields.Add(field);
            }
        }

        return fields;
    }

    /// <summary>Places the fields of a structure at their natural alignment.</summary>
    /// <param name="type">The structure.</param>
    /// <param name="pointerSize">The number of bytes of a pointer.</param>
    /// <param name="offsets">Receives the field offsets.</param>
    /// <returns>The size and the alignment of the structure.</returns>
    private (int Size, int Alignment) Measure(TypeDefinition type, int pointerSize, List<int> offsets)
    {
        var position = 0;
        var largestAlignment = 1;
        foreach (var field in GetFields(type))
        {
            var (size, alignment) = MeasureField(field, pointerSize);
            position = Align(position, alignment);
            offsets.Add(position);
            position += size;
            largestAlignment = Math.Max(largestAlignment, alignment);
        }

        return (Align(position, largestAlignment), largestAlignment);
    }

    /// <summary>Gets the size and the alignment of a field.</summary>
    /// <param name="field">The field.</param>
    /// <param name="pointerSize">The number of bytes of a pointer.</param>
    /// <returns>The size and the alignment.</returns>
    /// <exception cref="NotSupportedException">The field has a type that no Citrix structure uses.</exception>
    private (int Size, int Alignment) MeasureField(FieldDefinition field, int pointerSize)
    {
        var signature = _metadata.GetBlobReader(field.Signature);
        _ = signature.ReadSignatureHeader();
        var code = signature.ReadSignatureTypeCode();
        return code switch
        {
            SignatureTypeCode.Byte => (sizeof(byte), sizeof(byte)),
            SignatureTypeCode.Int32 or SignatureTypeCode.UInt32 => (sizeof(int), sizeof(int)),
            SignatureTypeCode.Int64 => (sizeof(long), sizeof(long)),
            SignatureTypeCode.IntPtr => (pointerSize, pointerSize),
            SignatureTypeCode.String => MeasureString(field, pointerSize),
            SignatureTypeCode.TypeHandle => Measure(_metadata.GetTypeDefinition((TypeDefinitionHandle)signature.ReadTypeHandle()), pointerSize, []),
            _ => throw new NotSupportedException($"The field type {code} is not supported."),
        };
    }

    /// <summary>Gets the size and the alignment of a string field.</summary>
    /// <param name="field">The field.</param>
    /// <param name="pointerSize">The number of bytes of a pointer.</param>
    /// <returns>The size and the alignment.</returns>
    private (int Size, int Alignment) MeasureString(FieldDefinition field, int pointerSize)
    {
        var descriptor = _metadata.GetBlobReader(field.GetMarshallingDescriptor());
        return (UnmanagedType)descriptor.ReadByte() == UnmanagedType.ByValTStr
            ? (descriptor.ReadCompressedInteger() * sizeof(char), sizeof(char))
            : (pointerSize, pointerSize);
    }
}
#endif
