// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

// Regenerates the bindings from Vulkan-Headers, see GenerationPipeline:
//   src/Xanadu.Graphics.Vulkan.Bindings/Generated           types, enums, constants, commands
//   tests/Xanadu.Graphics.Vulkan.Bindings.Tests/Generated   struct layout tests
//
// Usage: dotnet run --project src/Xanadu.Graphics.Vulkan.Generator
//
// Only files that start with the auto-generated marker are replaced; hand-written files stay.
using Xanadu.Graphics.Vulkan.Generator;

if (args.Length > 0)
{
    return Fail("Usage: dotnet run --project src/Xanadu.Graphics.Vulkan.Generator (no arguments)");
}

try
{
    GenerationPipeline.Run(FindRoot());
    return 0;
}
catch (GeneratorException e)
{
    return Fail(e.Message);
}

// The repository root is the first ancestor of the executable that contains vulkan.rsp.
static string FindRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "vulkan.rsp")))
        {
            return dir.FullName;
        }
    }

    throw new DirectoryNotFoundException("vulkan.rsp not found above " + AppContext.BaseDirectory);
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
