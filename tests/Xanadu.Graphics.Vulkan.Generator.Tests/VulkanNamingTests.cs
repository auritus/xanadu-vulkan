// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using Xanadu.Graphics.Vulkan.Generator.Naming;

namespace Xanadu.Graphics.Vulkan.Generator.Tests;

public class VulkanNamingTests
{
    [Theory]
    [InlineData("VkInstance", "Instance")]
    [InlineData("VkDevice", "Device")]
    [InlineData("VkPhysicalDevice", "PhysicalDevice")]
    [InlineData("VkCommandBuffer", "CommandBuffer")]
    [InlineData("VkPipelineLayout", "PipelineLayout")]
    public void TypeName_StripsVkPrefix(string input, string expected) =>
        Assert.Equal(expected, s_naming.TypeName(input));

    [Theory]
    [InlineData("VkBufferUsageFlagBits", "BufferUsageFlags")]
    [InlineData("VkQueueFlagBits", "QueueFlags")]
    [InlineData("VkAccessFlagBits2", "AccessFlags2")]
    [InlineData("VkPipelineStageFlagBits2", "PipelineStageFlags2")]
    [InlineData("VkImageCreateFlagBits2KHR", "ImageCreateFlags2Khr")]
    public void TypeName_ConvertsFlagBitsToFlags(string input, string expected) =>
        Assert.Equal(expected, s_naming.TypeName(input));

    [Theory]
    [InlineData("VkDebugUtilsMessengerEXT", "DebugUtilsMessengerExt")]
    [InlineData("VkSurfaceKHR", "SurfaceKhr")]
    [InlineData("VkAccelerationStructureNV", "AccelerationStructureNv")]
    [InlineData("VkPerformanceCounterKHR", "PerformanceCounterKhr")]
    [InlineData("VkSurfaceCapabilities2KHR", "SurfaceCapabilities2Khr")]
    [InlineData("VkImageViewHandleInfoNVX", "ImageViewHandleInfoNvx")]
    public void TypeName_TitleCasesVendorSuffix(string input, string expected) =>
        Assert.Equal(expected, s_naming.TypeName(input));

    [Theory]
    [InlineData("StdVideoH264ProfileIdc")]
    [InlineData("Display")]
    [InlineData("wl_surface")]
    public void TypeName_KeepsNamesWithoutVkPrefix(string input) =>
        Assert.Equal(input, s_naming.TypeName(input));

    [Theory]
    [InlineData("vkCreateInstance", "CreateInstance")]
    [InlineData("vkDestroyDevice", "DestroyDevice")]
    [InlineData("vkCmdDraw", "CmdDraw")]
    [InlineData("vkGetDeviceQueue", "GetDeviceQueue")]
    public void CommandName_StripsVkPrefix(string input, string expected) =>
        Assert.Equal(expected, s_naming.CommandName(input));

    [Theory]
    [InlineData("vkCreateDebugUtilsMessengerEXT", "CreateDebugUtilsMessengerExt")]
    [InlineData("vkGetPhysicalDeviceSurfaceSupportKHR", "GetPhysicalDeviceSurfaceSupportKhr")]
    public void CommandName_TitleCasesVendorSuffix(string input, string expected) =>
        Assert.Equal(expected, s_naming.CommandName(input));

    [Theory]
    [InlineData("sType", "SType")]
    [InlineData("pNext", "PNext")]
    [InlineData("pApplicationInfo", "PApplicationInfo")]
    [InlineData("ppEnabledLayerNames", "PpEnabledLayerNames")]
    [InlineData("pfnAllocation", "PfnAllocation")]
    [InlineData("maxImageDimension1D", "MaxImageDimension1D")]
    [InlineData("flags", "Flags")]
    [InlineData("queueFamilyIndex", "QueueFamilyIndex")]
    public void MemberName_HandlesAllCases(string input, string expected) =>
        Assert.Equal(expected, VulkanNaming.MemberName(input));

    [Theory]
    [InlineData("pCreateInfo", "createInfo")]
    [InlineData("ppData", "data")]
    [InlineData("pAllocator", "allocator")]
    [InlineData("device", "device")]
    [InlineData("pfnCallback", "pfnCallback")]
    public void ParameterName_DropsPointerPrefix(string input, string expected) =>
        Assert.Equal(expected, VulkanNaming.ParameterName(input));

    [Theory]
    [InlineData("VK_SUCCESS", "Result", "Success")]
    [InlineData("VK_NOT_READY", "Result", "NotReady")]
    [InlineData("VK_ERROR_OUT_OF_HOST_MEMORY", "Result", "ErrorOutOfHostMemory")]
    [InlineData("VK_ERROR_OUT_OF_DATE_KHR", "Result", "ErrorOutOfDateKhr")]
    [InlineData("VK_ERROR_OUT_OF_DATE_KHR", "VkResult", "ErrorOutOfDateKhr")]
    [InlineData("VK_STRUCTURE_TYPE_APPLICATION_INFO", "VkStructureType", "ApplicationInfo")]
    public void EnumMemberName_StripsPrefix(string input, string enumName, string expected) =>
        Assert.Equal(expected, s_naming.EnumMemberName(input, enumName));

