# Development

## Repository layout

```
Xanadu.slnx
src/
  Xanadu.Graphics.Vulkan.Bindings/      the library
    Generated/                          generated: do not edit
    *.cs                                hand-written: loader, Bool32, version helpers, assembly attributes
  Xanadu.Graphics.Vulkan.Generator/     the tool that writes Generated/
tests/
  Xanadu.Graphics.Vulkan.Bindings.Tests/
    Generated/                          generated struct size tests
    *.cs                                hand-written API and driver tests
  Xanadu.Graphics.Vulkan.Generator.Tests/
  Xanadu.Graphics.Vulkan.PackageTest/   uses the packed NuGet package; not in the solution
samples/
  Xanadu.Graphics.Vulkan.Sample/
docs/                                   this documentation
native/                                 C entry header and platform type stand-ins for ClangSharp
templates/generated-header.txt          first lines of every generated file
vulkan.rsp                              ClangSharp settings
externals/Vulkan-Headers/               git submodule: KhronosGroup/Vulkan-Headers
```

The generated code is checked in, so building and using the library does not need the generator or
Vulkan-Headers. To change the generated code, see [generator.md](generator.md).

## Building and testing

You need the **.NET 11 SDK** and the **.NET 10 runtime** (the generator, the sample and the net10.0 tests run on it).

```
dotnet build Xanadu.slnx
dotnet test --solution Xanadu.slnx
dotnet run --project samples/Xanadu.Graphics.Vulkan.Sample
```

The binding tests run on .NET 10 and .NET 11. Two of them call the installed Vulkan driver and are skipped
on machines without a Vulkan loader. The sample needs a Vulkan loader.

Line endings are LF in the repository and in every checkout (`.gitattributes`), as the generator writes them.
