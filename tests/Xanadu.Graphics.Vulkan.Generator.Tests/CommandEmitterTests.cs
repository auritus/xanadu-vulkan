// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Microsoft.CodeAnalysis;
using Xanadu.Graphics.Vulkan.Generator.Commands;
using Xanadu.Graphics.Vulkan.Generator.Naming;

namespace Xanadu.Graphics.Vulkan.Generator.Tests;

/// <summary>
/// Command methods and vk.xml overloads for a renamed miniature function table.
/// </summary>
public class CommandEmitterTests
{
    [Fact]
    public void EmitsOneToOneMethodsWithIdiomaticNames()
    {
        string methods = Emit()["VkCommands.Methods.cs"];

        Assert.Contains("public Result CreateInstance(InstanceCreateInfo* createInfo, AllocationCallbacks* allocator, Instance* instance)", methods, StringComparison.Ordinal);
        Assert.Contains("public void CmdSetEvent(CommandBuffer commandBuffer, Event @event)", methods, StringComparison.Ordinal);
        Assert.Contains("ThrowNotLoaded(\"vkCreateInstance\")", methods, StringComparison.Ordinal);
    }

    [Fact]
    public void EmitsOverloadsFromRegistry()
    {
        string overloads = Emit()["VkCommands.Overloads.cs"];

        // in for const input, out for output handles; the optional allocator stays a pointer.
        Assert.Contains("public Result CreateInstance(in InstanceCreateInfo createInfo, AllocationCallbacks* allocator, out Instance instance)", overloads, StringComparison.Ordinal);
        // Two-call idiom: count by ref, array as span.
        Assert.Contains("public Result EnumeratePhysicalDevices(Instance instance, ref uint physicalDeviceCount, global::System.Span<PhysicalDevice> physicalDevices)", overloads, StringComparison.Ordinal);
        Assert.Contains("public Result GetPhysicalDeviceSurfaceSupportKhr(PhysicalDevice physicalDevice, out Bool32 supported)", overloads, StringComparison.Ordinal);
        // Nothing to improve: no overload.
        Assert.DoesNotContain("CmdSetEvent", overloads, StringComparison.Ordinal);
    }

    [Fact]
    public void StringParameters_UseStackBuffer()
    {
        string overloads = Emit()["VkCommands.Overloads.cs"];

        Assert.Contains("GetDeviceProcAddr(Device device, string name)", overloads, StringComparison.Ordinal);
        Assert.Contains("global::System.Span<byte> __pNameBuffer = stackalloc byte[256];", overloads, StringComparison.Ordinal);
        Assert.Contains("Utf8Z(name, __pNameBuffer)", overloads, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadsEveryCommandByNativeName()
    {
        string load = Emit()["VkCommands.Load.cs"];

        Assert.Contains("public const int CommandCount = 5;", load, StringComparison.Ordinal);
        Assert.Contains("_vkCreateInstance = (delegate* unmanaged<InstanceCreateInfo*, AllocationCallbacks*, Instance*, Result>)GetProcAddr(\"vkCreateInstance\"u8, _vkCreateInstance);", load, StringComparison.Ordinal);
    }

    [Fact]
    public void EmitsNoLoader()
    {
        Assert.Equal(["VkCommands.Load.cs", "VkCommands.Methods.cs", "VkCommands.Overloads.cs"], Emit().Keys.Order(StringComparer.Ordinal));
    }

    #region Implementation
    private const string RegistryXml = """
        <registry>
          <tags><tag name="KHR"/></tags>
          <commands>
            <command>
              <proto><type>VkResult</type> <name>vkCreateInstance</name></proto>
              <param>const <type>VkInstanceCreateInfo</type>* <name>pCreateInfo</name></param>
              <param optional="true">const <type>VkAllocationCallbacks</type>* <name>pAllocator</name></param>
              <param><type>VkInstance</type>* <name>pInstance</name></param>
            </command>
            <command>
              <proto><type>VkResult</type> <name>vkEnumeratePhysicalDevices</name></proto>
              <param><type>VkInstance</type> <name>instance</name></param>
              <param optional="false,true"><type>uint32_t</type>* <name>pPhysicalDeviceCount</name></param>
              <param optional="true" len="pPhysicalDeviceCount"><type>VkPhysicalDevice</type>* <name>pPhysicalDevices</name></param>
            </command>
            <command>
              <proto><type>void</type> <name>vkCmdSetEvent</name></proto>
              <param><type>VkCommandBuffer</type> <name>commandBuffer</name></param>
              <param><type>VkEvent</type> <name>event</name></param>
            </command>
            <command>
              <proto><type>PFN_vkVoidFunction</type> <name>vkGetDeviceProcAddr</name></proto>
              <param><type>VkDevice</type> <name>device</name></param>
              <param len="null-terminated">const <type>char</type>* <name>pName</name></param>
            </command>
            <command>
              <proto><type>VkResult</type> <name>vkGetPhysicalDeviceSurfaceSupportKHR</name></proto>
              <param><type>VkPhysicalDevice</type> <name>physicalDevice</name></param>
              <param><type>VkBool32</type>* <name>pSupported</name></param>
            </command>
          </commands>
        </registry>
        """;

    private const string Bindings = """
        namespace Test.Vulkan;
        public readonly struct Instance { public readonly nint Value; }
        public readonly struct PhysicalDevice { public readonly nint Value; }
        public readonly struct Device { public readonly nint Value; }
        public readonly struct CommandBuffer { public readonly nint Value; }
        public readonly struct Event { public readonly nint Value; }
        public readonly struct Bool32 { public uint Value { get; } }
        public enum Result { Success = 0 }
        public enum StructureType { InstanceCreateInfo = 1 }
        public unsafe struct InstanceCreateInfo { public StructureType SType; public void* PNext; }
        public struct AllocationCallbacks { }
        public sealed unsafe partial class VkCommands
        {
            private delegate* unmanaged<InstanceCreateInfo*, AllocationCallbacks*, Instance*, Result> _vkCreateInstance;
            private delegate* unmanaged<Instance, uint*, PhysicalDevice*, Result> _vkEnumeratePhysicalDevices;
            private delegate* unmanaged<CommandBuffer, Event, void> _vkCmdSetEvent;
            private delegate* unmanaged<Device, sbyte*, delegate* unmanaged<void>> _vkGetDeviceProcAddr;
            private delegate* unmanaged<PhysicalDevice, Bool32*, Result> _vkGetPhysicalDeviceSurfaceSupportKHR;
        }
        """;

    private static Dictionary<string, string> Emit()
    {
        GeneratedFile bindings = new("Bindings.cs", Bindings);
        INamedTypeSymbol table = Compiler.Create([bindings]).GetTypeByMetadataName("Test.Vulkan.VkCommands")!;
        var registry = Registry.Parse(RegistryXml);
        var emitter = new CommandEmitter(registry, new VulkanNaming(registry.VendorTags), "// <auto-generated/>\n");

        GeneratedFile[] files = [.. emitter.Emit(CommandEmitter.ReadTable(table))];

        Assert.Empty(emitter.Warnings);
        // The generated files must not depend on the hand-written loader.
        Compiler.Verify([bindings, .. files]);
        return files.ToDictionary(f => f.FileName, f => f.Content);
    }
    #endregion
}
