// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Checks the Authenticode signature of every DLL and EXE inside the NuGet packages of a folder: it must match the file and
// come from the expected certificate. "dotnet nuget verify" checks only the signature of the package around these files.
// Usage: dotnet run tools/check-signatures.cs -- <packages folder> <SHA-256 fingerprint of the certificate> [--timestamped]
#:package System.Security.Cryptography.Pkcs@11.0.1

using System.Buffers.Binary;
using System.Formats.Asn1;
using System.IO.Compression;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

const string IndirectDataContent = "1.3.6.1.4.1.311.2.1.4";
const string TimestampAttribute = "1.3.6.1.4.1.311.3.3.1";

if (args is not ([_, _] or [_, _, "--timestamped"]))
{
    Console.Error.WriteLine("Usage: dotnet run tools/check-signatures.cs -- <packages folder> <SHA-256 fingerprint> [--timestamped]");
    return 2;
}

var (fingerprint, timestamped) = (args[1], args.Length == 3);
var packages = Directory.GetFiles(args[0], "*.nupkg").Order(StringComparer.Ordinal).ToArray();
if (packages.Length == 0)
{
    Console.Error.WriteLine($"No *.nupkg file was found in {Path.GetFullPath(args[0])}.");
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
    var name = Path.GetFileName(path);
    try
    {
        using var archive = ZipFile.OpenRead(path);
        var images = archive.Entries.Where(static entry => Path.GetExtension(entry.Name).ToUpperInvariant() is ".DLL" or ".EXE").ToArray();
        var valid = images.Count(image => IsValid(name, image));
        Console.WriteLine($"{name}: {valid} of {images.Length} DLL and EXE files have a valid signature.");
        return images.Length > 0 && valid == images.Length;
    }
    catch (InvalidDataException exception)
    {
        // "dotnet nuget verify" reports such a file, but its exit code is 0.
        Console.Error.WriteLine($"{name}: {exception.Message}");
        return false;
    }
}

bool IsValid(string package, ZipArchiveEntry entry)
{
    try
    {
        using var content = entry.Open();
        using var image = new MemoryStream();
        content.CopyTo(image);
        CheckImage(image.ToArray());
        return true;
    }
    catch (Exception exception) when (exception is CryptographicException or InvalidDataException or BadImageFormatException or AsnContentException)
    {
        Console.Error.WriteLine($"{package}: {entry.FullName}: {exception.Message}");
        return false;
    }
}

void CheckImage(byte[] image)
{
    using var reader = new PEReader(new MemoryStream(image));
    var header = reader.PEHeaders.PEHeader ?? throw new InvalidDataException("The file is not a PE image.");
    var (start, size) = (header.CertificateTableDirectory.RelativeVirtualAddress, header.CertificateTableDirectory.Size);
    if (size == 0)
    {
        throw new InvalidDataException("The file is not signed.");
    }

    if (start + size != image.Length)
    {
        throw new InvalidDataException("The signature is not at the end of the file.");
    }

    // The signature follows an eight-byte header, which starts with the length of both.
    var signature = new SignedCms();
    signature.Decode(image.AsSpan(start, BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(start)))[8..]);
    signature.CheckSignature(verifySignatureOnly: true);
    if (signature.ContentInfo.ContentType.Value != IndirectDataContent)
    {
        throw new InvalidDataException("The signature is not an Authenticode signature.");
    }

    // The hash covers the file without its checksum, the location of the signature, and the signature itself.
    var checksum = reader.PEHeaders.PEHeaderStartOffset + 64;
    var location = reader.PEHeaders.PEHeaderStartOffset + (header.Magic == PEMagic.PE32Plus ? 144 : 128);
    var (algorithm, expected) = ReadDigest(signature.ContentInfo.Content);
    using var hash = IncrementalHash.CreateHash(algorithm);
    hash.AppendData(image, 0, checksum);
    hash.AppendData(image.AsSpan((checksum + 4)..location));
    hash.AppendData(image.AsSpan((location + 8)..start));
    if (!hash.GetHashAndReset().AsSpan().SequenceEqual(expected))
    {
        throw new InvalidDataException("The file was changed after it was signed.");
    }

    var signer = signature.SignerInfos[0];
    var actual = signer.Certificate?.GetCertHashString(HashAlgorithmName.SHA256);
    if (!string.Equals(actual, fingerprint, StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidDataException($"The file is signed by another certificate ({actual}).");
    }

    if (timestamped && !HasTimestamp(signer))
    {
        throw new InvalidDataException("The signature has no valid timestamp.");
    }
}

// The signed content is a pair: the type of the file, and its hash with the algorithm.
static (HashAlgorithmName Algorithm, byte[] Hash) ReadDigest(byte[] content)
{
    var data = new AsnReader(content, AsnEncodingRules.DER).ReadSequence();
    _ = data.ReadEncodedValue();
    var digest = data.ReadSequence();
    var algorithm = Oid.FromOidValue(digest.ReadSequence().ReadObjectIdentifier(), OidGroup.HashAlgorithm);
    return (new(algorithm.FriendlyName!.ToUpperInvariant()), digest.ReadOctetString());
}

static bool HasTimestamp(SignerInfo signer) =>
    signer.UnsignedAttributes
        .Cast<CryptographicAttributeObject>()
        .Where(static attribute => attribute.Oid.Value == TimestampAttribute)
        .Any(attribute => Rfc3161TimestampToken.TryDecode(attribute.Values[0].RawData, out var token, out _)
            && token.VerifySignatureForSignerInfo(signer, out _));
