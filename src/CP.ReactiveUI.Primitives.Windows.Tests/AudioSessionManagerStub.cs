// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Media.Audio;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents a list of sessions as the native session manager of an audio device.</summary>
internal sealed unsafe class AudioSessionManagerStub : IDisposable
{
    /// <summary>The number of slots in the method table of the manager.</summary>
    private const int ManagerSlots = 10;

    /// <summary>The number of slots in the method table of the list.</summary>
    private const int ListSlots = 5;

    /// <summary>The list.</summary>
    private readonly ComObjectStub _list;

    /// <summary>Initializes a new instance of the <see cref="AudioSessionManagerStub"/> class.</summary>
    /// <param name="sessions">The sessions, which the stub disposes.</param>
    internal AudioSessionManagerStub(params AudioSessionStub[] sessions)
    {
        Sessions = sessions;
        OpenListCall openList = OpenList;
        CountCall count = Count;
        ItemCall item = Item;
        Object = new(IAudioSessionManager2.IID_Guid, ManagerSlots, (Five, openList));
        _list = new(IAudioSessionEnumerator.IID_Guid, ListSlots, (Three, count), (Four, item));
    }

    /// <summary>Opens the list.</summary>
    /// <param name="self">The manager.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int OpenListCall(IntPtr self, IntPtr* result);

    /// <summary>Counts the sessions.</summary>
    /// <param name="self">The list.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CountCall(IntPtr self, int* result);

    /// <summary>Gets a session.</summary>
    /// <param name="self">The list.</param>
    /// <param name="index">The position.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ItemCall(IntPtr self, int index, IntPtr* result);

    /// <summary>Gets the native object.</summary>
    internal ComObjectStub Object { get; }

    /// <summary>Gets the sessions.</summary>
    internal AudioSessionStub[] Sessions { get; }

    /// <summary>Gets the failures by the name of the method. The first session has the failure of <see cref="IAudioSessionEnumerator.GetSession"/>.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <summary>Gets a value indicating whether every reference that the code under test got is released.</summary>
    internal bool IsReleased => Object.References == 1 && _list.References == 1 && Array.TrueForAll(Sessions, static session => session.IsReleased);

    /// <inheritdoc />
    public void Dispose()
    {
        Object.Dispose();
        _list.Dispose();
        Array.ForEach(Sessions, static session => session.Dispose());
    }

    /// <summary>Opens the list.</summary>
    /// <param name="self">The manager.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int OpenList(IntPtr self, IntPtr* result)
    {
        var status = GetStatus(nameof(IAudioSessionManager2.GetSessionEnumerator));
        if (status == 0)
        {
            *result = _list.Pointer;
            _ = Marshal.AddRef(_list.Pointer);
        }

        return status;
    }

    /// <summary>Counts the sessions.</summary>
    /// <param name="self">The list.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native status.</returns>
    private int Count(IntPtr self, int* result)
    {
        *result = Sessions.Length;
        return GetStatus(nameof(IAudioSessionEnumerator.GetCount));
    }

    /// <summary>Gets a session.</summary>
    /// <param name="self">The list.</param>
    /// <param name="index">The position.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int Item(IntPtr self, int index, IntPtr* result)
    {
        var status = index == 0 ? GetStatus(nameof(IAudioSessionEnumerator.GetSession)) : 0;
        if (status == 0)
        {
            *result = Sessions[index].Object.Pointer;
            _ = Marshal.AddRef(*result);
        }

        return status;
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;
}