    [Theory]
    [InlineData("VK_BUFFER_USAGE_TRANSFER_SRC_BIT", "BufferUsageFlags", "TransferSrc")]
    [InlineData("VK_BUFFER_USAGE_TRANSFER_DST_BIT", "BufferUsageFlags", "TransferDst")]
    [InlineData("VK_BUFFER_USAGE_UNIFORM_BUFFER_BIT", "BufferUsageFlags", "UniformBuffer")]
    [InlineData("VK_QUEUE_GRAPHICS_BIT", "QueueFlags", "Graphics")]
    [InlineData("VK_QUEUE_COMPUTE_BIT", "VkQueueFlagBits", "Compute")]
    [InlineData("VK_SHADER_STAGE_RAYGEN_BIT_KHR", "VkShaderStageFlagBits", "RaygenKhr")]
    [InlineData("VK_DEBUG_UTILS_MESSAGE_SEVERITY_VERBOSE_BIT_EXT", "VkDebugUtilsMessageSeverityFlagBitsEXT", "VerboseExt")]
    [InlineData("VK_ACCESS_2_SHADER_READ_BIT", "VkAccessFlagBits2", "ShaderRead")]
    public void EnumMemberName_HandlesBitmaskValues(string input, string enumName, string expected) =>
        Assert.Equal(expected, s_naming.EnumMemberName(input, enumName));

    [Theory]
    [InlineData("VK_FORMAT_R8G8B8A8_UNORM", "R8G8B8A8Unorm")]
    [InlineData("VK_FORMAT_R8_UNORM", "R8Unorm")]
    [InlineData("VK_FORMAT_UNDEFINED", "Undefined")]
    [InlineData("VK_FORMAT_BC1_RGB_UNORM_BLOCK", "BC1RgbUnormBlock")]
    [InlineData("VK_FORMAT_ASTC_4x4_UNORM_BLOCK", "Astc4x4UnormBlock")]
    [InlineData("VK_FORMAT_G8_B8_R8_3PLANE_420_UNORM", "G8B8R8_3Plane420Unorm")]
    public void EnumMemberName_HandlesFormatValues(string input, string expected) =>
        Assert.Equal(expected, s_naming.EnumMemberName(input, "VkFormat"));

    [Theory]
    [InlineData("VK_IMAGE_TYPE_2D", "VkImageType", "Type2D")]
    [InlineData("VK_SAMPLE_COUNT_1_BIT", "VkSampleCountFlagBits", "Count1")]
    [InlineData("VK_IMAGE_CREATE_2_2D_ARRAY_COMPATIBLE_BIT_KHR", "VkImageCreateFlagBits2KHR", "Create2DArrayCompatibleKhr")]
    public void EnumMemberName_PrefixesLeadingDigitWithLastPrefixWord(string input, string enumName, string expected) =>
        Assert.Equal(expected, s_naming.EnumMemberName(input, enumName));

    [Theory]
    [InlineData("VK_PRESENT_MODE_FIFO_KHR", "VkPresentModeKHR", "FifoKhr")]
    [InlineData("VK_COLOR_SPACE_SRGB_NONLINEAR_KHR", "VkColorSpaceKHR", "SrgbNonlinearKhr")]
    // The old alias spells the prefix differently, so it clashes with the member above and gets dropped.
    [InlineData("VK_COLORSPACE_SRGB_NONLINEAR_KHR", "VkColorSpaceKHR", "SrgbNonlinearKhr")]
    [InlineData("STD_VIDEO_H264_PROFILE_IDC_HIGH_444_PREDICTIVE", "StdVideoH264ProfileIdc", "High444Predictive")]
    public void EnumMemberName_MatchesPrefixIgnoringUnderscores(string input, string enumName, string expected) =>
        Assert.Equal(expected, s_naming.EnumMemberName(input, enumName));

    [Theory]
    [InlineData("VK_MAX_PHYSICAL_DEVICE_NAME_SIZE", "MaxPhysicalDeviceNameSize")]
    [InlineData("VK_UUID_SIZE", "UuidSize")]
    [InlineData("VK_MAX_MEMORY_TYPES", "MaxMemoryTypes")]
    [InlineData("VK_API_VERSION_1_3", "ApiVersion1_3")]
    [InlineData("VK_KHR_SURFACE_EXTENSION_NAME", "KhrSurfaceExtensionName")]
    [InlineData("VK_KHR_MAINTENANCE1_EXTENSION_NAME", "KhrMaintenance1ExtensionName")]
    [InlineData("VK_KHR_MAINTENANCE_1_EXTENSION_NAME", "KhrMaintenance1ExtensionName")]
    [InlineData("STD_VIDEO_H264_CPB_CNT_LIST_SIZE", "StdVideoH264CpbCntListSize")]
    public void ConstantName_ConvertsToPascalCase(string input, string expected) =>
        Assert.Equal(expected, VulkanNaming.ConstantName(input));

    [Theory]
    [InlineData("BUFFER_USAGE", "BufferUsage")]
    [InlineData("MAX_PHYSICAL_DEVICE_NAME_SIZE", "MaxPhysicalDeviceNameSize")]
    [InlineData("R8G8B8A8_UNORM", "R8G8B8A8Unorm")]
    [InlineData("SUCCESS", "Success")]
    [InlineData("API_VERSION_1_3", "ApiVersion1_3")]
    [InlineData("VIDEO_CODEC_AV1", "VideoCodecAV1")]
    [InlineData("ETC2_R8G8B8_UNORM_BLOCK", "Etc2R8G8B8UnormBlock")]
    public void ScreamingSnakeToPascalCase_ConvertsCorrectly(string input, string expected) =>
        Assert.Equal(expected, VulkanNaming.ScreamingSnakeToPascalCase(input));

    #region Implementation
    // A subset of the <tags> in vk.xml.
    private static readonly VulkanNaming s_naming = new(["KHR", "EXT", "NV", "NVX", "AMD", "AMDX", "ARM", "INTEL", "QCOM", "HUAWEI"]);
    #endregion
}
