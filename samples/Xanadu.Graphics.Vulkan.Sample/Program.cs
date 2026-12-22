// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Xanadu.Graphics.Vulkan;
using static Xanadu.Graphics.Vulkan.Vk;

unsafe
{
    var vk = VkCommands.Create();

    // Overloads from vk.xml: out, ref + Span (two-call idiom), in, string.
    Check(vk.EnumerateInstanceVersion(out uint apiVersion));
    Console.WriteLine($"Loader API version: {FormatVersion(apiVersion)}");

    uint extensionCount = 0;
    Check(vk.EnumerateInstanceExtensionProperties(null, ref extensionCount, default));
    var extensions = new ExtensionProperties[extensionCount];
    Check(vk.EnumerateInstanceExtensionProperties(null, ref extensionCount, extensions));
    Console.WriteLine($"Instance extensions: {extensionCount}, first: {extensions[0].ExtensionName}");

    fixed (byte* appName = "Xanadu.Graphics.Vulkan.Sample\0"u8)
    {
        // The constructors set SType.
        var appInfo = new ApplicationInfo
        {
            PApplicationName = (sbyte*)appName,
            ApplicationVersion = MakeApiVersion(0, 1, 0, 0),
            ApiVersion = ApiVersion1_3,
        };
        var createInfo = new InstanceCreateInfo
        {
            PApplicationInfo = &appInfo,
        };

        Check(vk.CreateInstance(in createInfo, null, out Instance instance));
        vk.LoadInstance(instance);

        // Handles are structs, so they work as Span elements (no heap allocation with stackalloc).
        uint deviceCount = 0;
        Check(vk.EnumeratePhysicalDevices(instance, ref deviceCount, default));
        Span<PhysicalDevice> devices = stackalloc PhysicalDevice[(int)deviceCount];
        Check(vk.EnumeratePhysicalDevices(instance, ref deviceCount, devices));

        for (int i = 0; i < deviceCount; i++)
        {
            vk.GetPhysicalDeviceProperties(devices[i], out PhysicalDeviceProperties props);
            Console.WriteLine($"GPU {i}: {props.DeviceName} ({props.DeviceType}), Vulkan {FormatVersion(props.ApiVersion)}");

            vk.GetPhysicalDeviceFeatures(devices[i], out PhysicalDeviceFeatures features);
            Console.WriteLine($"  geometryShader: {features.GeometryShader}, samplerAnisotropy: {features.SamplerAnisotropy}");
        }

        Console.WriteLine($"vkCreateXlibSurfaceKHR loaded: {vk.IsLoaded("vkCreateXlibSurfaceKHR")}");
        vk.DestroyInstance(instance, null);
    }
}

static void Check(Result result)
{
    if (result != Result.Success)
    {
        throw new InvalidOperationException($"Vulkan call failed: {result}");
    }
}

static string FormatVersion(uint v) => $"{ApiVersionMajor(v)}.{ApiVersionMinor(v)}.{ApiVersionPatch(v)}";
