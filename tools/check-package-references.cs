// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Checks that the NuGet packages of a folder name the .NET Framework assemblies that their public members use. NuGet adds these
// assemblies to the project that uses the package. When one is missing, the compiler stops there with CS0012.
// Usage: dotnet run tools/check-package-references.cs -- <packages folder>

using System.Collections.Immutable;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

if (args is not [var folder])
{
    Console.Error.WriteLine("Usage: dotnet run tools/check-package-references.cs -- <packages folder>");
    return 2;
}

var packages = Directory.GetFiles(folder, "*.nupkg").Order(StringComparer.Ordinal).ToArray();
if (packages.Length == 0)
{
    Console.Error.WriteLine($"No *.nupkg file was found in {Path.GetFullPath(folder)}.");
    return 2;
}

var passed = true;
foreach (var package in packages)
{
    passed &= CheckPackage(package);
}

return passed ? 0 : 1;

bool CheckPackage(string path)
{
    using var archive = ZipFile.OpenRead(path);
    using var manifest = archive.Entries.Single(static entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).Open();
    var declared = XDocument.Load(manifest).Descendants().Where(static element => element.Name.LocalName == "frameworkAssembly").ToArray();
    var libraries = archive.Entries.Where(static entry => entry.FullName.StartsWith("lib/net4", StringComparison.Ordinal) && entry.Name.EndsWith(".dll", StringComparison.Ordinal)).ToArray();
    var complete = libraries.Length > 0;
    foreach (var library in libraries)
    {
        var framework = library.FullName.Split('/')[1];
        var names = declared.Where(element => AppliesTo(element, framework)).Select(static element => element.Attribute("assemblyName")!.Value);
        var missing = FindFrameworkAssemblies(library).Except(names).ToArray();
        complete &= missing.Length == 0;
        if (missing.Length > 0)
        {
            Console.Error.WriteLine($"{Path.GetFileName(path)}: {library.FullName} needs {string.Join(", ", missing)}. Add a Reference item to the project.");
        }
    }

    Console.WriteLine($"{Path.GetFileName(path)}: {libraries.Length} .NET Framework libraries, {(complete ? "all assemblies are named" : "not complete")}.");
    return complete;
}

// The manifest writes ".NETFramework4.7.1" for the folder "net471", and nothing for all frameworks.
static bool AppliesTo(XElement assembly, string framework) =>
    assembly.Attribute("targetFramework") is not { Value: var targets }
    || targets.Split(',').Any(target => target.Trim().Replace(".NETFramework", "net").Replace(".", string.Empty) == framework);

static SortedSet<string> FindFrameworkAssemblies(ZipArchiveEntry library)
{
    using var content = library.Open();
    using var image = new MemoryStream();
    content.CopyTo(image);
    using var file = new PEReader(ImmutableArray.Create(image.ToArray()));
    var metadata = file.GetMetadataReader();
    var types = new FrameworkTypes();
    foreach (var type in metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Where(type => IsVisible(metadata, type)))
    {
        types.Add(metadata, type.BaseType);
        foreach (var item in type.GetInterfaceImplementations())
        {
            types.Add(metadata, metadata.GetInterfaceImplementation(item).Interface);
        }

        foreach (var field in type.GetFields().Select(metadata.GetFieldDefinition).Where(static field => IsVisibleMember((int)field.Attributes)))
        {
            _ = field.DecodeSignature(types, null);
        }

        foreach (var method in type.GetMethods().Select(metadata.GetMethodDefinition).Where(static method => IsVisibleMember((int)method.Attributes)))
        {
            _ = method.DecodeSignature(types, null);
        }
    }

    // The WPF elements implement an interface of this assembly, and the compiler reads all interfaces of an argument.
    if (types.Assemblies.Contains("PresentationFramework"))
    {
        _ = types.Assemblies.Add("System.Xaml");
    }

    return types.Assemblies;
}

static bool IsVisible(MetadataReader metadata, TypeDefinition type) => (type.Attributes & TypeAttributes.VisibilityMask) switch
{
    TypeAttributes.Public => true,
    TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem => IsVisible(metadata, metadata.GetTypeDefinition(type.GetDeclaringType())),
    _ => false,
};

// Fields and methods have the same numbers for their access.
static bool IsVisibleMember(int attributes) => (MethodAttributes)(attributes & (int)MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;

/// <summary>Collects the .NET Framework assemblies of all types in a signature.</summary>
internal sealed class FrameworkTypes : ISignatureTypeProvider<bool, object?>
{
    /// <summary>The key tokens of the assemblies of .NET Framework.</summary>
    private static readonly string[] Tokens = ["B77A5C561934E089", "B03F5F7F11D50A3A", "31BF3856AD364E35"];

    /// <summary>The version of all assemblies of .NET Framework 4. A package with the same key has another one.</summary>
    private static readonly Version FrameworkVersion = new(4, 0, 0, 0);

    /// <summary>Gets the names, without the assemblies that every project has.</summary>
    public SortedSet<string> Assemblies { get; } = new(StringComparer.Ordinal);

    /// <summary>Adds the assemblies of a base type or an interface.</summary>
    public void Add(MetadataReader reader, EntityHandle type)
    {
        if (type.Kind == HandleKind.TypeReference)
        {
            _ = GetTypeFromReference(reader, (TypeReferenceHandle)type, 0);
        }
        else if (type.Kind == HandleKind.TypeSpecification)
        {
            _ = GetTypeFromSpecification(reader, null, (TypeSpecificationHandle)type, 0);
        }
    }

    public bool GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var scope = reader.GetTypeReference(handle).ResolutionScope;
        if (scope.Kind == HandleKind.TypeReference)
        {
            return GetTypeFromReference(reader, (TypeReferenceHandle)scope, rawTypeKind);
        }

        if (scope.Kind != HandleKind.AssemblyReference)
        {
            return false;
        }

        var assembly = reader.GetAssemblyReference((AssemblyReferenceHandle)scope);
        var name = reader.GetString(assembly.Name);
        return assembly.Version == FrameworkVersion
            && Tokens.Contains(Convert.ToHexString(reader.GetBlobBytes(assembly.PublicKeyOrToken)))
            && name is not ("mscorlib" or "System" or "System.Core")
            && Assemblies.Add(name);
    }

    public bool GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, context);

    // The reader has visited all parts of a composed type before it calls one of these.
    public bool GetArrayType(bool elementType, ArrayShape shape) => elementType;

    public bool GetByReferenceType(bool elementType) => elementType;

    public bool GetFunctionPointerType(MethodSignature<bool> signature) => signature.ReturnType;

    public bool GetGenericInstantiation(bool genericType, ImmutableArray<bool> typeArguments) => genericType;

    public bool GetGenericMethodParameter(object? context, int index) => false;

    public bool GetGenericTypeParameter(object? context, int index) => false;

    public bool GetModifiedType(bool modifier, bool unmodifiedType, bool isRequired) => unmodifiedType;

    public bool GetPinnedType(bool elementType) => elementType;

    public bool GetPointerType(bool elementType) => elementType;

    public bool GetPrimitiveType(PrimitiveTypeCode typeCode) => false;

    public bool GetSZArrayType(bool elementType) => elementType;

    public bool GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => false;
}
