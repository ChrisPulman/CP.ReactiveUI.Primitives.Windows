// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that native libraries and their functions are found in the same way on every target framework.</summary>
public sealed class NativeLibraryTests
{
    /// <summary>Defines a library which every Windows version has.</summary>
    private const string SystemLibrary = "kernel32.dll";

    /// <summary>Verifies that a library which does not exist is reported by its name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_WithAMissingLibrary_ThrowsAsync()
    {
        const string MissingLibrary = "cp-reactiveui-missing-library.dll";

        var error = await Assert.That(static () => NativeLibrary.Load(MissingLibrary)).Throws<DllNotFoundException>();

        await Assert.That(error.Message).Contains(MissingLibrary);
    }

    /// <summary>Verifies that a function is found and that a function which does not exist is reported by its name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetExport_FindsOnlyExistingFunctionsAsync()
    {
        const string MissingFunction = "MissingFunction";
        var module = NativeLibrary.Load(SystemLibrary);

        var error = await Assert.That(() => NativeLibrary.GetExport(module, MissingFunction)).Throws<EntryPointNotFoundException>();

        await Assert.That(error.Message).Contains(MissingFunction);
        await Assert.That(NativeLibrary.GetExport(module, "GetTickCount64")).IsNotEqualTo(IntPtr.Zero);
    }

    /// <summary>Verifies that a system library is the same module with and without a search path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_WithASearchPath_LoadsTheSystemLibraryAsync()
    {
        var assembly = typeof(NativeLibraryTests).Assembly;
        var module = NativeLibrary.Load(SystemLibrary);

        await Assert.That(NativeLibrary.Load(SystemLibrary, assembly, DllImportSearchPath.System32)).IsEqualTo(module);
        await Assert.That(NativeLibrary.Load(SystemLibrary, assembly, null)).IsEqualTo(module);
    }

#if NETFRAMEWORK
    /// <summary>Verifies that a library in the application directory is not loaded in place of a system library.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_FromTheSystemDirectory_IgnoresTheApplicationDirectoryAsync()
    {
        var name = $"cp-reactiveui-{Guid.NewGuid():N}.dll";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        File.Copy(Path.Combine(Environment.SystemDirectory, "version.dll"), path);
        try
        {
            await Assert.That(() => NativeLibrary.Load(name, typeof(NativeLibraryTests).Assembly, DllImportSearchPath.System32)).Throws<DllNotFoundException>();
            await Assert.That(Kernel32Api.FreeLibrary(NativeLibrary.Load(path))).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }
#endif
}
