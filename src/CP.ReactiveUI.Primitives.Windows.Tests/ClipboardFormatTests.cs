// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the clipboard format names and their cached identifiers.</summary>
public sealed class ClipboardFormatTests
{
    /// <summary>The first format identifier used for the concurrency test.</summary>
    private const uint FirstConcurrentFormatId = 0x20000U;

    /// <summary>The number of formats used for the concurrency test.</summary>
    private const int ConcurrentFormats = 4000;

    /// <summary>The identifier of a registered format.</summary>
    private const uint RegisteredFormatId = 0xCF11U;

    /// <summary>The ERROR_ACCESS_DENIED code.</summary>
    private const int AccessDeniedError = 5;

    /// <summary>Verifies that every standard format has the name that its display attribute states.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StandardFormatNamesMatchTheDisplayAttributesAsync()
    {
        foreach (var field in typeof(StandardClipboardFormats).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var format = (StandardClipboardFormats)field.GetValue(null);
            var name = field.GetCustomAttribute<DisplayAttribute>()?.Name;

            await Assert.That(format.AsString()).IsEqualTo(name);
            if (name is null)
            {
                continue;
            }

            await Assert.That(ClipboardFormatExtensions.MapFormatToId(name)).IsEqualTo((uint)format);
            await Assert.That(ClipboardFormatExtensions.MapIdToFormat((uint)format)).IsEqualTo(name);
        }
    }

    /// <summary>Verifies that a failed registration is reported and tried again the next time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedRegistrationIsNotCachedAsync()
    {
        var formatId = 0U;
        var registrations = 0;
        var format = $"CP_{Guid.NewGuid():N}";
        using var operations = ClipboardFormatExtensions.OverrideOperationsForTesting(
            static _ => 0U,
            _ =>
            {
                registrations++;
                return formatId;
            },
            static _ => null,
            static () => AccessDeniedError);

        Win32Exception error = null;
        try
        {
            _ = ClipboardFormatExtensions.RegisterFormat(format);
        }
        catch (Win32Exception exception)
        {
            error = exception;
        }

        formatId = RegisteredFormatId;

        await Assert.That(error.NativeErrorCode).IsEqualTo(AccessDeniedError);
        await Assert.That(ClipboardFormatExtensions.RegisterFormat(format)).IsEqualTo(RegisteredFormatId);
        await Assert.That(ClipboardFormatExtensions.MapFormatToId(format)).IsEqualTo(RegisteredFormatId);
        await Assert.That(ClipboardFormatExtensions.MapIdToFormat(RegisteredFormatId)).IsEqualTo(format);
        await Assert.That(registrations).IsEqualTo(Two);
    }

    /// <summary>Verifies that formats which are known to replaced operations are forgotten with them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReplacedOperationsKeepTheirFormatsToThemselvesAsync()
    {
        var format = $"CP_{Guid.NewGuid():N}";
        var heapFormat = $"CP_{Guid.NewGuid():N}";
        uint heapFormatId;
        using (ClipboardFormatExtensions.OverrideOperationsForTesting(
            static _ => 0U,
            static _ => FirstConcurrentFormatId,
            static _ => null,
            static () => 0))
        {
            await Assert.That(ClipboardFormatExtensions.RegisterFormat(format)).IsEqualTo(FirstConcurrentFormatId);
            await Assert.That(ClipboardFormatExtensions.MapIdToFormat(FirstConcurrentFormatId)).IsEqualTo(format);
            using (new HeapClipboard())
            {
                heapFormatId = ClipboardFormatExtensions.RegisterFormat(heapFormat);

                await Assert.That(ClipboardFormatExtensions.MapIdToFormat(heapFormatId)).IsEqualTo(heapFormat);
                await Assert.That(ClipboardFormatExtensions.MapIdToFormat(FirstConcurrentFormatId)).IsNull();
            }

            await Assert.That(ClipboardFormatExtensions.MapIdToFormat(FirstConcurrentFormatId)).IsEqualTo(format);
            await Assert.That(ClipboardFormatExtensions.MapIdToFormat(heapFormatId)).IsNull();
        }

        await Assert.That(ClipboardFormatExtensions.MapIdToFormat(FirstConcurrentFormatId)).IsNull();
        await Assert.That(ClipboardFormatExtensions.MapIdToFormat(heapFormatId)).IsNotEqualTo(heapFormat);
        await Assert.That(ClipboardFormatExtensions.MapIdToFormat((uint)StandardClipboardFormats.UnicodeText)).IsEqualTo("CF_UNICODETEXT");
    }

    /// <summary>Verifies that formats can be registered and named on several threads at the same time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormatsCanBeMappedConcurrentlyAsync()
    {
        using var operations = ClipboardFormatExtensions.OverrideOperationsForTesting(
            static _ => 0U,
            static format => uint.Parse(format, CultureInfo.InvariantCulture),
            static formatId => formatId.ToString(CultureInfo.InvariantCulture),
            static () => 0);
        ConcurrentBag<uint> mismatches = new();

        _ = Parallel.For(
            0,
            ConcurrentFormats,
            index =>
            {
                var formatId = FirstConcurrentFormatId + (uint)index;
                var format = formatId.ToString(CultureInfo.InvariantCulture);
                var isMapped = index % Two == 0
                    ? ClipboardFormatExtensions.MapIdToFormat(formatId) == format && ClipboardFormatExtensions.MapFormatToId(format) == formatId
                    : ClipboardFormatExtensions.RegisterFormat(format) == formatId && ClipboardFormatExtensions.MapIdToFormat(formatId) == format;
                if (!isMapped)
                {
                    mismatches.Add(formatId);
                }
            });

        await Assert.That(mismatches.Count).IsEqualTo(0);
    }
}
