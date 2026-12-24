// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NETFRAMEWORK
using System.Runtime.CompilerServices;
using GdiPlusApi = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusApi;
using GdiPlusApplyEffectOperation = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusApplyEffectOperation;
using GdiPlusBlurOperations = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusBlurOperations;
using GdiPlusBlurState = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusBlurState;
using GdiPlusCreateEffectOperation = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.GdiPlusCreateEffectOperation;
using GdiPlusStatus = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.GdiPlusStatus;
using GpUnit = global::CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums.GpUnit;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the flat GDI+ API pipeline that .NET Framework uses for blur.</summary>
public sealed class CoverageFinalGdiPlusTests
{
    /// <summary>Defines the minimum supported modern blur radius.</summary>
    private const int MinimumModernBlurRadius = 20;

    /// <summary>Defines a deterministic native pointer value.</summary>
    private const int NativePointerValue = 1234;

    /// <summary>Defines the width of the test bitmap.</summary>
    private const int BitmapWidth = 2;

    /// <summary>Defines the height of the test bitmap.</summary>
    private const int BitmapHeight = 2;

    /// <summary>Defines a GDI+ failure status.</summary>
    private const GdiPlusStatus GenericError = GdiPlusStatus.GenericError;

    /// <summary>Defines the private native-handle field name.</summary>
    private const string PrivateNativeHandleFieldName = "_nativeHandle";

    /// <summary>Defines the number of managed owners passed to a drawing call.</summary>
    private const int ExpectedDrawOwnerCount = 4;

    /// <summary>Defines the expected number of native-handle lookups for drawing.</summary>
    private const int ExpectedDrawNativeHandleLookupCount = 0;

