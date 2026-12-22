// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

namespace Xanadu.Graphics.Vulkan.Bindings.Tests;

/// <summary>
/// Calls into the installed Vulkan loader and driver; skipped on machines without a Vulkan loader or driver.
/// </summary>
public unsafe class VulkanDriverTests
{
    [Fact]
    public void CreateInstance_EnumeratesDevices()
    {
        VkCommands vk = CreateOrSkip();
        var createInfo = new InstanceCreateInfo();

        Instance instance = CreateInstanceOrSkip(vk, in createInfo);
        try
        {
            vk.LoadInstance(instance);
            uint count = 0;
            Assert.Equal(Result.Success, vk.EnumeratePhysicalDevices(instance, ref count, default));
            var devices = new PhysicalDevice[count];
            Assert.Equal(Result.Success, vk.EnumeratePhysicalDevices(instance, ref count, devices));

            foreach (PhysicalDevice device in devices)
            {
                vk.GetPhysicalDeviceProperties(device, out PhysicalDeviceProperties properties);
                Assert.NotEmpty(properties.DeviceName.ToString());
                Assert.True(Vk.ApiVersionMajor(properties.ApiVersion) >= 1);
            }
        }
        finally
        {
            vk.DestroyInstance(instance, null);
        }
    }

    [Fact]
    public void EnumerateInstanceExtensionProperties_TakesStringLayerName()
    {
        VkCommands vk = CreateOrSkip();
        uint count = 0;

        // A layer that does not exist: the string goes through the UTF-8 stack buffer.
        Assert.Equal(Result.ErrorLayerNotPresent, vk.EnumerateInstanceExtensionProperties("VK_LAYER_XANADU_does_not_exist", ref count, default));
        Assert.Equal(Result.Success, vk.EnumerateInstanceExtensionProperties(null, ref count, default));
    }

    [Fact]
    public void CreateInstance_EnablesExtensionsFromUtf8StringArray()
    {
        VkCommands vk = CreateOrSkip();
        uint count = 0;
        Assert.Equal(Result.Success, vk.EnumerateInstanceExtensionProperties(null, ref count, default));
        var available = new ExtensionProperties[count];
        Assert.Equal(Result.Success, vk.EnumerateInstanceExtensionProperties(null, ref count, available));

        // Every extension the loader offers.
        using var extensions = new Utf8StringArray(available.Select(e => e.ExtensionName.ToString()));

        // Portability enumeration needs its flag; the other extensions are independent of each other.
        var portability = Array.Exists(available, e => e.ExtensionName.ToString() == "VK_KHR_portability_enumeration");
        var createInfo = new InstanceCreateInfo
        {
            Flags = portability ? InstanceCreateFlags.EnumeratePortabilityKhr : InstanceCreateFlags.None,
            EnabledExtensionCount = extensions.Count,
            PpEnabledExtensionNames = extensions.Pointer,
        };

        Instance instance = CreateInstanceOrSkip(vk, in createInfo);
        vk.LoadInstance(instance);
        vk.DestroyInstance(instance, null);
    }

    #region Implementation
    private static VkCommands CreateOrSkip()
    {
        try
        {
            return VkCommands.Create();
        }
        catch (DllNotFoundException)
        {
            Assert.Skip("No Vulkan loader installed.");
            throw;
        }
    }

    // A loader without a driver (ICD), as on CI runners without a GPU, fails vkCreateInstance with
    // VK_ERROR_INCOMPATIBLE_DRIVER.
    private static Instance CreateInstanceOrSkip(VkCommands vk, in InstanceCreateInfo createInfo)
    {
        Result result = vk.CreateInstance(in createInfo, null, out Instance instance);
        if (result == Result.ErrorIncompatibleDriver)
        {
            Assert.Skip("No Vulkan driver installed.");
        }

        Assert.Equal(Result.Success, result);
        return instance;
    }
    #endregion
}
