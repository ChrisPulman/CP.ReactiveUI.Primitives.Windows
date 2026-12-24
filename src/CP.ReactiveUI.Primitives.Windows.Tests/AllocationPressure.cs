// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Allocates memory until the garbage collector removes new objects that are unreachable.</summary>
internal static class AllocationPressure
{
    /// <summary>Defines the size of one allocation, which is served from the youngest generation.</summary>
    private const int AllocationSize = 16_384;

    /// <summary>Defines the number of collections to wait for, so that one of them starts after the call.</summary>
    private const int RequiredCollections = 2;

    /// <summary>Gets the number of collections of the younger generations, which excludes background collections.</summary>
    private static int YoungCollections => GC.CollectionCount(0) - GC.CollectionCount(GC.MaxGeneration);

    /// <summary>Allocates until the youngest generation has been collected.</summary>
    internal static void CollectUnreachableObjects()
    {
        var target = YoungCollections + RequiredCollections;
        while (YoungCollections < target)
        {
            GC.KeepAlive(new byte[AllocationSize]);
        }
    }
}
