// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Runtime.InteropServices;

namespace Xanadu.Graphics.Vulkan;

/// <summary>
/// Provides the Vulkan commands. Every command is a private <c>delegate* unmanaged</c> field, filled eagerly
/// from <c>vkGetInstanceProcAddr</c> or <c>vkGetDeviceProcAddr</c>; nothing is bound with <c>DllImport</c>.
/// </summary>
/// <remarks>
/// Load in three steps: <see cref="Create"/> (global commands), <see cref="LoadInstance"/>
/// after <c>vkCreateInstance</c>, and optionally <see cref="LoadDevice"/> after <c>vkCreateDevice</c>
/// to skip the loader trampoline for device commands. Commands are called through the
/// generated methods, e.g. <c>CreateInstance</c>; <c>IsLoaded</c> tells whether an entry point exists.
/// </remarks>
public sealed unsafe partial class VkCommands
{
    /// <summary>
    /// Loads the Vulkan loader and the global commands, e.g. <c>vkCreateInstance</c> and
    /// <c>vkEnumerateInstanceExtensionProperties</c>.
    /// </summary>
    /// <returns>
    /// A new function table with the global commands loaded.
    /// </returns>
    /// <exception cref="DllNotFoundException">
    /// The Vulkan loader is not installed.
    /// </exception>
    public static VkCommands Create()
    {
        // Loaded on first use, so a missing loader throws here and a later call can try again.
        if (s_getInstanceProcAddr == null)
        {
            s_getInstanceProcAddr = LoadGetInstanceProcAddr();
        }

        var commands = new VkCommands();

        commands.LoadAll(null, s_getInstanceProcAddr);

        return commands;
    }

    /// <summary>
    /// Loads the instance commands, and the device commands through the loader trampolines.
    /// </summary>
    /// <param name="instance">
    /// The instance to load the commands for.
    /// </param>
    public void LoadInstance(Instance instance)
    {
        LoadAll((void*)instance.Value, s_getInstanceProcAddr);
    }

    /// <summary>
    /// Replaces the device commands with the driver entry points of a device.
    /// </summary>
    /// <param name="device">
    /// The device to load the commands for.
    /// </param>
    /// <remarks>
    /// Commands that <c>vkGetDeviceProcAddr</c> does not return keep their previous entry.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// <see cref="LoadInstance"/> has not been called.
    /// </exception>
    public void LoadDevice(Device device)
    {
        if (_vkGetDeviceProcAddr == null)
        {
            throw new InvalidOperationException("Call LoadInstance before LoadDevice.");
        }

        LoadAll((void*)device.Value, (delegate* unmanaged<void*, sbyte*, nint>)_vkGetDeviceProcAddr);
    }

    #region Implementation
    private VkCommands()
    {
    }

    // vkGetInstanceProcAddr of the Vulkan loader; null until Create finds the loader.
    private static delegate* unmanaged<void*, sbyte*, nint> s_getInstanceProcAddr;

    private static delegate* unmanaged<void*, sbyte*, nint> LoadGetInstanceProcAddr()
    {
        // iOS/tvOS apps link MoltenVK statically, so the entry point lives in the main program.
        if ((OperatingSystem.IsIOS() || OperatingSystem.IsTvOS()) &&
            NativeLibrary.TryGetExport(NativeLibrary.GetMainProgramHandle(), "vkGetInstanceProcAddr", out nint address))
        {
            return (delegate* unmanaged<void*, sbyte*, nint>)address;
        }

        string[] candidates =
            OperatingSystem.IsWindows() ? ["vulkan-1.dll"] :
            OperatingSystem.IsAndroid() ? ["libvulkan.so"] :
            OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() || OperatingSystem.IsTvOS() || OperatingSystem.IsMacCatalyst()
                ? ["libvulkan.1.dylib", "libvulkan.dylib", "libMoltenVK.dylib", "MoltenVK.framework/MoltenVK"]
                : ["libvulkan.so.1", "libvulkan.so"];

        foreach (string name in candidates)
        {
            if (NativeLibrary.TryLoad(name, typeof(VkCommands).Assembly, null, out nint library) &&
                NativeLibrary.TryGetExport(library, "vkGetInstanceProcAddr", out address))
            {
                return (delegate* unmanaged<void*, sbyte*, nint>)address;
            }
        }

        throw new DllNotFoundException($"Vulkan loader not found. Tried: {string.Join(", ", candidates)}.");
    }
    #endregion
}
