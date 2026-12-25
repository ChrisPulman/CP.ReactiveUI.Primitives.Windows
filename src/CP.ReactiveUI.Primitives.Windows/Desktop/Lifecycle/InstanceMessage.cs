// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>
/// Defines the messages between a later start and the running instance. The running instance sends a greeting with its process
/// identifier. The later start sends the length of its data and the data. The running instance then sends one byte.
/// All numbers are little endian.
/// </summary>
internal static class InstanceMessage
{
    /// <summary>The first number of the greeting.</summary>
    internal const int Signature = 0x31495343;

    /// <summary>The answer of the running instance after it received the data.</summary>
    internal const byte Acknowledgement = 6;

    /// <summary>The largest data of a later start, in bytes.</summary>
    internal const int MaximumLength = 0x100000;

    /// <summary>Creates the greeting of the running instance.</summary>
    /// <param name="processId">The identifier of this process.</param>
    /// <returns>The message.</returns>
    internal static byte[] CreateGreeting(int processId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Signature);
        writer.Write(processId);
        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Creates the message of a later start: the length and the data.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="workingDirectory">The working directory.</param>
    /// <param name="processId">The identifier of this process.</param>
    /// <returns>The message.</returns>
    /// <exception cref="ArgumentException">An argument is <see langword="null" />, or the arguments are too long.</exception>
    internal static byte[] Create(IReadOnlyList<string> arguments, string workingDirectory, int processId)
    {
        using var stream = new MemoryStream();

        // Windows allows names of files that are not valid Unicode. The default encoding of the writer throws an exception for them.
        using var writer = new BinaryWriter(stream, Encoding.UTF8);
        writer.Write(0);
        writer.Write(processId);
        writer.Write(workingDirectory);
        writer.Write(arguments.Count);
        foreach (var argument in arguments)
        {
            writer.Write(argument ?? throw new ArgumentException("An argument is null.", nameof(arguments)));
        }

        writer.Flush();
        var length = checked((int)stream.Length) - sizeof(int);
        if (length > MaximumLength)
        {
            throw new ArgumentException("The arguments are longer than one MiB.", nameof(arguments));
        }

        stream.Position = 0;
        writer.Write(length);
        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Reads the length of the data.</summary>
    /// <param name="prefix">The four bytes before the data.</param>
    /// <returns>The length.</returns>
    /// <exception cref="InvalidDataException">The length is not allowed.</exception>
    internal static int ReadLength(byte[] prefix)
    {
        using var reader = new BinaryReader(new MemoryStream(prefix));
        var length = reader.ReadInt32();
        return length is > 0 and <= MaximumLength ? length : throw new InvalidDataException("The length of the data is not allowed.");
    }

    /// <summary>Reads the data of a later start.</summary>
    /// <param name="data">The data.</param>
    /// <returns>The later start.</returns>
    /// <exception cref="InvalidDataException">The data does not follow the format.</exception>
    /// <exception cref="EndOfStreamException">The data is too short.</exception>
    /// <exception cref="FormatException">The length of a text does not follow the format.</exception>
    internal static InstanceActivation Read(byte[] data)
    {
        using var stream = new MemoryStream(data);
        using var reader = new BinaryReader(stream);
        var processId = reader.ReadInt32();
        var workingDirectory = reader.ReadString();
        var count = reader.ReadInt32();
        var arguments = new List<string>();
        for (var index = 0; index < count; index++)
        {
            arguments.Add(reader.ReadString());
        }

        return arguments.Count == count && stream.Position == stream.Length
            ? new(arguments.AsReadOnly(), workingDirectory, processId)
            : throw new InvalidDataException("The number of the arguments is wrong.");
    }
}
