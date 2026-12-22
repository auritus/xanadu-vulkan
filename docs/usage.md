# Using the bindings

All code below needs an `unsafe` context and `using Xanadu.Graphics.Vulkan;`.

- [Loading commands](#loading-commands)
- [Names](#names)
- [Structs](#structs)
- [Handles](#handles)
- [Flags and booleans](#flags-and-booleans)
- [Fixed-size arrays and strings](#fixed-size-arrays-and-strings)
- [String arrays](#string-arrays)
- [Overloads](#overloads)
- [System.Numerics](#systemnumerics)
- [Version helpers](#version-helpers)

## Loading commands

All commands live in `VkCommands`, one function pointer per command. Nothing is bound with `DllImport`.

| Step | Call | Loads |
| --- | --- | --- |
| 1 | `VkCommands.Create()` | Vulkan loader and global commands (`CreateInstance`, `EnumerateInstanceExtensionProperties`, ...) |
| 2 | `vk.LoadInstance(instance)` | Instance commands, and device commands through the loader's trampolines |
| 3 | `vk.LoadDevice(device)` (optional) | Device commands straight from the driver, which skips the trampoline |

Use one `VkCommands` per instance, or per device if you call `LoadDevice`.
Calling a command that is not loaded throws `InvalidOperationException`. `vk.IsLoaded("vkCreateXlibSurfaceKHR")`
tells whether an entry point exists, for example for an extension that is not enabled.

## Names

| C | C# |
| --- | --- |
| `VkInstanceCreateInfo` | `InstanceCreateInfo` |
| `VkSurfaceKHR` | `SurfaceKhr` |
| `sType`, `pNext`, `ppEnabledLayerNames` | `SType`, `PNext`, `PpEnabledLayerNames` |
| `vkCreateInstance(..., pCreateInfo, ...)` | `vk.CreateInstance(..., createInfo, ...)` |
| `VK_STRUCTURE_TYPE_APPLICATION_INFO` | `StructureType.ApplicationInfo` |
| `VK_SHADER_STAGE_RAYGEN_BIT_KHR` | `ShaderStageFlags.RaygenKhr` |
| `VK_IMAGE_TYPE_2D` | `ImageType.Type2D` |
| `VkAccessFlagBits2` | `AccessFlags2` |
| `VK_MAX_EXTENSION_NAME_SIZE`, `VK_API_VERSION_1_3` | `Vk.MaxExtensionNameSize`, `Vk.ApiVersion1_3` |
| `VK_KHR_SURFACE_EXTENSION_NAME` | `Vk.KhrSurfaceExtensionName` (UTF-8 bytes) |

Video codec types (`StdVideo*`) and window system types (`Display`, `wl_surface`, ...) keep their C names.
`[NativeTypeName]` attributes show the original C type where it differs.

Some names match types in `System` (`Buffer`, `Semaphore`). If both namespaces are imported, qualify the name
or add an alias, e.g. `using Buffer = Xanadu.Graphics.Vulkan.Buffer;`.

## Structs

Structs with an `sType` get a constructor that sets it:

```csharp
var info = new BufferCreateInfo { Size = 1024, Usage = BufferUsageFlags.VertexBuffer };
// info.SType == StructureType.BufferCreateInfo
```

`default(BufferCreateInfo)`, arrays and `stackalloc` do not run constructors. Set `SType` yourself there.

## Handles

Handles (`Instance`, `Device`, `Buffer`, ...) are small structs around an `nint`. They can be used as generic
arguments, e.g. `Span<PhysicalDevice>`. Conversion to and from `nint` is explicit, so `Buffer b = 5;` does not
compile. The null handle is `default`.

## Flags and booleans

Flags fields and parameters are typed enums with `[Flags]` and a `None` member, also for 64-bit flags such as
`AccessFlags2`:

```csharp
barrier.SrcAccessMask = AccessFlags2.ShaderWrite;
barrier.DstAccessMask = AccessFlags2.ShaderRead | AccessFlags2.TransferRead;
```

`VkBool32` is `Bool32`, which converts implicitly to and from `bool`.

## Fixed-size arrays and strings

C arrays inside structs use shared inline array types, named after their shape:

| C field | C# type | Access |
| --- | --- | --- |
| `uint8_t pipelineCacheUUID[16]` | `FixedArray16<byte>` | `uuid[3]`, `(Span<byte>)uuid` |
| `int16_t FeatureData[8][8]` | `FixedArray8x8<short>` | `data[row, column]` |
| `char deviceName[256]` | `FixedUtf8String256` | `name.ToString()`, `name.AsSpan()` (UTF-8) |

Arrays of the same shape are interchangeable between structs. Indexes are bounds-checked.

## String arrays

`PpEnabledLayerNames` and `PpEnabledExtensionNames` in `InstanceCreateInfo` and `DeviceCreateInfo` expect an
array of null-terminated UTF-8 strings. `Utf8StringArray` builds one in native memory and frees it on `Dispose`.
It is immutable: all strings are given to the constructor.

```csharp
using var layers = new Utf8StringArray("VK_LAYER_KHRONOS_validation");
using var extensions = new Utf8StringArray(available.Select(e => e.ExtensionName.ToString()));

var createInfo = new InstanceCreateInfo
{
    EnabledLayerCount = layers.Count,
    PpEnabledLayerNames = layers.Pointer,
    EnabledExtensionCount = extensions.Count,
    PpEnabledExtensionNames = extensions.Pointer,
};
```

Keep the array alive until the call that reads it returns. An empty array has a null `Pointer`, which Vulkan
accepts with a count of 0.

## Overloads

Besides the 1:1 pointer methods, commands get overloads derived from the `len`, `optional` and `const`
information in vk.xml:

| Parameter in C | Overload |
| --- | --- |
| `const T* pInfo` (single input) | `in T info` |
| `T* pResult` (single output) | `out T result`, or `ref T` for structs with `sType` that you prepare |
| `uint32_t count` + `const T* pItems` | `ReadOnlySpan<T> items` (the count comes from the span) |
| `uint32_t* pCount` + `T* pItems` | `ref uint count` + `Span<T> items` (pass `default` to query the count) |
| `const char* pName` | `string name` (encoded on the stack, no allocation for short strings) |

Parameters that do not fit these patterns stay pointers.

## System.Numerics

Structs that hold vectors, colors or transforms convert to and from `System.Numerics` types. The fields stay as in
Vulkan; the conversions are hand-written additions.

| Struct | Member | Type |
| --- | --- | --- |
| `TransformMatrixKhr` | `new TransformMatrixKhr(Matrix4x4)`, `ToMatrix4x4()` | `Matrix4x4` |
| `ClearColorValue` | `new ClearColorValue(Vector4)`, `Float32Vector` | `Vector4` |
| `PipelineColorBlendStateCreateInfo` | `BlendConstantsVector` | `Vector4` |
| `DebugUtilsLabelExt`, `DebugMarkerMarkerInfoExt` | `ColorVector` | `Vector4` |
| `AabbPositionsKhr` | `new AabbPositionsKhr(min, max)`, `Min`, `Max` | `Vector3` |
| `PartitionedAccelerationStructureWritePartitionTranslationDataNv` | `PartitionTranslationVector` | `Vector3` |
| `SRTDataNv` | `Rotation`, `Translation` | `Quaternion`, `Vector3` |
| `XYColorExt`, `SampleLocationExt`, `ViewportWScalingNv` | `new ...(Vector2)`, `ToVector2()` | `Vector2` |

`VkCommands.CmdSetBlendConstants` also takes the constants as `in Vector4`.

`System.Numerics` multiplies row vectors and keeps the translation in `M41` to `M43`; `VkTransformMatrixKHR` is a
3x4 matrix for column vectors with the translation in its last column. The conversion transposes the matrix and
drops the fourth column of the `Matrix4x4`, so pass the same matrix you use with `Vector3.Transform`:

```csharp
var instance = new AccelerationStructureInstanceKhr
{
    Transform = new TransformMatrixKhr(Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateTranslation(position)),
};
```

## Version helpers

`Vk.MakeApiVersion`, `Vk.ApiVersionMajor`, `Vk.ApiVersionMinor`, `Vk.ApiVersionPatch`, `Vk.ApiVersionVariant`
and `Vk.MakeVideoStdVersion` replace the C macros of the same name.
