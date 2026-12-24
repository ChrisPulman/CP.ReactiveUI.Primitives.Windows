// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies command lines that Windows splits into the same arguments again.</summary>
#if NETFRAMEWORK
public sealed class CommandLineArgumentsTests
#else
public sealed partial class CommandLineArgumentsTests
#endif
{
    /// <summary>Verifies the text of the command line and that Windows splits it into the same arguments.</summary>
    /// <param name="expected">The expected command line.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", new string[0])]
    [Arguments("a", new[] { "a" })]
    [Arguments("a b", new[] { "a", "b" })]
    [Arguments("\"\"", new[] { "" })]
    [Arguments("a \"\" b", new[] { "a", "", "b" })]
    [Arguments("\"a b\"", new[] { "a b" })]
    [Arguments("\"a\tb\" \"c\nd\" \"e\vf\"", new[] { "a\tb", "c\nd", "e\vf" })]
    [Arguments(@"C:\Folder\", new[] { @"C:\Folder\" })]
    [Arguments(@"""C:\My Folder\\""", new[] { @"C:\My Folder\" })]
    [Arguments(@"""C:\My Folder\file.txt""", new[] { @"C:\My Folder\file.txt" })]
    [Arguments(@"""a\""b""", new[] { "a\"b" })]
    [Arguments("""c "a\\\"b" d""", new[] { "c", """a\"b""", "d" })]
    [Arguments(@"""\""""", new[] { "\"" })]
    [Arguments(@"""a b\\\\"" c", new[] { @"a b\\", "c" })]
    [Arguments(@"--name=""x y""", new string[0])]
    public async Task Join_EachArgument_SurvivesSplittingAsync(string expected, string[] arguments)
    {
        if (arguments.Length == 0 && expected.Length != 0)
        {
            // Quotes inside an argument are valid too. The splitter must know them, or the other cases prove nothing.
            await Assert.That(Split(expected)).IsEquivalentTo(["--name=x y"], CollectionOrdering.Matching);
            return;
        }

        var line = CommandLineArguments.Join(arguments);

        await Assert.That(line).IsEqualTo(expected);
        await Assert.That(Split(line)).IsEquivalentTo(arguments, CollectionOrdering.Matching);
    }

    /// <summary>Verifies the form for command templates quotes every argument.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Join_AlwaysQuote_QuotesEachArgumentAsync()
    {
        string[] arguments = ["open", "%1", @"C:\"];
        var line = CommandLineArguments.Join(arguments, alwaysQuote: true);

        await Assert.That(line).IsEqualTo(@"""open"" ""%1"" ""C:\\""");
        await Assert.That(Split(line)).IsEquivalentTo(arguments, CollectionOrdering.Matching);
    }

    /// <summary>Verifies a missing list and a missing argument are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Join_Null_ThrowsAsync()
    {
        await Assert.That(static () => CommandLineArguments.Join(null!)).Throws<ArgumentNullException>();
        var failure = await Assert.That(static () => CommandLineArguments.Join("a", null!)).ThrowsExactly<ArgumentException>();

        await Assert.That(failure!.ParamName).IsEqualTo("arguments");
    }

    /// <summary>Splits arguments with the function of Windows. The first word is the program, which has other rules.</summary>
    /// <param name="line">The text after the program.</param>
    /// <returns>The arguments.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot split the line.</exception>
    private static string[] Split(string line)
    {
        var list = NativeMethods.CommandLineToArgvW($"program.exe {line}", out var count);
        if (list == IntPtr.Zero)
        {
            throw new NativeWin32Exception();
        }

        try
        {
            var arguments = new string[count - 1];
            for (var index = 0; index < arguments.Length; index++)
            {
                arguments[index] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(list, (index + 1) * IntPtr.Size))!;
            }

            return arguments;
        }
        finally
        {
            Marshal.FreeHGlobal(list);
        }
    }

    /// <summary>The native function of this test.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Splits a command line.</summary>
        /// <param name="line">The command line.</param>
        /// <param name="count">Receives the number of arguments.</param>
        /// <returns>The arguments, which the caller frees as local memory.</returns>
#if NETFRAMEWORK
        [DllImport("shell32", CharSet = CharSet.Unicode, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr CommandLineToArgvW(string line, out int count);
#else
        [LibraryImport("shell32", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial IntPtr CommandLineToArgvW(string line, out int count);
#endif
    }
}
