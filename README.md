# Xanadu.Graphics.Vulkan

[![CI](https://github.com/auritus/xanadu-vulkan/actions/workflows/ci.yml/badge.svg)](https://github.com/auritus/xanadu-vulkan/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/Xanadu.Graphics.Vulkan.Bindings.svg)](https://www.nuget.org/packages/Xanadu.Graphics.Vulkan.Bindings)

Fast, complete C# bindings for [Vulkan](https://www.vulkan.org/), generated from the official
[Vulkan-Headers](https://github.com/KhronosGroup/Vulkan-Headers).

- Every command, struct, enum and constant of the core API, all platform extensions,
  the provisional (beta) extensions and the video codec headers.
- Commands are called through `delegate* unmanaged` function pointers that are loaded per instance
  and device. No marshalling, no allocations on the hot path, Native AOT compatible.
- `struct` layouts come from Clang, and every struct has a test that checks its size.
- C# names (`InstanceCreateInfo.SType` instead of `VkInstanceCreateInfo.sType`), typed flags,
  convenience overloads.

Targets **.NET 10** and **.NET 11**. Generated from Vulkan-Headers **v1.4.369**.

```
dotnet add package Xanadu.Graphics.Vulkan.Bindings
```

## Quick start

```csharp
using Xanadu.Graphics.Vulkan;

var vk = VkCommands.Create();                       // loads the Vulkan loader and the global commands

var appInfo = new ApplicationInfo { ApiVersion = Vk.ApiVersion1_3 };   // SType is set for you
var createInfo = new InstanceCreateInfo { PApplicationInfo = &appInfo };

vk.CreateInstance(in createInfo, null, out Instance instance);
vk.LoadInstance(instance);                           // loads the instance commands

uint count = 0;
vk.EnumeratePhysicalDevices(instance, ref count, default);      // first call: count
var devices = new PhysicalDevice[count];
vk.EnumeratePhysicalDevices(instance, ref count, devices);      // second call: data

foreach (PhysicalDevice device in devices)
{
    vk.GetPhysicalDeviceProperties(device, out PhysicalDeviceProperties properties);
    Console.WriteLine($"{properties.DeviceName} ({properties.DeviceType})");
}

vk.DestroyInstance(instance, null);
```

The code needs an `unsafe` context. A complete sample can be found in
[samples/Xanadu.Graphics.Vulkan.Sample](https://github.com/auritus/xanadu-vulkan/blob/main/samples/Xanadu.Graphics.Vulkan.Sample/Program.cs).

## Documentation

| Topic | Contents |
| --- | --- |
| [Using the bindings](https://github.com/auritus/xanadu-vulkan/blob/main/docs/usage.md) | Loading commands, names, structs, handles, flags, fixed arrays, strings, overloads |
| [Development](https://github.com/auritus/xanadu-vulkan/blob/main/docs/development.md) | Repository layout, building and testing |
| [Generator](https://github.com/auritus/xanadu-vulkan/blob/main/docs/generator.md) | Regenerating the bindings, updating Vulkan-Headers |
| [Versioning and releases](https://github.com/auritus/xanadu-vulkan/blob/main/docs/releasing.md) | Version scheme, release steps, testing the package locally |
| [Continuous integration](https://github.com/auritus/xanadu-vulkan/blob/main/docs/ci.md) | What each CI job checks |

## Building

Requires the **.NET 11 SDK** installed.

```
git clone --recurse-submodules https://github.com/auritus/xanadu-vulkan.git
cd xanadu-vulkan
dotnet build Xanadu.slnx
dotnet test --solution Xanadu.slnx
```

The submodule is only needed to regenerate the bindings; the generated code is checked in.

## License

[MIT](https://github.com/auritus/xanadu-vulkan/blob/main/LICENSE). Vulkan-Headers, from which the bindings are generated, is licensed under Apache-2.0 or MIT.
