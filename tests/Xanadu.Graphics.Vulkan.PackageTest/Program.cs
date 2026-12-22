// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Reflection;
using System.Runtime.InteropServices;
using Xanadu.Graphics.Vulkan;

// Checks that the package works as a dependency: the lib/ assembly for this target framework loads,
// and types, constants and helpers behave. The Vulkan loader is optional, not every machine has one.
Check(new InstanceCreateInfo().SType == StructureType.InstanceCreateInfo, "the constructor sets SType");
Check(Vk.ApiVersionMajor(Vk.HeaderVersionComplete) == 1, "the version helpers read the header version");
Check((AccessFlags2.ShaderRead | AccessFlags2.ShaderWrite).HasFlag(AccessFlags2.ShaderRead), "flags combine");

using (var layers = new Utf8StringArray("VK_LAYER_KHRONOS_validation"))
{
    Check(layers.Count == 1 && layers[0] == "VK_LAYER_KHRONOS_validation", "Utf8StringArray round-trips");
}

string version = typeof(Vk).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
Console.WriteLine($"Xanadu.Graphics.Vulkan.Bindings {version} on {RuntimeInformation.FrameworkDescription}: OK");

try
{
    VkCommands.Create();
    Console.WriteLine("Vulkan loader found.");
}
catch (DllNotFoundException)
{
    Console.WriteLine("No Vulkan loader installed; loader check skipped.");
}

return 0;

static void Check(bool condition, string what)
{
    if (!condition)
    {
        Console.Error.WriteLine($"Failed: {what}.");
        Environment.Exit(1);
    }
}