    /// <summary>Tests native operation factory and native handle reflection helpers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeFactoryAndHandleReflection_ReturnExpectedValuesAsync()
    {
        var nativeOperations = GdiPlusBlurOperations.CreateNative();
        var owner = new NativeHandleOwner((nint)NativePointerValue);

        await Assert.That(nativeOperations.GetOperatingSystemVersion()).IsEqualTo(GdiPlusApi.GetOperatingSystemVersion());
        await Assert.That(owner.HasNativeHandle).IsTrue();
        await Assert.That(GdiPlusApi.GetNativeHandleForTesting(null!, PrivateNativeHandleFieldName)).IsEqualTo(IntPtr.Zero);
        await Assert.That(GdiPlusApi.GetNativeHandleForTesting(owner, PrivateNativeHandleFieldName)).IsEqualTo((nint)NativePointerValue);
        await Assert.That(nativeOperations.GetNativeHandle(owner, PrivateNativeHandleFieldName)).IsEqualTo((nint)NativePointerValue);
        await Assert.That(GdiPlusApi.GetNativeHandleForTesting(owner, "missing")).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Tests writing blur parameters to unmanaged memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteBlurParameters_RoundTripsThroughUnmanagedMemoryAsync()
    {
        var expected = BlurParams.Create(MinimumModernBlurRadius, true);
        var memory = Marshal.AllocHGlobal(Marshal.SizeOf<BlurParams>());

        try
        {
            GdiPlusApi.WriteBlurParameters(expected, memory);
            var actual = Marshal.PtrToStructure<BlurParams>(memory);

            await Assert.That(actual).IsEqualTo(expected);
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }

    /// <summary>Tests ApplyBlur successful and failed native status paths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplyBlur_UsesOperationsAndReportsNativeStatusesAsync()
    {
        var success = new RecordingOperations();
        var successResult = RunApplyBlur(success);
        var failure = new RecordingOperations { ApplyStatus = GenericError };
        var failureResult = RunApplyBlur(failure);

        await Assert.That(successResult).IsTrue();
        await Assert.That(success.ApplyCount).IsEqualTo(1);
        await Assert.That(success.CreateCount).IsEqualTo(1);
        await Assert.That(success.SetCount).IsEqualTo(1);
        await Assert.That(success.DeleteCount).IsEqualTo(1);
        await Assert.That(success.FreeCount).IsEqualTo(1);
        await Assert.That(success.LastUseAuxData).IsFalse();
        await Assert.That(success.LastAuxDataSize).IsEqualTo(0L);
        await Assert.That(success.LastEffectIdentifier).IsEqualTo(new("633C80A4-1843-482B-9EF2-BE2834C5FDD4"));
        await Assert.That(success.LastSourceUnit).IsEqualTo(GpUnit.UnitWorld);
        await Assert.That(failureResult).IsFalse();
        await Assert.That(failure.ApplyCount).IsEqualTo(1);
    }

    /// <summary>Tests the managed owners of native handles stay reachable during the native calls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BlurOperations_KeepHandleOwnersAliveDuringNativeCallsAsync()
    {
        var apply = new RecordingOperations { CollectDuringNativeCall = true };
        var applyResult = RunApplyBlurWithUnrootedBitmap(apply);
        var draw = new RecordingOperations { CollectDuringNativeCall = true };
        var drawResult = RunDrawWithBlurWithUnrootedOwners(draw);

        await Assert.That(applyResult).IsTrue();
        await Assert.That(apply.OwnerReferences.Count).IsEqualTo(1);
        await Assert.That(apply.CollectedOwnerCount).IsEqualTo(0);
        await Assert.That(drawResult).IsTrue();
        await Assert.That(draw.OwnerReferences.Count).IsEqualTo(ExpectedDrawOwnerCount);
        await Assert.That(draw.CollectedOwnerCount).IsEqualTo(0);
    }

    /// <summary>Tests the GDI+ entry points match the flat API parameter types.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeEntryPoints_UseFlatApiParameterTypesAsync()
    {
        GdiPlusCreateEffectOperation createEffect = GdiPlusApi.NativeMethods.GdipCreateEffect;
        GdiPlusApplyEffectOperation applyEffect = GdiPlusApi.NativeMethods.GdipBitmapApplyEffect;
        var createParameters = createEffect.Method.GetParameters();
        var applyParameters = applyEffect.Method.GetParameters();

        await Assert.That(createParameters[0].ParameterType).IsEqualTo(typeof(Guid));
        await Assert.That(applyParameters[applyParameters.Length - 1].ParameterType).IsEqualTo(typeof(IntPtr));
    }

    /// <summary>Tests DrawWithBlur successful and failed native status paths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawWithBlur_UsesOperationsAndReportsNativeStatusesAsync()
    {
        var success = new RecordingOperations();
        var successResult = RunDrawWithBlur(success);
        var failure = new RecordingOperations { DrawStatus = GenericError };
        var failureResult = RunDrawWithBlur(failure);

        await Assert.That(successResult).IsTrue();
        await Assert.That(success.DrawCount).IsEqualTo(1);
        await Assert.That(success.NativeHandleFieldNames.Count).IsEqualTo(ExpectedDrawNativeHandleLookupCount);
        await Assert.That(success.LastSourceUnit).IsEqualTo(GpUnit.UnitPixel);
        await Assert.That(failureResult).IsFalse();
        await Assert.That(failure.DrawCount).IsEqualTo(1);
    }

    /// <summary>Tests setup failures, cleanup failures, and disabled blur short-circuit behavior.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BlurOperations_HandleSetupCleanupAndDisabledPathsAsync()
    {
        var disabled = new RecordingOperations();
        var disabledResult = RunApplyBlur(disabled, false);
        var createFailure = new RecordingOperations { CreateStatus = GenericError };
        var createFailureResult = RunApplyBlur(createFailure);
        var setFailure = new RecordingOperations { SetStatus = GenericError };
        var setFailureResult = RunApplyBlur(setFailure);
        var structureFailure = new RecordingOperations { ThrowOnStructure = true };
        var structureFailureResult = RunApplyBlur(structureFailure);
        var cleanupFailure = new RecordingOperations { ThrowOnFree = true };
        var cleanupFailureResult = RunApplyBlur(cleanupFailure, true, out var cleanupFailureAvailability);

        await Assert.That(disabledResult).IsFalse();
        await Assert.That(disabled.CreateCount).IsEqualTo(0);
        await Assert.That(createFailureResult).IsFalse();
        await Assert.That(createFailure.FreeCount).IsEqualTo(1);
        await Assert.That(createFailure.DeleteCount).IsEqualTo(0);
        await Assert.That(setFailureResult).IsFalse();
        await Assert.That(setFailure.DeleteCount).IsEqualTo(1);
        await Assert.That(structureFailureResult).IsFalse();
        await Assert.That(structureFailure.FreeCount).IsEqualTo(1);
        await Assert.That(cleanupFailureResult).IsTrue();
        await Assert.That(cleanupFailureAvailability).IsFalse();
    }

    /// <summary>Tests native exceptions disable later blur attempts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BlurOperations_DisableBlurAfterNativeExceptionsAsync()
    {
        var applyException = new RecordingOperations { ThrowOnApply = true };
        var applyResult = RunApplyBlur(applyException, true, out var applyExceptionAvailability);
        var drawException = new RecordingOperations { ThrowOnDraw = true };
        var drawResult = RunDrawWithBlur(drawException);
        var deleteFailure = new RecordingOperations { DeleteStatus = GenericError };
        var deleteFailureResult = RunApplyBlur(deleteFailure);

        await Assert.That(applyResult).IsFalse();
        await Assert.That(applyExceptionAvailability).IsFalse();
        await Assert.That(drawResult).IsFalse();
        await Assert.That(deleteFailureResult).IsTrue();
        await Assert.That(deleteFailure.DeleteCount).IsEqualTo(1);
    }

    /// <summary>Runs ApplyBlur with deterministic operations.</summary>
    /// <param name="recording">The recording operations.</param>
    /// <param name="isBlurEnabled">Whether blur should start enabled.</param>
    /// <returns>The ApplyBlur result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool RunApplyBlur(RecordingOperations recording, bool isBlurEnabled = true) =>
        RunApplyBlur(recording, isBlurEnabled, out _);

    /// <summary>Runs ApplyBlur with deterministic operations and returns resulting availability.</summary>
    /// <param name="recording">The recording operations.</param>
    /// <param name="isBlurEnabled">Whether blur should start enabled.</param>
    /// <param name="isBlurPossible">Receives whether blur remains available.</param>
    /// <returns>The ApplyBlur result.</returns>
    private static bool RunApplyBlur(RecordingOperations recording, bool isBlurEnabled, out bool isBlurPossible)
    {
        var previous = ReplaceState(recording, isBlurEnabled);

        try
        {
            using var bitmap = new Bitmap(BitmapWidth, BitmapHeight);
            var result = GdiPlusApi.ApplyBlur(bitmap, new(0, 0, BitmapWidth, BitmapHeight), MinimumModernBlurRadius, true);
            isBlurPossible = GdiPlusApi.IsBlurPossible(MinimumModernBlurRadius);
            return result;
        }
        finally
        {
            GdiPlusApi.RestoreStateForTesting(previous);
        }
    }

    /// <summary>Runs DrawWithBlur with deterministic operations.</summary>
    /// <param name="recording">The recording operations.</param>
    /// <returns>The DrawWithBlur result.</returns>
    private static bool RunDrawWithBlur(RecordingOperations recording)
    {
        var previous = ReplaceState(recording, true);

        try
        {
            using var source = new Bitmap(BitmapWidth, BitmapHeight);
            using var target = new Bitmap(BitmapWidth, BitmapHeight);
            using var graphics = Graphics.FromImage(target);
            using var transform = new System.Drawing.Drawing2D.Matrix();
            using var attributes = new System.Drawing.Imaging.ImageAttributes();
            return GdiPlusApi.DrawWithBlur(graphics, source, new(0, 0, BitmapWidth, BitmapHeight), transform, attributes, MinimumModernBlurRadius, true);
        }
        finally
        {
            GdiPlusApi.RestoreStateForTesting(previous);
        }
    }

    /// <summary>Runs ApplyBlur with a bitmap that no caller roots after the argument is passed.</summary>
    /// <param name="recording">The recording operations.</param>
    /// <returns>The ApplyBlur result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool RunApplyBlurWithUnrootedBitmap(RecordingOperations recording)
    {
        var previous = ReplaceState(recording, true);

        try
        {
            return GdiPlusApi.ApplyBlur(
                recording.Track(new Bitmap(BitmapWidth, BitmapHeight)),
                new(0, 0, BitmapWidth, BitmapHeight),
                MinimumModernBlurRadius,
                true);
        }
        finally
        {
            GdiPlusApi.RestoreStateForTesting(previous);
        }
    }

    /// <summary>Runs DrawWithBlur with owners that no caller roots after the arguments are passed.</summary>
    /// <param name="recording">The recording operations.</param>
    /// <returns>The DrawWithBlur result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool RunDrawWithBlurWithUnrootedOwners(RecordingOperations recording)
    {
        var previous = ReplaceState(recording, true);

        try
        {
            using var target = new Bitmap(BitmapWidth, BitmapHeight);
            return GdiPlusApi.DrawWithBlur(
                recording.Track(Graphics.FromImage(target)),
                recording.Track(new Bitmap(BitmapWidth, BitmapHeight)),
                new(0, 0, BitmapWidth, BitmapHeight),
                recording.Track(new System.Drawing.Drawing2D.Matrix()),
                recording.Track(new System.Drawing.Imaging.ImageAttributes()),
                MinimumModernBlurRadius,
                true);
        }
        finally
        {
            GdiPlusApi.RestoreStateForTesting(previous);
        }
    }

    /// <summary>Replaces the GDI+ deterministic test state.</summary>
    /// <param name="recording">The recording operations.</param>
    /// <param name="isBlurEnabled">Whether blur should start enabled.</param>
    /// <returns>The previous state.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static GdiPlusBlurState ReplaceState(RecordingOperations recording, bool isBlurEnabled) =>
        GdiPlusApi.ReplaceStateForTesting(recording.ToOperations(), isBlurEnabled);

    /// <summary>Provides an object with a private native-handle field.</summary>
    /// <param name="nativeHandle">The native handle value.</param>
    private sealed class NativeHandleOwner(IntPtr nativeHandle)
    {
        /// <summary>Stores the private native handle.</summary>
        private readonly IntPtr _nativeHandle = nativeHandle;

        /// <summary>Gets a value indicating whether the native handle is populated.</summary>
        public bool HasNativeHandle => _nativeHandle != IntPtr.Zero;
    }

    /// <summary>Records deterministic GDI+ blur operations.</summary>
    private sealed class RecordingOperations
    {
        /// <summary>Defines a GDI+ success status.</summary>
        private const GdiPlusStatus Ok = GdiPlusStatus.Ok;

        /// <summary>Gets or sets the create-effect status.</summary>
        public GdiPlusStatus CreateStatus { get; set; } = Ok;

        /// <summary>Gets or sets the set-parameters status.</summary>
        public GdiPlusStatus SetStatus { get; set; } = Ok;

        /// <summary>Gets or sets the apply-effect status.</summary>
        public GdiPlusStatus ApplyStatus { get; set; } = Ok;

        /// <summary>Gets or sets the draw-image status.</summary>
        public GdiPlusStatus DrawStatus { get; set; } = Ok;

        /// <summary>Gets or sets the delete-effect status.</summary>
        public GdiPlusStatus DeleteStatus { get; set; } = Ok;

        /// <summary>Gets or sets a value indicating whether parameter writing throws.</summary>
        public bool ThrowOnStructure { get; set; }

        /// <summary>Gets or sets a value indicating whether apply throws.</summary>
        public bool ThrowOnApply { get; set; }

        /// <summary>Gets or sets a value indicating whether draw throws.</summary>
        public bool ThrowOnDraw { get; set; }

        /// <summary>Gets or sets a value indicating whether free throws.</summary>
        public bool ThrowOnFree { get; set; }

        /// <summary>Gets the create-effect call count.</summary>
        public int CreateCount { get; private set; }

        /// <summary>Gets the set-parameters call count.</summary>
        public int SetCount { get; private set; }

        /// <summary>Gets the delete-effect call count.</summary>
        public int DeleteCount { get; private set; }

        /// <summary>Gets the apply-effect call count.</summary>
        public int ApplyCount { get; private set; }

        /// <summary>Gets the draw-image call count.</summary>
        public int DrawCount { get; private set; }

        /// <summary>Gets the free-memory call count.</summary>
        public int FreeCount { get; private set; }

        /// <summary>Gets the last source unit.</summary>
        public GpUnit LastSourceUnit { get; private set; }

        /// <summary>Gets a value indicating whether the last apply call used auxiliary data.</summary>
        public bool LastUseAuxData { get; private set; }

        /// <summary>Gets the auxiliary data size argument of the last apply call.</summary>
        public long LastAuxDataSize { get; private set; } = -1L;

        /// <summary>Gets the effect identifier of the last create call.</summary>
        public Guid LastEffectIdentifier { get; private set; }

        /// <summary>Gets or sets a value indicating whether each native call forces a garbage collection.</summary>
        public bool CollectDuringNativeCall { get; set; }

        /// <summary>Gets weak references to the tracked owners.</summary>
        public List<WeakReference> OwnerReferences { get; } = [];

        /// <summary>Gets the number of owners that were collected during a native call.</summary>
        public int CollectedOwnerCount { get; private set; }

        /// <summary>Gets requested native-handle field names.</summary>
        public List<string> NativeHandleFieldNames { get; } = [];

        /// <summary>Tracks an owner without keeping it reachable.</summary>
        /// <typeparam name="T">The owner type.</typeparam>
        /// <param name="owner">The owner to track.</param>
        /// <returns>The tracked owner.</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public T Track<T>(T owner)
            where T : class
        {
            OwnerReferences.Add(new(owner));
            return owner;
        }

        /// <summary>Converts the recorder to a GDI+ operation group.</summary>
        /// <returns>The operation group.</returns>
        public GdiPlusBlurOperations ToOperations() =>
            new()
            {
                AllocateHGlobal = AllocateHGlobal,
                StructureToPtr = StructureToPtr,
                FreeHGlobal = FreeHGlobal,
                CreateEffect = CreateEffect,
                SetEffectParameters = SetEffectParameters,
                DeleteEffect = DeleteEffect,
                ApplyEffect = ApplyEffect,
                DrawImageFx = DrawImageFx,
                GetNativeHandle = GetNativeHandle,
                GetOperatingSystemVersion = static () => new(10, 0),
            };

        /// <summary>Allocates deterministic unmanaged memory.</summary>
        /// <param name="size">The allocation size.</param>
        /// <returns>The deterministic pointer.</returns>
        private static IntPtr AllocateHGlobal(int size) => new(NativePointerValue + size);

        /// <summary>Writes deterministic blur parameters.</summary>
        /// <param name="parameters">The parameters to write.</param>
        /// <param name="memory">The target pointer.</param>
        /// <exception cref="InvalidOperationException">Thrown when <c>ThrowOnStructure</c>.</exception>
        private void StructureToPtr(BlurParams parameters, IntPtr memory)
        {
            _ = parameters;
            _ = memory;

            if (ThrowOnStructure)
            {
                throw new InvalidOperationException(nameof(ThrowOnStructure));
            }
        }

        /// <summary>Frees deterministic unmanaged memory.</summary>
        /// <param name="memory">The target pointer.</param>
        /// <exception cref="InvalidOperationException">Thrown when <c>ThrowOnFree</c>.</exception>
        private void FreeHGlobal(IntPtr memory)
        {
            _ = memory;
            FreeCount++;
            if (ThrowOnFree)
            {
                throw new InvalidOperationException(nameof(ThrowOnFree));
            }
        }

        /// <summary>Creates a deterministic effect.</summary>
        /// <param name="guid">The effect identifier.</param>
        /// <param name="effect">Receives the effect pointer.</param>
        /// <returns>The configured status.</returns>
        private GdiPlusStatus CreateEffect(Guid guid, out IntPtr effect)
        {
            LastEffectIdentifier = guid;
            CreateCount++;
            effect = CreateStatus == Ok ? new(NativePointerValue) : IntPtr.Zero;
            return CreateStatus;
        }

        /// <summary>Sets deterministic effect parameters.</summary>
        /// <param name="effect">The effect pointer.</param>
        /// <param name="parameters">The parameter pointer.</param>
        /// <param name="size">The parameter size.</param>
        /// <returns>The configured status.</returns>
        private GdiPlusStatus SetEffectParameters(IntPtr effect, IntPtr parameters, uint size)
        {
            _ = effect;
            _ = parameters;
            _ = size;
            SetCount++;
            return SetStatus;
        }

        /// <summary>Deletes a deterministic effect.</summary>
        /// <param name="effect">The effect pointer.</param>
        /// <returns>The configured status.</returns>
        private GdiPlusStatus DeleteEffect(IntPtr effect)
        {
            _ = effect;
            DeleteCount++;
            return DeleteStatus;
        }

        /// <summary>Applies a deterministic effect.</summary>
        /// <param name="bitmap">The bitmap pointer.</param>
        /// <param name="effect">The effect pointer.</param>
        /// <param name="rectOfInterest">The rectangle of interest.</param>
        /// <param name="useAuxData">Whether auxiliary data should be used.</param>
        /// <param name="auxData">The auxiliary data pointer.</param>
        /// <param name="auxDataSize">The auxiliary data size pointer.</param>
        /// <returns>The configured status.</returns>
        /// <exception cref="InvalidOperationException">Thrown when <c>ThrowOnApply</c>.</exception>
        private GdiPlusStatus ApplyEffect(
            IntPtr bitmap,
            IntPtr effect,
            ref NativeRect rectOfInterest,
            bool useAuxData,
            IntPtr auxData,
            IntPtr auxDataSize)
        {
            _ = bitmap;
            _ = effect;
            _ = rectOfInterest;
            _ = auxData;
            LastAuxDataSize = auxDataSize.ToInt64();
            CountCollectedOwners();
            ApplyCount++;
            LastUseAuxData = useAuxData;
            if (ThrowOnApply)
            {
                throw new InvalidOperationException(nameof(ThrowOnApply));
            }

            return ApplyStatus;
        }

        /// <summary>Draws an image through a deterministic effect.</summary>
        /// <param name="graphics">The graphics pointer.</param>
        /// <param name="bitmap">The bitmap pointer.</param>
        /// <param name="source">The source rectangle.</param>
        /// <param name="matrix">The matrix pointer.</param>
        /// <param name="effect">The effect pointer.</param>
        /// <param name="imageAttributes">The image-attributes pointer.</param>
        /// <param name="sourceUnit">The source unit.</param>
        /// <returns>The configured status.</returns>
        /// <exception cref="InvalidOperationException">Thrown when <c>ThrowOnDraw</c>.</exception>
        private GdiPlusStatus DrawImageFx(
            IntPtr graphics,
            IntPtr bitmap,
            ref NativeRectFloat source,
            IntPtr matrix,
            IntPtr effect,
            IntPtr imageAttributes,
            GpUnit sourceUnit)
        {
            _ = graphics;
            _ = bitmap;
            _ = source;
            _ = matrix;
            _ = effect;
            _ = imageAttributes;
            CountCollectedOwners();
            DrawCount++;
            LastSourceUnit = sourceUnit;
            if (ThrowOnDraw)
            {
                throw new InvalidOperationException(nameof(ThrowOnDraw));
            }

            return DrawStatus;
        }

        /// <summary>Gets a deterministic native handle.</summary>
        /// <param name="instance">The managed instance.</param>
        /// <param name="fieldName">The requested field name.</param>
        /// <returns>The deterministic pointer.</returns>
        private IntPtr GetNativeHandle(object instance, string fieldName)
        {
            _ = instance;
            NativeHandleFieldNames.Add(fieldName);
            return new(NativePointerValue + NativeHandleFieldNames.Count);
        }

        /// <summary>Collects unreachable owners and counts them when the option is set.</summary>
        private void CountCollectedOwners()
        {
            if (!CollectDuringNativeCall)
            {
                return;
            }

            AllocationPressure.CollectUnreachableObjects();
            foreach (var reference in OwnerReferences)
            {
                CollectedOwnerCount += reference.IsAlive ? 0 : 1;
            }
        }
    }
}
#endif
